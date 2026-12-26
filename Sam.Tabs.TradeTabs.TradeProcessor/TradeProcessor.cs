using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Westernpips.Private7;
using Westernpips.Shared.Processors;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Models;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeProcessor
{
	private readonly IConnector connector;

	private readonly ITradeProcessorListener listener;

	private readonly int magic;

	private readonly double pointinv;

	private readonly double point;

	private readonly int digits;

	private readonly string priceFormat;

	private readonly bool backtest;

	private ThreadSafeQueue<TradeCommand> _commands;

	private readonly Queue<TradeCommand> backtestCommands = new Queue<TradeCommand>();

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	public double SessionProfitPt;

	private readonly int connectorNo;

	private readonly string storageBasePath;

	private readonly TradeProcessorSlot[] slots;

	private readonly EventsSpeed tps = new EventsSpeed(3.0);

	public readonly double[] SlotSessionBalancePt;

	private readonly OrderType openOrderType;

	private readonly OrderType closeOrderType;

	private readonly FillPolicy emergencyCloseFill;

	private double bid;

	private double ask;

	private double prevBid;

	private double prevAsk;

	private long backtestOrderId;

	private Random randomOpenSlippage;

	private Random randomCloseSlippage;

	private Random randomZeroSlippage;

	public double OrderProfitMultiplier { get; set; }

	public double ContractSize { get; set; }

	public ProviderModel ProviderModel { get; }

	public string Symbol { get; }

	public string ConnectorName { get; }

	public double Tps => tps.Tps.GetValueOrDefault();

	public int ConnectorNo => connectorNo;

	public int SlotsOrdersCount { get; private set; }

	public int LiveOrdersCount { get; private set; }

	public IConnector Connector => connector;

	public TradeProcessor(ITradeProcessorListener listener, string algoGuid, int slotsCount, int connectorNo, IConnector connector, ProviderModel pm, int digits, double point, int magic, bool backtest)
	{
		emergencyCloseFill = pm.Fill;
		storageBasePath = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".storage");
		try
		{
			Directory.CreateDirectory(storageBasePath);
		}
		catch
		{
		}
		storageBasePath = Path.Combine(storageBasePath, $"{algoGuid}_{connectorNo}_");
		slots = new TradeProcessorSlot[slotsCount];
		SlotSessionBalancePt = new double[slotsCount];
		for (int i = 0; i < slotsCount; i++)
		{
			slots[i] = new TradeProcessorSlot(i, backtest, storageBasePath);
		}
		this.connectorNo = connectorNo;
		OrderProfitMultiplier = 1.0;
		ContractSize = 1.0;
		ProviderModel = pm;
		Symbol = pm.Symbol;
		ConnectorName = pm.Name;
		this.connector = connector;
		this.listener = listener;
		this.magic = ((pm.Magic != 0) ? pm.Magic : magic);
		this.digits = digits;
		this.backtest = backtest;
		this.point = point;
		priceFormat = "F" + digits;
		pointinv = 1.0 / point;
		backtestCommands.Clear();
		backtestOrderId = 0L;
		if (!backtest)
		{
			_commands = new ThreadSafeQueue<TradeCommand>();
			new Thread(ThreadProc).Start();
		}
		randomOpenSlippage = null;
		randomCloseSlippage = null;
		randomZeroSlippage = null;
		openOrderType = pm.OrderTypeOpen switch
		{
			ProviderOrderType.Limit => OrderType.Limit, 
			ProviderOrderType.Stop => OrderType.Stop, 
			_ => OrderType.Market, 
		};
		closeOrderType = pm.OrderTypeClose switch
		{
			ProviderOrderType.Limit => OrderType.Limit, 
			ProviderOrderType.StopLoss => OrderType.StopLoss, 
			ProviderOrderType.TakeProfit => OrderType.TakeProfit, 
			ProviderOrderType.TakeProfitFilter => OrderType.TakeProfit, 
			ProviderOrderType.TakeProfitStopLoss => OrderType.TakeProfit, 
			_ => OrderType.Market, 
		};
	}

	private void ThreadProc()
	{
		while (!threadStop.WaitOne(0))
		{
			TradeCommand[] array = _commands.Dequeue(250);
			if (array == null || array.Length == 0)
			{
				continue;
			}
			TradeCommand[] array2 = array;
			foreach (TradeCommand tradeCommand in array2)
			{
				if (tradeCommand is TradeCommandOpen tradeCommandOpen)
				{
					OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
					{
						Fill = tradeCommandOpen.FillPolicy,
						CancelToken = threadStop,
						Symbol = Symbol,
						Price = (decimal)tradeCommandOpen.SentPrice,
						Lot = (decimal)tradeCommandOpen.CommandVolume,
						Side = tradeCommandOpen.CommandSide,
						Magic = magic,
						Slippage = ProviderModel.SlippagePtOpen,
						Track = 1,
						Type = tradeCommandOpen.SentOrderType,
						LifeTimeMs = ProviderModel.LimitLifeTimeMsOpen,
						Digits = digits,
						QuoteId = tradeCommandOpen.QuoteId,
						PlacedType = (int)ProviderModel.PlacedType,
						Comment = ProviderModel.Comment
					});
					if (orderOpenResult.Error == null)
					{
						double openPrice = Math.Round((double)orderOpenResult.OpenPrice, digits);
						OpenOrderResult(tradeCommandOpen, openPrice, orderOpenResult.Id, orderOpenResult.ExecutionTime, DateTime.UtcNow, orderOpenResult.PendingExecutionTime);
					}
					else
					{
						tradeCommandOpen.ResultError = orderOpenResult.Error;
						tradeCommandOpen.FinishTime = DateTime.UtcNow;
						listener.CommandCompleted(this, tradeCommandOpen);
					}
				}
				else if (tradeCommand is TradeCommandClose tradeCommandClose)
				{
					OrderCloseResult orderCloseResult = (tradeCommandClose.Virtual ? connector.VirtualClose(new VirtualCloseRequest
					{
						Fill = tradeCommandClose.FillPolicy,
						CancelToken = threadStop,
						Symbol = Symbol,
						OrderId = tradeCommandClose.CommandOrder.Id,
						Price = (decimal)tradeCommandClose.SentPrice,
						Volume = (decimal)tradeCommandClose.CommandOrder.Volume,
						Side = tradeCommandClose.CommandOrder.Side,
						Digits = digits
					}) : connector.Close(new OrderCloseRequest
					{
						Fill = tradeCommandClose.FillPolicy,
						CancelToken = threadStop,
						Symbol = Symbol,
						OrderId = tradeCommandClose.CommandOrder.Id,
						Price = (decimal)tradeCommandClose.SentPrice,
						Volume = (decimal)tradeCommandClose.CommandOrder.Volume,
						Side = tradeCommandClose.CommandOrder.Side,
						Slippage = ProviderModel.SlippagePtClose,
						Type = tradeCommandClose.SentOrderType,
						LifetimeMs = ProviderModel.LimitLifeTimeMsClose,
						Digits = digits,
						QuoteId = tradeCommandClose.QuoteId,
						PlacedType = (int)ProviderModel.PlacedType,
						Magic = magic,
						Comment = ProviderModel.Comment
					}));
					if (orderCloseResult.Error == null)
					{
						double closePrice = Math.Round((double)orderCloseResult.ClosePrice, digits);
						CloseOrderResult(tradeCommandClose, closePrice, orderCloseResult.ExecutionTime, DateTime.UtcNow, tradeCommandClose.Virtual, orderCloseResult.PendingExecutionTime);
					}
					else
					{
						tradeCommandClose.ResultError = orderCloseResult.Error;
						tradeCommandClose.FinishTime = DateTime.UtcNow;
						listener.CommandCompleted(this, tradeCommandClose);
					}
				}
			}
			_commands.Processed(array.Length);
		}
		threadStopped.Set();
	}

	private void ExecuteBacktestCommands(DateTime time, bool providerTick = false)
	{
		if (!backtest || backtestCommands.Count <= 0 || !(prevBid > 0.0))
		{
			return;
		}
		TradeCommand tradeCommand = backtestCommands.Peek();
		int num = 0;
		if (tradeCommand is TradeCommandOpen tradeCommandOpen)
		{
			num = ProviderModel.BacktestPosOpenExecutionMs;
			if (tradeCommandOpen.Reason == OrderReason.OpportunityOpen)
			{
				num = Math.Max(num, ProviderModel.BacktestOppOpenExecutionMs);
			}
			else if (tradeCommandOpen.Reason == OrderReason.OpportunityClose)
			{
				num = Math.Max(num, ProviderModel.BacktestOppCloseExecutionMs);
			}
		}
		else if (tradeCommand is TradeCommandClose tradeCommandClose)
		{
			num = ProviderModel.BacktestPosCloseExecutionMs;
			if (tradeCommandClose.Reason == OrderReason.OpportunityOpen)
			{
				num = Math.Max(num, ProviderModel.BacktestOppOpenExecutionMs);
			}
			else if (tradeCommandClose.Reason == OrderReason.OpportunityClose)
			{
				num = Math.Max(num, ProviderModel.BacktestOppCloseExecutionMs);
			}
		}
		if (!(time >= tradeCommand.Time.AddMilliseconds(num)))
		{
			return;
		}
		if (tradeCommand is TradeCommandOpen tradeCommandOpen2 && (tradeCommandOpen2.SentOrderType == OrderType.Limit || tradeCommandOpen2.SentOrderType == OrderType.Stop))
		{
			DateTime dateTime = tradeCommand.Time.AddMilliseconds(num).AddMilliseconds(Math.Max(0, ProviderModel.LimitLifeTimeMsOpen));
			if (time >= dateTime)
			{
				backtestCommands.Dequeue();
				tradeCommandOpen2.ResultError = "Pending open timed out; no position opened.";
				tradeCommandOpen2.FinishTime = dateTime;
				listener.CommandCompleted(this, tradeCommandOpen2);
			}
			else if (providerTick)
			{
				double num2 = ((tradeCommandOpen2.CommandSide == OrderSide.Buy) ? ask : bid);
				bool flag = tradeCommandOpen2.CommandSide == OrderSide.Buy;
				bool flag2 = tradeCommandOpen2.SentOrderType == OrderType.Limit;
				if (num2 > 0.0 && ((flag == flag2) ? (num2 <= tradeCommandOpen2.SentPrice) : (num2 >= tradeCommandOpen2.SentPrice)))
				{
					backtestCommands.Dequeue();
					OpenOrderResult(tradeCommandOpen2, num2, NextOrderId(), time - tradeCommand.Time, time);
				}
			}
		}
		else if (tradeCommand is TradeCommandClose tradeCommandClose2 && (tradeCommandClose2.SentOrderType == OrderType.TakeProfit || tradeCommandClose2.SentOrderType == OrderType.Limit || tradeCommandClose2.SentOrderType == OrderType.StopLoss))
		{
			DateTime dateTime2 = tradeCommand.Time.AddMilliseconds(num).AddMilliseconds(Math.Max(0, ProviderModel.LimitLifeTimeMsClose));
			if (time >= dateTime2)
			{
				backtestCommands.Dequeue();
				tradeCommandClose2.ResultError = $"{tradeCommandClose2.SentOrderType} timed out; position remains open.";
				tradeCommandClose2.FinishTime = dateTime2;
				listener.CommandCompleted(this, tradeCommandClose2);
			}
			else if (providerTick)
			{
				double num3 = ((tradeCommandClose2.CommandOrder.Side == OrderSide.Buy) ? bid : ask);
				bool flag3 = tradeCommandClose2.CommandOrder.Side == OrderSide.Buy;
				bool flag4 = tradeCommandClose2.SentOrderType == OrderType.StopLoss;
				if (num3 > 0.0 && ((flag3 != flag4) ? (num3 >= tradeCommandClose2.SentPrice) : (num3 <= tradeCommandClose2.SentPrice)))
				{
					backtestCommands.Dequeue();
					CloseOrderResult(tradeCommandClose2, num3, time - tradeCommand.Time, time, virtualOrder: false);
				}
			}
		}
		else
		{
			backtestCommands.Dequeue();
			if (tradeCommand is TradeCommandOpen tradeCommandOpen3)
			{
				DateTime dateTime3 = tradeCommandOpen3.Time.AddMilliseconds(num);
				OpenOrderResult(tradeCommandOpen3, (tradeCommandOpen3.CommandSide == OrderSide.Buy) ? prevAsk : prevBid, NextOrderId(), dateTime3 - tradeCommandOpen3.Time, dateTime3);
			}
			else if (tradeCommand is TradeCommandClose tradeCommandClose3)
			{
				DateTime dateTime4 = tradeCommandClose3.Time.AddMilliseconds(num);
				CloseOrderResult(tradeCommandClose3, (tradeCommandClose3.CommandOrder.Side == OrderSide.Buy) ? prevBid : prevAsk, dateTime4 - tradeCommandClose3.Time, dateTime4, virtualOrder: false);
			}
		}
	}

	public void Tick(double bid, double ask, DateTime time)
	{
		this.bid = bid;
		this.ask = ask;
		tps.Tick(time);
		ExecuteBacktestCommands(time, providerTick: true);
		prevBid = bid;
		prevAsk = ask;
	}

	public void TickOnAnother(DateTime time)
	{
		ExecuteBacktestCommands(time);
	}

	public void Heartbeat(DateTime time)
	{
		tps.Heartbeat(time);
	}

	public string FormatPrice(double price)
	{
		return price.ToString(priceFormat, CultureInfo.InvariantCulture);
	}

	public int EmergencyClose()
	{
		if (connector != null)
		{
			List<OrderInformation> orders = connector.GetOrders(Symbol, magic, 0);
			foreach (OrderInformation item in orders)
			{
				if (connector.Close(new OrderCloseRequest
				{
					Fill = emergencyCloseFill,
					CancelToken = threadStop,
					Symbol = Symbol,
					OrderId = item.Id,
					Price = (decimal)((item.Side == OrderSide.Buy) ? bid : ask),
					Volume = item.Volume,
					Side = item.Side,
					Slippage = ProviderModel.SlippagePtClose,
					Type = OrderType.Market,
					LifetimeMs = ProviderModel.LimitLifeTimeMsClose,
					Digits = digits,
					QuoteId = null,
					PlacedType = (int)ProviderModel.PlacedType,
					Magic = magic,
					Comment = ProviderModel.Comment
				}).Error == null)
				{
					TradeProcessorSlot[] array = slots;
					for (int i = 0; i < array.Length; i++)
					{
						array[i].Orders.Remove(item.Id);
					}
				}
			}
			return orders.Count;
		}
		return 0;
	}

	public TradeProcessorSlot[] GetSlots()
	{
		SlotsOrdersCount = 0;
		LiveOrdersCount = 0;
		if (backtest)
		{
			if (backtestCommands.Count > 0)
			{
				return null;
			}
		}
		else if (_commands.IsBusy())
		{
			return null;
		}
		if (connector != null)
		{
			if (!connector.IsLoggedIn())
			{
				return null;
			}
			List<string> list = new List<string>();
			List<OrderInformation> orders = connector.GetOrders(Symbol, magic, 0);
			LiveOrdersCount = orders.Count;
			TradeProcessorSlot[] array = slots;
			foreach (TradeProcessorSlot tradeProcessorSlot in array)
			{
				if (tradeProcessorSlot.Orders.Count <= 0)
				{
					continue;
				}
				list.Clear();
				foreach (TradeOrderInformation order in tradeProcessorSlot.Orders.Values)
				{
					if (orders.FirstOrDefault((OrderInformation x) => x.Id == order.Id) != null)
					{
						order.CalculateProfitPt(bid, ask, pointinv, OrderProfitMultiplier);
						order.CalculateProfitMoney(bid, ask, ContractSize);
						SlotsOrdersCount++;
					}
					else if ((DateTime.UtcNow - order.OpenTime).TotalSeconds > 5.0)
					{
						list.Add(order.Id);
					}
				}
				foreach (string item in list)
				{
					tradeProcessorSlot.Orders.Remove(item);
				}
			}
		}
		else
		{
			TradeProcessorSlot[] array = slots;
			for (int i = 0; i < array.Length; i++)
			{
				foreach (TradeOrderInformation value in array[i].Orders.Values)
				{
					value.CalculateProfitPt(bid, ask, pointinv, OrderProfitMultiplier);
					value.CalculateProfitMoney(bid, ask, ContractSize);
					SlotsOrdersCount++;
					LiveOrdersCount++;
				}
			}
		}
		return slots;
	}

	public TradeCommandOpen OpenOrder(TradeCommandOpenRequest request)
	{
		double price = ((request.Side == OrderSide.Buy) ? ask : bid);
		TradeCommandOpen tradeCommandOpen = new TradeCommandOpen(request.SlotNo, request.Reason, request.Fill, request.Side, price, request.Volume, request.CurrentTime, request.QuoteId, request.ForceMarketOrder, request.GapPt)
		{
			FastPrice = request.FastPrice
		};
		tradeCommandOpen.SentPrice = tradeCommandOpen.CommandPrice;
		tradeCommandOpen.SentOrderType = ((!tradeCommandOpen.ForceMarketOrder) ? openOrderType : OrderType.Market);
		if (tradeCommandOpen.SentOrderType == OrderType.Limit)
		{
			if (tradeCommandOpen.CommandSide == OrderSide.Buy)
			{
				tradeCommandOpen.SentPrice = Math.Round(tradeCommandOpen.SentPrice - (double)ProviderModel.LimitDistancePtOpen * point, digits);
			}
			else
			{
				tradeCommandOpen.SentPrice = Math.Round(tradeCommandOpen.SentPrice + (double)ProviderModel.LimitDistancePtOpen * point, digits);
			}
		}
		else if (tradeCommandOpen.SentOrderType == OrderType.Stop)
		{
			if (tradeCommandOpen.CommandSide == OrderSide.Buy)
			{
				tradeCommandOpen.SentPrice = Math.Round(tradeCommandOpen.SentPrice + (double)ProviderModel.LimitDistancePtOpen * point, digits);
			}
			else
			{
				tradeCommandOpen.SentPrice = Math.Round(tradeCommandOpen.SentPrice - (double)ProviderModel.LimitDistancePtOpen * point, digits);
			}
		}
		if (backtest)
		{
			backtestCommands.Enqueue(tradeCommandOpen);
			return tradeCommandOpen;
		}
		_commands.Enqueue(tradeCommandOpen);
		return tradeCommandOpen;
	}

	public static int CalculateOpenSlippage(OrderSide side, double commandPrice, double openPrice, double pointinv)
	{
		return (int)Math.Round(((side == OrderSide.Buy) ? (commandPrice - openPrice) : (openPrice - commandPrice)) * pointinv, 0);
	}

	private int CalculateOpenSlippage(OrderSide side, double commandPrice, double openPrice)
	{
		return CalculateOpenSlippage(side, commandPrice, openPrice, pointinv);
	}

	private void OpenOrderResult(TradeCommandOpen to, double openPrice, string id, TimeSpan executionTime, DateTime currentTime, TimeSpan pendingExecutionTime = default(TimeSpan))
	{
		bool flag = false;
		int num;
		if (backtest)
		{
			num = ((to.SentOrderType == OrderType.Market) ? 1 : 0);
			if (num != 0)
			{
				double num2 = ProviderModel.BacktestPosZeroOpenSlippagePercent;
				if (to.Reason == OrderReason.OpportunityOpen)
				{
					num2 = Math.Max(num2, ProviderModel.BacktestOppZeroOpenSlippagePercent);
				}
				else if (to.Reason == OrderReason.OpportunityClose)
				{
					num2 = Math.Max(num2, ProviderModel.BacktestOppZeroCloseSlippagePercent);
				}
				if (num2 > 0.0)
				{
					if (randomZeroSlippage == null)
					{
						randomZeroSlippage = new Random(currentTime.Microsecond);
					}
					if ((double)(randomZeroSlippage.Next(100) + 1) <= num2)
					{
						flag = true;
						openPrice = to.CommandPrice;
					}
				}
			}
		}
		else
		{
			num = 0;
		}
		TradeOrderInformation tradeOrderInformation = new TradeOrderInformation
		{
			Id = id,
			ConnectorNo = connectorNo,
			SlotNo = to.SlotNo,
			OpenPrice = openPrice,
			OpenTime = currentTime,
			OpenSlippagePt = CalculateOpenSlippage(to.CommandSide, to.CommandPrice, openPrice),
			OpenExecutionTimeMs = (int)executionTime.TotalMilliseconds,
			OpenPendingExecutionTimeMs = (int)pendingExecutionTime.TotalMilliseconds,
			OpenReason = to.Reason,
			Side = to.CommandSide,
			Volume = Math.Round(to.CommandVolume, 5),
			OpenGapPt = to.GapPt
		};
		if (num != 0)
		{
			int num3 = ProviderModel.BacktestPosOpenSlippagePt;
			if (to.Reason == OrderReason.OpportunityOpen)
			{
				num3 = Math.Max(num3, ProviderModel.BacktestOppOpenSlippagePt);
			}
			else if (to.Reason == OrderReason.OpportunityClose)
			{
				num3 = Math.Max(num3, ProviderModel.BacktestOppCloseSlippagePt);
			}
			if (num3 > 0 && !flag)
			{
				if (randomOpenSlippage == null)
				{
					randomOpenSlippage = new Random(currentTime.Microsecond);
				}
				int num4 = -randomOpenSlippage.Next(num3 + 1);
				if (tradeOrderInformation.OpenSlippagePt > num4)
				{
					tradeOrderInformation.OpenPrice = Math.Round((to.CommandSide == OrderSide.Buy) ? (to.CommandPrice - (double)num4 * point) : (to.CommandPrice + (double)num4 * point), digits);
					tradeOrderInformation.OpenSlippagePt = CalculateOpenSlippage(to.CommandSide, to.CommandPrice, tradeOrderInformation.OpenPrice);
					if (CalculateOpenSlippage(to.CommandSide, openPrice, tradeOrderInformation.OpenPrice) < -num3)
					{
						tradeOrderInformation.OpenPrice = Math.Round((to.CommandSide == OrderSide.Buy) ? (openPrice - (double)num4 * point) : (openPrice + (double)num4 * point), digits);
						tradeOrderInformation.OpenSlippagePt = CalculateOpenSlippage(to.CommandSide, to.CommandPrice, tradeOrderInformation.OpenPrice);
					}
				}
			}
		}
		to.ResultOrder = tradeOrderInformation;
		if (to.SlotNo >= 0 && to.SlotNo < slots.Length)
		{
			TradeProcessorSlot obj = slots[to.SlotNo];
			obj.Orders[id] = tradeOrderInformation;
			obj.LastDealPrice = openPrice;
			obj.Save();
		}
		to.FinishTime = currentTime;
		listener.CommandCompleted(this, to);
	}

	public TradeCommandClose CloseOrder(TradeCommandCloseRequest request)
	{
		double price = ((request.Order.Side == OrderSide.Buy) ? bid : ask);
		TradeCommandClose tradeCommandClose = new TradeCommandClose(request.Order, request.Reason, request.Fill, price, request.CurrentTime, request.QuoteId, virtualOrder: false, request.ForceMarketOrder, request.GapPt);
		tradeCommandClose.SentOrderType = ((!tradeCommandClose.ForceMarketOrder) ? closeOrderType : OrderType.Market);
		tradeCommandClose.SentPrice = tradeCommandClose.CommandPrice;
		bool flag = (request.Order.Side == OrderSide.Buy && request.GapPt > 0) || (request.Order.Side == OrderSide.Sell && request.GapPt < 0);
		bool flag2 = request.Reason == OrderReason.OpportunityOpen && !request.ForceMarketOrder;
		bool num = ProviderModel.CloseIgnoreWrongSideSignal && (ProviderModel.OrderTypeClose == ProviderOrderType.Limit || ProviderModel.OrderTypeClose == ProviderOrderType.StopLoss || ProviderModel.OrderTypeClose == ProviderOrderType.TakeProfit);
		bool flag3 = false;
		if ((num || ProviderModel.OrderTypeClose == ProviderOrderType.TakeProfitFilter) && !request.ForceMarketOrder && !flag)
		{
			if (!flag2)
			{
				tradeCommandClose.ResultError = $"Signal direction does not match the direction of the open trade for {tradeCommandClose.SentOrderType} close.";
				tradeCommandClose.SilentSkip = true;
				tradeCommandClose.FinishTime = request.CurrentTime;
				listener.CommandCompleted(this, tradeCommandClose);
				return tradeCommandClose;
			}
			tradeCommandClose.SentOrderType = OrderType.StopLoss;
			flag3 = true;
		}
		if (ProviderModel.OrderTypeClose == ProviderOrderType.TakeProfitStopLoss && !request.ForceMarketOrder)
		{
			if (flag)
			{
				tradeCommandClose.SentOrderType = OrderType.TakeProfit;
			}
			else
			{
				tradeCommandClose.SentOrderType = OrderType.StopLoss;
			}
		}
		bool flag4 = !request.ForceMarketOrder && !flag3 && (ProviderModel.OrderTypeClose == ProviderOrderType.Limit || ProviderModel.OrderTypeClose == ProviderOrderType.TakeProfit || ProviderModel.OrderTypeClose == ProviderOrderType.TakeProfitFilter);
		if (flag4 && ProviderModel.CloseDistanceMode == ProviderCloseDistanceMode.FastPrice)
		{
			double? fastPrice = request.FastPrice;
			if (fastPrice.HasValue)
			{
				double valueOrDefault = fastPrice.GetValueOrDefault();
				if (double.IsFinite(valueOrDefault) && !(valueOrDefault <= 0.0))
				{
					tradeCommandClose.SentPrice = Math.Round(valueOrDefault, digits);
					goto IL_0391;
				}
			}
			tradeCommandClose.ResultError = "Fast price close requires a valid fast quote (bid for a buy position, ask for a sell position).";
			tradeCommandClose.FinishTime = request.CurrentTime;
			listener.CommandCompleted(this, tradeCommandClose);
			return tradeCommandClose;
		}
		if (flag4 && ProviderModel.CloseDistanceMode == ProviderCloseDistanceMode.Gap)
		{
			tradeCommandClose.SentPrice = Math.Round(tradeCommandClose.SentPrice + (double)request.GapPt * point, digits);
		}
		else if (tradeCommandClose.SentOrderType == OrderType.TakeProfit || tradeCommandClose.SentOrderType == OrderType.Limit)
		{
			if (tradeCommandClose.CommandOrder.Side == OrderSide.Buy)
			{
				tradeCommandClose.SentPrice = Math.Round(tradeCommandClose.SentPrice + (double)ProviderModel.LimitDistancePtClose * point, digits);
			}
			else
			{
				tradeCommandClose.SentPrice = Math.Round(tradeCommandClose.SentPrice - (double)ProviderModel.LimitDistancePtClose * point, digits);
			}
		}
		else if (tradeCommandClose.SentOrderType == OrderType.StopLoss)
		{
			if (tradeCommandClose.CommandOrder.Side == OrderSide.Buy)
			{
				tradeCommandClose.SentPrice = Math.Round(tradeCommandClose.SentPrice - point * (double)ProviderModel.LimitDistancePtClose, digits);
			}
			else
			{
				tradeCommandClose.SentPrice = Math.Round(tradeCommandClose.SentPrice + point * (double)ProviderModel.LimitDistancePtClose, digits);
			}
		}
		goto IL_0391;
		IL_0391:
		if (backtest)
		{
			backtestCommands.Enqueue(tradeCommandClose);
			return tradeCommandClose;
		}
		_commands.Enqueue(tradeCommandClose);
		return tradeCommandClose;
	}

	public TradeCommandClose VirtualCloseOrder(TradeOrderInformation order, OrderReason reason, decimal price, DateTime currentTime)
	{
		TradeCommandClose tradeCommandClose = new TradeCommandClose(order, reason, FillPolicy.ANY, (double)price, currentTime, null, virtualOrder: true, forceMarketOrder: true);
		if (backtest)
		{
			CloseOrderResult(tradeCommandClose, tradeCommandClose.CommandPrice, TimeSpan.Zero, currentTime, virtualOrder: true);
			return tradeCommandClose;
		}
		_commands.Enqueue(tradeCommandClose);
		return tradeCommandClose;
	}

	public static int CalculateCloseSlippage(OrderSide side, double commandPrice, double closePrice, double pointinv)
	{
		return (int)Math.Round(((side == OrderSide.Buy) ? (closePrice - commandPrice) : (commandPrice - closePrice)) * pointinv, 0);
	}

	private int CalculateCloseSlippage(OrderSide side, double commandPrice, double closePrice)
	{
		return CalculateCloseSlippage(side, commandPrice, closePrice, pointinv);
	}

	private void CloseOrderResult(TradeCommandClose tc, double closePrice, TimeSpan executionTime, DateTime currentTime, bool virtualOrder, TimeSpan pendingExecutionTime = default(TimeSpan))
	{
		bool flag = false;
		int num;
		if (backtest && !virtualOrder)
		{
			num = ((tc.SentOrderType == OrderType.Market) ? 1 : 0);
			if (num != 0)
			{
				double num2 = ProviderModel.BacktestPosZeroCloseSlippagePercent;
				if (tc.Reason == OrderReason.OpportunityOpen)
				{
					num2 = Math.Max(num2, ProviderModel.BacktestOppZeroOpenSlippagePercent);
				}
				else if (tc.Reason == OrderReason.OpportunityClose)
				{
					num2 = Math.Max(num2, ProviderModel.BacktestOppZeroCloseSlippagePercent);
				}
				if (num2 > 0.0)
				{
					if (randomZeroSlippage == null)
					{
						randomZeroSlippage = new Random(currentTime.Microsecond);
					}
					if ((double)(randomZeroSlippage.Next(100) + 1) <= num2)
					{
						flag = true;
						closePrice = tc.CommandPrice;
					}
				}
			}
		}
		else
		{
			num = 0;
		}
		TradeOrderInformation commandOrder = tc.CommandOrder;
		commandOrder.CloseTime = currentTime;
		commandOrder.ClosePrice = closePrice;
		commandOrder.CloseExecutionTimeMs = (int)executionTime.TotalMilliseconds;
		commandOrder.ClosePendingExecutionTimeMs = (int)pendingExecutionTime.TotalMilliseconds;
		commandOrder.CloseSlippagePt = CalculateCloseSlippage(commandOrder.Side, tc.CommandPrice, closePrice);
		commandOrder.CloseReason = tc.Reason;
		commandOrder.CloseGapPt = tc.GapPt;
		if (num != 0)
		{
			int num3 = ProviderModel.BacktestPosCloseSlippagePt;
			if (tc.Reason == OrderReason.OpportunityOpen)
			{
				num3 = Math.Max(num3, ProviderModel.BacktestOppOpenSlippagePt);
			}
			else if (tc.Reason == OrderReason.OpportunityClose)
			{
				num3 = Math.Max(num3, ProviderModel.BacktestOppCloseSlippagePt);
			}
			if (num3 > 0 && !flag)
			{
				if (randomCloseSlippage == null)
				{
					randomCloseSlippage = new Random(currentTime.Microsecond);
				}
				int num4 = -randomCloseSlippage.Next(num3 + 1);
				if (commandOrder.CloseSlippagePt > num4)
				{
					commandOrder.ClosePrice = Math.Round((commandOrder.Side == OrderSide.Buy) ? (tc.CommandPrice + (double)num4 * point) : (tc.CommandPrice - (double)num4 * point), digits);
					commandOrder.CloseSlippagePt = CalculateCloseSlippage(commandOrder.Side, tc.CommandPrice, commandOrder.ClosePrice);
					if (CalculateCloseSlippage(commandOrder.Side, closePrice, commandOrder.ClosePrice) < -num3)
					{
						commandOrder.ClosePrice = Math.Round((commandOrder.Side == OrderSide.Buy) ? (closePrice + (double)num4 * point) : (closePrice - (double)num4 * point), digits);
						commandOrder.CloseSlippagePt = CalculateCloseSlippage(commandOrder.Side, tc.CommandPrice, commandOrder.ClosePrice);
					}
				}
			}
		}
		commandOrder.CalculateProfitPt(commandOrder.ClosePrice, commandOrder.ClosePrice, pointinv, OrderProfitMultiplier);
		SessionProfitPt += commandOrder.ProfitPtNormalized;
		tc.ResultOrder = commandOrder;
		if (commandOrder.SlotNo >= 0 && commandOrder.SlotNo < slots.Length)
		{
			TradeProcessorSlot obj = slots[commandOrder.SlotNo];
			obj.Orders.Remove(commandOrder.Id);
			obj.LastDealPrice = closePrice;
			obj.Save();
			SlotSessionBalancePt[commandOrder.SlotNo] += commandOrder.ProfitPtNormalized;
		}
		tc.FinishTime = currentTime;
		listener.CommandCompleted(this, tc);
	}

	private string NextOrderId()
	{
		backtestOrderId++;
		return backtestOrderId.ToString();
	}

	internal static void StopAll(TradeProcessor[] processors, StrategyStopOrders stopOrders, Action<string, DateTime> logError, Action<string, DateTime> logInfo)
	{
		TradeProcessor[] array = processors;
		foreach (TradeProcessor tradeProcessor in array)
		{
			if (tradeProcessor != null && !tradeProcessor.backtest)
			{
				tradeProcessor.threadStop.Set();
			}
		}
		array = processors;
		for (int i = 0; i < array.Length; i++)
		{
			array[i]?.Stop(wait: true);
		}
		if (!stopOrders.CloseRequested)
		{
			return;
		}
		array = processors;
		foreach (TradeProcessor processor in array)
		{
			if (processor == null || processor.backtest)
			{
				continue;
			}
			HashSet<string> hashSet = processor.slots.SelectMany((TradeProcessorSlot slot) => slot.Orders.Keys).ToHashSet(StringComparer.Ordinal);
			if (hashSet.Count == 0)
			{
				continue;
			}
			StrategyStopOrders.Close(stopOrders, processor.connector, processor.Symbol, processor.magic, 1, (decimal)processor.bid, (decimal)processor.ask, processor.emergencyCloseFill, processor.ProviderModel.SlippagePtClose, processor.ProviderModel.LimitLifeTimeMsClose, processor.digits, logError, logInfo, (int)processor.ProviderModel.PlacedType, (string id) =>
			{
				TradeProcessorSlot[] array2 = processor.slots;
				foreach (TradeProcessorSlot tradeProcessorSlot in array2)
				{
					if (tradeProcessorSlot.Orders.Remove(id))
					{
						tradeProcessorSlot.Save();
					}
				}
			}, hashSet);
		}
	}

	public void Stop(bool wait)
	{
		try
		{
			if (!backtest)
			{
				threadStop.Set();
				if (wait)
				{
					threadStopped.WaitOne();
				}
				if (_commands != null)
				{
					_commands.Dispose();
					_commands = null;
				}
			}
		}
		catch
		{
		}
	}

	public bool IsBusy()
	{
		if (_commands != null)
		{
			return _commands.IsBusy();
		}
		return false;
	}

	public List<OrderInformation> GetOrders()
	{
		if (connector == null || !connector.IsLoggedIn())
		{
			return new List<OrderInformation>();
		}
		return connector.GetOrders(Symbol, magic, 0);
	}
}
