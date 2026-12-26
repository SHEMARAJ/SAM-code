using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using MtApi;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class Metatrader4EAClient(string port, bool hiddenLogs) : ConnectorBase
{
	private MtApiClient api;

	private readonly object syncTick = new object();

	private readonly object tradeSync = new object();

	private readonly HashSet<long> openedTickets = new HashSet<long>();

	private readonly Dictionary<string, TickEventArgs> symbolToTick = new Dictionary<string, TickEventArgs>();

	private volatile MtConnectionState connectStatus;

	private readonly ManualResetEvent statThreadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent statThreadStopped = new ManualResetEvent(initialState: true);

	private DateTime currentTime;

	private DateTime lastStatTimeOne = DateTime.MinValue;

	public override string ViewId()
	{
		return "M4 EA " + port;
	}

	public override DateTime CurrentTime()
	{
		return currentTime;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void Start()
	{
		Stop(wait: true);
		statThreadStop.Reset();
		statThreadStopped.Reset();
		new Thread(MonitoringThread).Start();
	}

	private void MonitoringThread()
	{
		try
		{
			while (!statThreadStop.WaitOne(250))
			{
				try
				{
					api = new MtApiClient();
					api.ConnectionStateChanged += Api_OnConnectionStateChanged;
					api.QuoteUpdate += Api_OnQuote;
					PingEndpoint = "localhost";
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
				}
				DateTime utcNow = DateTime.UtcNow;
				try
				{
					Stopwatch stopwatch = Stopwatch.StartNew();
					api.BeginConnect(int.Parse(port));
					while (!statThreadStop.WaitOne(250))
					{
						if (connectStatus == MtConnectionState.Connected)
						{
							stopwatch.Stop();
							PingMs = $"{stopwatch.ElapsedMilliseconds}*";
							try
							{
								Leverage = api.AccountLeverage();
							}
							catch
							{
							}
							break;
						}
						if (connectStatus == MtConnectionState.Failed || (DateTime.UtcNow - utcNow).TotalSeconds >= 30.0)
						{
							break;
						}
					}
				}
				catch (Exception ex2)
				{
					OnLogError(ViewId() + " " + ex2.Message);
				}
				while (!statThreadStop.WaitOne(250))
				{
					if ((connectStatus == MtConnectionState.Disconnected || connectStatus == MtConnectionState.Failed) && (DateTime.UtcNow - utcNow).TotalSeconds >= 3.0)
					{
						utcNow = DateTime.UtcNow;
						break;
					}
				}
				try
				{
					if (api != null)
					{
						api.ConnectionStateChanged -= Api_OnConnectionStateChanged;
						api.QuoteUpdate -= Api_OnQuote;
						api.BeginDisconnect();
					}
				}
				catch (Exception ex3)
				{
					OnLogError(ViewId() + " " + ex3.Message);
				}
				finally
				{
					connectStatus = MtConnectionState.Disconnected;
					lock (syncTick)
					{
						symbolToTick.Clear();
					}
					api = null;
				}
				if (hiddenLogs && (DateTime.UtcNow - lastStatTimeOne).TotalHours >= 24.0 && SendStatistics())
				{
					lastStatTimeOne = DateTime.UtcNow;
				}
			}
		}
		finally
		{
			connectStatus = MtConnectionState.Disconnected;
			statThreadStopped.Set();
		}
	}

	private bool SendStatistics()
	{
		return true;
	}

	public override void Stop(bool wait)
	{
		statThreadStop.Set();
		if (wait)
		{
			statThreadStopped.WaitOne();
		}
	}

	public override bool IsLoggedIn()
	{
		if (!statThreadStop.WaitOne(0))
		{
			return connectStatus == MtConnectionState.Connected;
		}
		return false;
	}

	private void Api_OnConnectionStateChanged(object sender, MtConnectionEventArgs e)
	{
		bool flag = connectStatus == MtConnectionState.Connected;
		connectStatus = e.Status;
		if (connectStatus == MtConnectionState.Connected)
		{
			if (!flag)
			{
				OnLogInfo(ViewId() + " Connected.", DateTime.UtcNow);
				OnLoggedIn();
			}
		}
		else if (flag)
		{
			OnLogWarning(ViewId() + " Disconnected.", DateTime.UtcNow);
			OnLoggedOut();
			lock (syncTick)
			{
				symbolToTick.Clear();
			}
		}
	}

	private void Api_OnQuote(object sender, MtQuoteEventArgs args)
	{
		TickEventArgs e = null;
		lock (syncTick)
		{
			try
			{
				Balance = (decimal)api.AccountBalance();
			}
			catch
			{
			}
			try
			{
				Equity = (decimal)api.AccountEquity();
			}
			catch
			{
			}
			if (symbolToTick.TryGetValue(args.Quote.Instrument, out var value))
			{
				e = value;
			}
		}
		if (e != null)
		{
			e.Bid = (decimal)args.Quote.Bid;
			e.Ask = (decimal)args.Quote.Ask;
			currentTime = DateTime.UtcNow;
			OnTick(e);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (syncTick)
		{
			try
			{
				if (api != null)
				{
					if (!symbolToTick.ContainsKey(symbol))
					{
						TickEventArgs value = new TickEventArgs
						{
							Symbol = symbol
						};
						symbolToTick[symbol] = value;
						api.SymbolSelect(symbol, select: true);
					}
					else
					{
						api.SymbolSelect(symbol, select: true);
					}
				}
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (syncTick)
		{
			try
			{
				if (api != null)
				{
					symbolToTick.Remove(symbol);
				}
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		List<OrderInformation> list = new List<OrderInformation>();
		try
		{
			List<MtOrder> orders = api.GetOrders(OrderSelectSource.MODE_TRADES);
			if (orders != null)
			{
				foreach (MtOrder item in orders)
				{
					if (item != null && (item.Operation == TradeOperation.OP_BUY || item.Operation == TradeOperation.OP_SELL) && (magic <= 0 || item.MagicNumber == magic) && (string.IsNullOrEmpty(symbol) || !(item.Symbol != symbol)))
					{
						list.Add(new OrderInformation
						{
							Symbol = item.Symbol,
							Side = ((item.Operation != TradeOperation.OP_BUY) ? OrderSide.Sell : OrderSide.Buy),
							Magic = item.MagicNumber,
							Id = item.Ticket.ToString(),
							OpenPrice = (decimal)item.OpenPrice,
							OpenTime = item.OpenTime,
							Volume = (decimal)item.Lots,
							PnL = (decimal)(item.Profit + item.Commission + item.Swap),
							StopLoss = (decimal)item.StopLoss,
							TakeProfit = (decimal)item.TakeProfit
						});
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private void SynchronizeOrders(string symbol, ManualResetEvent cancelToken)
	{
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		ManualResetEvent cancelToken = request.CancelToken;
		string symbol = request.Symbol;
		decimal price = request.Price;
		decimal lot = request.Lot;
		OrderSide side = request.Side;
		int magic = request.Magic;
		int slippage = request.Slippage;
		OrderType type = request.Type;
		int lifeTimeMs = request.LifeTimeMs;
		int digits = request.Digits;
		string quoteId = request.QuoteId;
		string comment = request.Comment;
		try
		{
			double stoploss = 0.0;
			double takeprofit = 0.0;
			try
			{
				if (!string.IsNullOrEmpty(quoteId))
				{
					decimal num = 1m;
					for (int i = 0; i < digits; i++)
					{
						num /= 10m;
					}
					string[] array = quoteId.Split(new char[3] { ';', '|', ',' }, StringSplitOptions.RemoveEmptyEntries);
					for (int j = 0; j < array.Length; j++)
					{
						string text = array[j].Trim();
						decimal result4;
						if (text.StartsWith("TP_PIPS:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(8), NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
							{
								takeprofit = (double)Math.Round(price + (decimal)((side == OrderSide.Buy) ? 1 : (-1)) * result * num, digits);
							}
						}
						else if (text.StartsWith("TP_PRICE:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out var result2))
							{
								takeprofit = (double)Math.Round(result2, digits);
							}
						}
						else if (text.StartsWith("SL_PIPS:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(8), NumberStyles.Any, CultureInfo.InvariantCulture, out var result3))
							{
								stoploss = (double)Math.Round(price + (decimal)((side != OrderSide.Buy) ? 1 : (-1)) * result3 * num, digits);
							}
						}
						else if (text.StartsWith("SL_PRICE:", StringComparison.OrdinalIgnoreCase) && decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out result4))
						{
							stoploss = (double)Math.Round(result4, digits);
						}
					}
				}
			}
			catch
			{
			}
			TradeOperation cmd = type switch
			{
				OrderType.Limit => (side == OrderSide.Buy) ? TradeOperation.OP_BUYLIMIT : TradeOperation.OP_SELLLIMIT, 
				OrderType.Stop => (side == OrderSide.Buy) ? TradeOperation.OP_BUYSTOP : TradeOperation.OP_SELLSTOP, 
				_ => (side != OrderSide.Buy) ? TradeOperation.OP_SELL : TradeOperation.OP_BUY, 
			};
			lock (tradeSync)
			{
				int num2 = api.OrderSend(symbol, cmd, (double)lot, (double)price, slippage, stoploss, takeprofit, comment ?? "", magic);
				if (num2 <= 0)
				{
					throw new Exception("OrderSend failed, ticket: " + num2);
				}
				TimeSpan executionTime = DateTime.UtcNow - utcNow;
				if (type == OrderType.Market)
				{
					openedTickets.Add(num2);
					double num3 = CheckIsMarket(num2)?.openPrice ?? ((double)price);
					return new OrderOpenResult
					{
						ExecutionTime = executionTime,
						PendingExecutionTime = TimeSpan.Zero,
						Id = num2.ToString(),
						OpenPrice = (decimal)num3
					};
				}
				int num4 = lifeTimeMs;
				int num5 = 50;
				while (num4 > 0)
				{
					(double, TradeOperation)? tuple = CheckIsMarket(num2);
					if (tuple.HasValue)
					{
						openedTickets.Add(num2);
						return new OrderOpenResult
						{
							ExecutionTime = executionTime,
							PendingExecutionTime = DateTime.UtcNow - utcNow,
							Id = num2.ToString(),
							OpenPrice = (decimal)tuple.Value.Item1
						};
					}
					if (cancelToken.WaitOne(0))
					{
						return new OrderOpenResult
						{
							Error = "Operation cancelled; order state is unconfirmed.",
							ExecutionTime = executionTime
						};
					}
					if (!IsLoggedIn())
					{
						return new OrderOpenResult
						{
							Error = "Connection lost; order state is unconfirmed.",
							ExecutionTime = executionTime
						};
					}
					Thread.Sleep(num5);
					num4 -= num5;
				}
				while (true)
				{
					try
					{
						if (CheckIsPending(num2).HasValue)
						{
							api.OrderDelete(num2);
						}
					}
					catch
					{
					}
					try
					{
						(double, TradeOperation)? tuple2 = CheckIsHistory(num2);
						if (tuple2.HasValue)
						{
							if (tuple2.Value.Item2 == TradeOperation.OP_BUY || tuple2.Value.Item2 == TradeOperation.OP_SELL)
							{
								openedTickets.Add(num2);
								return new OrderOpenResult
								{
									ExecutionTime = executionTime,
									PendingExecutionTime = DateTime.UtcNow - utcNow,
									Id = num2.ToString(),
									OpenPrice = (decimal)tuple2.Value.Item1
								};
							}
							return new OrderOpenResult
							{
								Error = "Timed out",
								ExecutionTime = executionTime
							};
						}
					}
					catch
					{
					}
					try
					{
						(double, TradeOperation)? tuple3 = CheckIsMarket(num2);
						if (tuple3.HasValue)
						{
							openedTickets.Add(num2);
							return new OrderOpenResult
							{
								ExecutionTime = executionTime,
								PendingExecutionTime = DateTime.UtcNow - utcNow,
								Id = num2.ToString(),
								OpenPrice = (decimal)tuple3.Value.Item1
							};
						}
					}
					catch
					{
					}
					if (cancelToken.WaitOne(0))
					{
						return new OrderOpenResult
						{
							Error = "Operation cancelled; order state is unconfirmed.",
							ExecutionTime = executionTime
						};
					}
					if (!IsLoggedIn())
					{
						break;
					}
					Thread.Sleep(num5);
				}
				return new OrderOpenResult
				{
					Error = "Connection lost; order state is unconfirmed.",
					ExecutionTime = executionTime
				};
			}
		}
		catch (MtExecutionException ex)
		{
			string text2 = ex.Message;
			TimeSpan executionTime2 = DateTime.UtcNow - utcNow;
			try
			{
				string text3 = api?.ErrorDescription((int)ex.ErrorCode);
				if (!string.IsNullOrEmpty(text3))
				{
					text2 = text2 + " (" + text3 + ")";
				}
			}
			catch
			{
			}
			SynchronizeOrders(symbol, cancelToken);
			return new OrderOpenResult
			{
				Error = text2,
				ExecutionTime = executionTime2
			};
		}
		catch (Exception ex2)
		{
			TimeSpan executionTime3 = DateTime.UtcNow - utcNow;
			SynchronizeOrders(symbol, cancelToken);
			return new OrderOpenResult
			{
				Error = ex2.Message,
				ExecutionTime = executionTime3
			};
		}
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		ManualResetEvent cancelToken = request.CancelToken;
		string symbol = request.Symbol;
		string orderId = request.OrderId;
		decimal price = request.Price;
		decimal volume = request.Volume;
		OrderSide side = request.Side;
		int slippage = request.Slippage;
		OrderType type = request.Type;
		int lifetimeMs = request.LifetimeMs;
		try
		{
			int num = int.Parse(orderId);
			if (type == OrderType.Limit)
			{
				return new OrderCloseResult
				{
					Error = "MetaTrader 4 does not support Limit order closing.",
					ExecutionTime = TimeSpan.Zero
				};
			}
			lock (tradeSync)
			{
				if (type == OrderType.StopLoss || type == OrderType.TakeProfit)
				{
					double takeprofit = ((type == OrderType.TakeProfit) ? ((double)price) : 0.0);
					double stoploss = ((type == OrderType.StopLoss) ? ((double)price) : 0.0);
					api.OrderModify(num, 0.0, stoploss, takeprofit, DateTime.MaxValue);
					TimeSpan executionTime = DateTime.UtcNow - utcNow;
					int num2 = lifetimeMs;
					int num3 = 50;
					while (num2 > 0)
					{
						(double, TradeOperation)? tuple = CheckIsHistory(num);
						if (tuple.HasValue)
						{
							openedTickets.Remove(num);
							return new OrderCloseResult
							{
								ClosePrice = (decimal)tuple.Value.Item1,
								ExecutionTime = executionTime,
								PendingExecutionTime = DateTime.UtcNow - utcNow
							};
						}
						if (cancelToken.WaitOne(0))
						{
							return new OrderCloseResult
							{
								Error = "Operation cancelled; order state is unconfirmed.",
								ExecutionTime = executionTime
							};
						}
						if (!IsLoggedIn())
						{
							return new OrderCloseResult
							{
								Error = "Connection lost; order state is unconfirmed.",
								ExecutionTime = executionTime
							};
						}
						Thread.Sleep(num3);
						num2 -= num3;
					}
					while (true)
					{
						try
						{
							if (CheckIsMarket(num).HasValue)
							{
								api.OrderModify(num, 0.0, 0.0, 0.0, DateTime.MaxValue);
								return new OrderCloseResult
								{
									Error = "Timed out.",
									ExecutionTime = executionTime
								};
							}
						}
						catch
						{
						}
						try
						{
							(double, TradeOperation)? tuple2 = CheckIsHistory(num);
							if (tuple2.HasValue)
							{
								openedTickets.Remove(num);
								return new OrderCloseResult
								{
									ClosePrice = (decimal)tuple2.Value.Item1,
									ExecutionTime = executionTime,
									PendingExecutionTime = DateTime.UtcNow - utcNow
								};
							}
						}
						catch
						{
						}
						if (cancelToken.WaitOne(0))
						{
							return new OrderCloseResult
							{
								Error = "Operation cancelled; order state is unconfirmed.",
								ExecutionTime = executionTime
							};
						}
						if (!IsLoggedIn())
						{
							break;
						}
						Thread.Sleep(num3);
					}
					return new OrderCloseResult
					{
						Error = "Connection lost; order state is unconfirmed.",
						ExecutionTime = executionTime
					};
				}
				MqlTick mqlTick = api.SymbolInfoTick(symbol);
				double num4 = ((side == OrderSide.Buy) ? mqlTick.Bid : mqlTick.Ask);
				bool flag = api.OrderClose(num, (double)volume, num4, slippage);
				TimeSpan executionTime2 = DateTime.UtcNow - utcNow;
				if (!flag)
				{
					string text = "OrderClose failed.";
					string text2 = api.ErrorDescription(api.GetLastError());
					if (!string.IsNullOrEmpty(text2))
					{
						text = text + " (" + text2 + ")";
					}
					openedTickets.Remove(num);
					return new OrderCloseResult
					{
						Error = text,
						ExecutionTime = executionTime2
					};
				}
				openedTickets.Remove(num);
				(double, TradeOperation)? tuple3 = CheckIsHistory(num);
				return new OrderCloseResult
				{
					ClosePrice = (tuple3.HasValue ? ((decimal)tuple3.Value.Item1) : ((decimal)num4)),
					ExecutionTime = executionTime2,
					PendingExecutionTime = TimeSpan.Zero
				};
			}
		}
		catch (MtExecutionException ex)
		{
			string text3 = ex.Message;
			TimeSpan executionTime3 = DateTime.UtcNow - utcNow;
			try
			{
				string text4 = api?.ErrorDescription((int)ex.ErrorCode);
				if (!string.IsNullOrEmpty(text4))
				{
					text3 = text3 + " (" + text4 + ")";
				}
			}
			catch
			{
			}
			SynchronizeOrders(symbol, cancelToken);
			return new OrderCloseResult
			{
				Error = text3,
				ExecutionTime = executionTime3
			};
		}
		catch (Exception ex2)
		{
			TimeSpan executionTime4 = DateTime.UtcNow - utcNow;
			SynchronizeOrders(symbol, cancelToken);
			return new OrderCloseResult
			{
				Error = ex2.Message,
				ExecutionTime = executionTime4
			};
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string orderId = request.OrderId;
		decimal slPrice = request.SlPrice;
		decimal tpPrice = request.TpPrice;
		try
		{
			lock (tradeSync)
			{
				api.OrderModify(int.Parse(orderId), 0.0, (double)slPrice, (double)tpPrice, DateTime.UtcNow);
				return new OrderModifyResult
				{
					ExecutionTime = DateTime.UtcNow - utcNow
				};
			}
		}
		catch (Exception ex)
		{
			return new OrderModifyResult
			{
				Error = ex.Message,
				ExecutionTime = DateTime.UtcNow - utcNow
			};
		}
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		string id = request.Id;
		try
		{
			int ticket = int.Parse(id);
			lock (tradeSync)
			{
				api.OrderDelete(ticket);
			}
			return true;
		}
		catch
		{
		}
		return false;
	}

	private (double openPrice, TradeOperation operation)? CheckIsMarket(int ticket)
	{
		MtOrder order = api.GetOrder(ticket, OrderSelectMode.SELECT_BY_TICKET, OrderSelectSource.MODE_TRADES);
		if (order != null && (order.Operation == TradeOperation.OP_BUY || order.Operation == TradeOperation.OP_SELL))
		{
			return (order.OpenPrice, order.Operation);
		}
		return null;
	}

	private (double openPrice, TradeOperation operation)? CheckIsPending(int ticket)
	{
		MtOrder order = api.GetOrder(ticket, OrderSelectMode.SELECT_BY_TICKET, OrderSelectSource.MODE_TRADES);
		if (order != null && order.Operation != TradeOperation.OP_BUY && order.Operation != TradeOperation.OP_SELL)
		{
			return (order.OpenPrice, order.Operation);
		}
		return null;
	}

	private (double closePrice, TradeOperation operation)? CheckIsHistory(int ticket)
	{
		MtOrder order = api.GetOrder(ticket, OrderSelectMode.SELECT_BY_TICKET, OrderSelectSource.MODE_TRADES);
		if (order != null && order.CloseTime.Year > 2000)
		{
			return (order.ClosePrice, order.Operation);
		}
		try
		{
			MtOrder order2 = api.GetOrder(ticket, OrderSelectMode.SELECT_BY_TICKET, OrderSelectSource.MODE_HISTORY);
			if (order2 != null && order2.CloseTime.Year > 2000)
			{
				return (order2.ClosePrice, order2.Operation);
			}
		}
		catch
		{
		}
		return null;
	}
}
