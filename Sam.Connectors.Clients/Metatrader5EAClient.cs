using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using MtApi5;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class Metatrader5EAClient(string port, bool hiddenLogs) : ConnectorBase
{
	private MtApi5Client api;

	private readonly object syncTick = new object();

	private readonly object tradeSync = new object();

	private readonly HashSet<long> openedTickets = new HashSet<long>();

	private readonly Dictionary<string, TickEventArgs> symbolToTick = new Dictionary<string, TickEventArgs>();

	private volatile Mt5ConnectionState connectStatus = Mt5ConnectionState.Disconnected;

	private readonly ManualResetEvent statThreadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent statThreadStopped = new ManualResetEvent(initialState: true);

	private DateTime currentTime;

	public override string ViewId()
	{
		return "M5 EA " + port;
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

	private static ENUM_ORDER_TYPE_FILLING MapFillPolicy(FillPolicy fill)
	{
		return fill switch
		{
			FillPolicy.FOK => ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_FOK, 
			FillPolicy.IOC => ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_IOC, 
			_ => ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_RETURN, 
		};
	}

	private ENUM_ORDER_TYPE_FILLING ResolveFilling(string symbol, ENUM_ORDER_TYPE_FILLING fill)
	{
		if (fill != ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_RETURN)
		{
			return fill;
		}
		try
		{
			int num = (int)api.SymbolInfoInteger(symbol, ENUM_SYMBOL_INFO_INTEGER.SYMBOL_FILLING_MODE);
			if ((num & 1) != 0)
			{
				return ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_FOK;
			}
			if ((num & 2) != 0)
			{
				return ENUM_ORDER_TYPE_FILLING.ORDER_FILLING_IOC;
			}
		}
		catch
		{
		}
		return fill;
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
					api = new MtApi5Client();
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
					api.Connect("localhost", int.Parse(port)).GetAwaiter().GetResult();
					stopwatch.Stop();
					int value = (int)stopwatch.ElapsedMilliseconds;
					PingMs = $"{value}*";
					Leverage = (int)api.AccountInfoInteger(ENUM_ACCOUNT_INFO_INTEGER.ACCOUNT_LEVERAGE);
				}
				catch (Exception ex2)
				{
					OnLogError(ViewId() + " " + ex2.Message);
				}
				while (!statThreadStop.WaitOne(250))
				{
					if ((connectStatus == Mt5ConnectionState.Disconnected || connectStatus == Mt5ConnectionState.Failed) && (DateTime.UtcNow - utcNow).TotalSeconds >= 3.0)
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
						api.Disconnect();
					}
				}
				catch (Exception ex3)
				{
					OnLogError(ViewId() + " " + ex3.Message);
				}
				finally
				{
					connectStatus = Mt5ConnectionState.Disconnected;
					lock (syncTick)
					{
						symbolToTick.Clear();
					}
					api = null;
				}
			}
		}
		finally
		{
			connectStatus = Mt5ConnectionState.Disconnected;
			statThreadStopped.Set();
		}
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
			return connectStatus == Mt5ConnectionState.Connected;
		}
		return false;
	}

	private void Api_OnConnectionStateChanged(object sender, Mt5ConnectionEventArgs e)
	{
		bool flag = connectStatus == Mt5ConnectionState.Connected;
		connectStatus = e.Status;
		if (connectStatus == Mt5ConnectionState.Connected)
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

	private void Api_OnQuote(object sender, Mt5QuoteEventArgs args)
	{
		TickEventArgs e = null;
		lock (syncTick)
		{
			try
			{
				Balance = (decimal)api.AccountInfoDouble(ENUM_ACCOUNT_INFO_DOUBLE.ACCOUNT_BALANCE);
			}
			catch
			{
			}
			try
			{
				Equity = (decimal)api.AccountInfoDouble(ENUM_ACCOUNT_INFO_DOUBLE.ACCOUNT_EQUITY);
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
			currentTime = args.Quote.Time;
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
						api.SymbolSelect(symbol, selected: true);
					}
					else
					{
						api.SymbolSelect(symbol, selected: true);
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
			int num = api.PositionsTotal();
			for (int i = 0; i < num; i++)
			{
				ulong num2 = api.PositionGetTicket(i);
				if (num2 != 0L)
				{
					long num3 = api.PositionGetInteger(ENUM_POSITION_PROPERTY_INTEGER.POSITION_TYPE);
					if ((num3 == 0L || num3 == 1) && (magic <= 0 || api.PositionGetInteger(ENUM_POSITION_PROPERTY_INTEGER.POSITION_MAGIC) == magic) && !(api.PositionGetString(ENUM_POSITION_PROPERTY_STRING.POSITION_SYMBOL) != symbol))
					{
						list.Add(new OrderInformation
						{
							Symbol = symbol,
							Side = ((num3 != 0L) ? OrderSide.Sell : OrderSide.Buy),
							Magic = (int)api.PositionGetInteger(ENUM_POSITION_PROPERTY_INTEGER.POSITION_MAGIC),
							Id = num2.ToString(),
							OpenPrice = (decimal)api.PositionGetDouble(ENUM_POSITION_PROPERTY_DOUBLE.POSITION_PRICE_OPEN),
							OpenTime = DateTime.UnixEpoch.AddSeconds(api.PositionGetInteger(ENUM_POSITION_PROPERTY_INTEGER.POSITION_TIME)),
							Volume = (decimal)api.PositionGetDouble(ENUM_POSITION_PROPERTY_DOUBLE.POSITION_VOLUME),
							PnL = (decimal)(api.PositionGetDouble(ENUM_POSITION_PROPERTY_DOUBLE.POSITION_PROFIT) + api.PositionGetDouble(ENUM_POSITION_PROPERTY_DOUBLE.POSITION_SWAP))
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
		ENUM_ORDER_TYPE_FILLING fill = MapFillPolicy(request.Fill);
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
			double sl = 0.0;
			double tp = 0.0;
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
								tp = (double)Math.Round(price + (decimal)((side == OrderSide.Buy) ? 1 : (-1)) * result * num, digits);
							}
						}
						else if (text.StartsWith("TP_PRICE:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out var result2))
							{
								tp = (double)Math.Round(result2, digits);
							}
						}
						else if (text.StartsWith("SL_PIPS:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(8), NumberStyles.Any, CultureInfo.InvariantCulture, out var result3))
							{
								sl = (double)Math.Round(price + (decimal)((side != OrderSide.Buy) ? 1 : (-1)) * result3 * num, digits);
							}
						}
						else if (text.StartsWith("SL_PRICE:", StringComparison.OrdinalIgnoreCase) && decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out result4))
						{
							sl = (double)Math.Round(result4, digits);
						}
					}
				}
			}
			catch
			{
			}
			ENUM_ORDER_TYPE type2 = type switch
			{
				OrderType.Limit => (side == OrderSide.Buy) ? ENUM_ORDER_TYPE.ORDER_TYPE_BUY_LIMIT : ENUM_ORDER_TYPE.ORDER_TYPE_SELL_LIMIT, 
				OrderType.Stop => (side == OrderSide.Buy) ? ENUM_ORDER_TYPE.ORDER_TYPE_BUY_STOP : ENUM_ORDER_TYPE.ORDER_TYPE_SELL_STOP, 
				_ => (side != OrderSide.Buy) ? ENUM_ORDER_TYPE.ORDER_TYPE_SELL : ENUM_ORDER_TYPE.ORDER_TYPE_BUY, 
			};
			lock (tradeSync)
			{
				MqlTradeRequest mqlTradeRequest = new MqlTradeRequest
				{
					Action = ((type == OrderType.Market) ? ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_DEAL : ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_PENDING),
					Type = type2,
					Symbol = symbol,
					Volume = (double)lot,
					Price = (double)price,
					Sl = sl,
					Tp = tp,
					Deviation = (ulong)slippage,
					Type_filling = ResolveFilling(symbol, fill),
					Type_time = ENUM_ORDER_TYPE_TIME.ORDER_TIME_GTC,
					Magic = (ulong)magic,
					Comment = (comment ?? "")
				};
				if (!api.OrderSend(mqlTradeRequest, out MqlTradeResult result5) || result5 == null)
				{
					throw new Exception($"OrderSend failed: {mqlTradeRequest} Retcode={result5?.Retcode} Comment={result5?.Comment}");
				}
				long order = (long)result5.Order;
				TimeSpan executionTime = DateTime.UtcNow - utcNow;
				if (type == OrderType.Market)
				{
					openedTickets.Add(order);
					return new OrderOpenResult
					{
						ExecutionTime = executionTime,
						PendingExecutionTime = TimeSpan.Zero,
						Id = order.ToString(),
						OpenPrice = (decimal)((result5.Price != 0.0) ? result5.Price : mqlTradeRequest.Price)
					};
				}
				int num2 = lifeTimeMs;
				int num3 = 50;
				while (num2 > 0)
				{
					(double, long)? tuple = CheckIsMarket(order);
					if (tuple.HasValue)
					{
						openedTickets.Add(order);
						return new OrderOpenResult
						{
							ExecutionTime = executionTime,
							PendingExecutionTime = DateTime.UtcNow - utcNow,
							Id = order.ToString(),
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
					Thread.Sleep(num3);
					num2 -= num3;
				}
				while (true)
				{
					try
					{
						if (CheckIsPending(order).HasValue)
						{
							api.OrderSend(new MqlTradeRequest
							{
								Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_REMOVE,
								Order = (ulong)order
							}, out MqlTradeResult _);
						}
					}
					catch
					{
					}
					try
					{
						(long, double)? tuple2 = CheckIsHistoryPending(order);
						if (tuple2.HasValue)
						{
							if (tuple2.Value.Item1 == 4 || tuple2.Value.Item1 == 3)
							{
								openedTickets.Add(order);
								return new OrderOpenResult
								{
									ExecutionTime = executionTime,
									PendingExecutionTime = DateTime.UtcNow - utcNow,
									Id = order.ToString(),
									OpenPrice = (decimal)tuple2.Value.Item2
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
						(double, long)? tuple3 = CheckIsMarket(order);
						if (tuple3.HasValue)
						{
							openedTickets.Add(order);
							return new OrderOpenResult
							{
								ExecutionTime = executionTime,
								PendingExecutionTime = DateTime.UtcNow - utcNow,
								Id = order.ToString(),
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
					Thread.Sleep(num3);
				}
				return new OrderOpenResult
				{
					Error = "Connection lost; order state is unconfirmed.",
					ExecutionTime = executionTime
				};
			}
		}
		catch (Exception ex)
		{
			TimeSpan executionTime2 = DateTime.UtcNow - utcNow;
			return new OrderOpenResult
			{
				Error = ex.Message,
				ExecutionTime = executionTime2
			};
		}
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		ENUM_ORDER_TYPE_FILLING fill = MapFillPolicy(request.Fill);
		ManualResetEvent cancelToken = request.CancelToken;
		string symbol = request.Symbol;
		string orderId = request.OrderId;
		decimal price = request.Price;
		decimal volume = request.Volume;
		OrderSide side = request.Side;
		int magic = request.Magic;
		int slippage = request.Slippage;
		OrderType type = request.Type;
		int lifetimeMs = request.LifetimeMs;
		string comment = request.Comment;
		try
		{
			long num = long.Parse(orderId);
			if (type == OrderType.Limit && api.AccountInfoInteger(ENUM_ACCOUNT_INFO_INTEGER.ACCOUNT_MARGIN_MODE) != 0L)
			{
				return new OrderCloseResult
				{
					Error = "MT5 Limit closing requires a confirmed Netting account.",
					ExecutionTime = TimeSpan.Zero
				};
			}
			lock (tradeSync)
			{
				MqlTradeResult result3;
				switch (type)
				{
				case OrderType.StopLoss:
				case OrderType.TakeProfit:
				{
					double tp = ((type == OrderType.TakeProfit) ? ((double)price) : 0.0);
					double sl = ((type == OrderType.StopLoss) ? ((double)price) : 0.0);
					api.OrderSend(new MqlTradeRequest
					{
						Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_SLTP,
						Position = (ulong)num,
						Symbol = symbol,
						Sl = sl,
						Tp = tp
					}, out result3);
					TimeSpan executionTime2 = DateTime.UtcNow - utcNow;
					int num6 = lifetimeMs;
					int num7 = 50;
					while (num6 > 0)
					{
						double? num8 = CheckIsHistoryPositions(num);
						(double, long)? tuple3 = CheckIsMarket(num);
						if (num8.HasValue && !tuple3.HasValue)
						{
							openedTickets.Remove(num);
							return new OrderCloseResult
							{
								ClosePrice = (decimal)num8.Value,
								ExecutionTime = executionTime2,
								PendingExecutionTime = DateTime.UtcNow - utcNow
							};
						}
						if (cancelToken.WaitOne(0))
						{
							return new OrderCloseResult
							{
								Error = "Operation cancelled; order state is unconfirmed.",
								ExecutionTime = executionTime2
							};
						}
						if (!IsLoggedIn())
						{
							return new OrderCloseResult
							{
								Error = "Connection lost; order state is unconfirmed.",
								ExecutionTime = executionTime2
							};
						}
						Thread.Sleep(num7);
						num6 -= num7;
					}
					while (true)
					{
						try
						{
							if (CheckIsMarket(num).HasValue)
							{
								api.OrderSend(new MqlTradeRequest
								{
									Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_SLTP,
									Position = (ulong)num,
									Symbol = symbol,
									Sl = 0.0,
									Tp = 0.0
								}, out result3);
								return new OrderCloseResult
								{
									Error = "Timed out.",
									ExecutionTime = executionTime2
								};
							}
						}
						catch
						{
						}
						try
						{
							double? num9 = CheckIsHistoryPositions(num);
							(double, long)? tuple4 = CheckIsMarket(num);
							if (num9.HasValue && !tuple4.HasValue)
							{
								openedTickets.Remove(num);
								return new OrderCloseResult
								{
									ClosePrice = (decimal)num9.Value,
									ExecutionTime = executionTime2,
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
								ExecutionTime = executionTime2
							};
						}
						if (!IsLoggedIn())
						{
							break;
						}
						Thread.Sleep(num7);
					}
					return new OrderCloseResult
					{
						Error = "Connection lost; order state is unconfirmed.",
						ExecutionTime = executionTime2
					};
				}
				case OrderType.Limit:
				{
					MqlTradeRequest mqlTradeRequest = new MqlTradeRequest
					{
						Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_PENDING,
						Type = ((side == OrderSide.Buy) ? ENUM_ORDER_TYPE.ORDER_TYPE_SELL_LIMIT : ENUM_ORDER_TYPE.ORDER_TYPE_BUY_LIMIT),
						Symbol = symbol,
						Volume = (double)volume,
						Price = (double)price,
						Deviation = (ulong)slippage,
						Type_filling = ResolveFilling(symbol, fill),
						Type_time = ENUM_ORDER_TYPE_TIME.ORDER_TIME_GTC,
						Magic = (ulong)magic,
						Comment = (comment ?? "")
					};
					if (!api.OrderSend(mqlTradeRequest, out MqlTradeResult result2) || result2 == null)
					{
						throw new Exception($"OrderSend failed: {mqlTradeRequest} Retcode={result2?.Retcode} Comment={result2?.Comment}");
					}
					long order = (long)result2.Order;
					int num2 = lifetimeMs;
					int num3 = 50;
					while (num2 > 0)
					{
						(long, double)? tuple = CheckIsHistoryPending(order);
						if (tuple.HasValue && tuple.Value.Item1 == 4)
						{
							double? num4 = CheckIsHistoryPositions(num);
							if (num4.HasValue)
							{
								openedTickets.Remove(num);
								return new OrderCloseResult
								{
									ClosePrice = (decimal)num4.Value,
									ExecutionTime = DateTime.UtcNow - utcNow,
									PendingExecutionTime = DateTime.UtcNow - utcNow
								};
							}
						}
						if (cancelToken.WaitOne(0))
						{
							return new OrderCloseResult
							{
								Error = "Operation cancelled; order state is unconfirmed.",
								ExecutionTime = DateTime.UtcNow - utcNow
							};
						}
						if (!IsLoggedIn())
						{
							return new OrderCloseResult
							{
								Error = "Connection lost; order state is unconfirmed.",
								ExecutionTime = DateTime.UtcNow - utcNow
							};
						}
						Thread.Sleep(num3);
						num2 -= num3;
					}
					while (true)
					{
						try
						{
							if (CheckIsPending(order).HasValue)
							{
								api.OrderSend(new MqlTradeRequest
								{
									Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_REMOVE,
									Order = (ulong)order
								}, out result3);
								return new OrderCloseResult
								{
									Error = "Timed out.",
									ExecutionTime = DateTime.UtcNow - utcNow
								};
							}
						}
						catch
						{
						}
						try
						{
							(long, double)? tuple2 = CheckIsHistoryPending(order);
							if (tuple2.HasValue && tuple2.Value.Item1 == 4)
							{
								double? num5 = CheckIsHistoryPositions(num);
								if (num5.HasValue)
								{
									openedTickets.Remove(num);
									return new OrderCloseResult
									{
										ClosePrice = (decimal)num5.Value,
										ExecutionTime = DateTime.UtcNow - utcNow,
										PendingExecutionTime = DateTime.UtcNow - utcNow
									};
								}
							}
							if (tuple2.HasValue && (tuple2.Value.Item1 == 2 || tuple2.Value.Item1 == 5 || tuple2.Value.Item1 == 6))
							{
								return new OrderCloseResult
								{
									Error = "Timed out.",
									ExecutionTime = DateTime.UtcNow - utcNow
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
								ExecutionTime = DateTime.UtcNow - utcNow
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
						ExecutionTime = DateTime.UtcNow - utcNow
					};
				}
				default:
				{
					bool flag = api.OrderSend(new MqlTradeRequest
					{
						Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_DEAL,
						Position = (ulong)num,
						Type = ((side == OrderSide.Buy) ? ENUM_ORDER_TYPE.ORDER_TYPE_SELL : ENUM_ORDER_TYPE.ORDER_TYPE_BUY),
						Symbol = symbol,
						Volume = (double)volume,
						Price = (double)price,
						Deviation = (ulong)slippage,
						Type_filling = ResolveFilling(symbol, fill),
						Magic = (ulong)magic,
						Comment = (comment ?? "")
					}, out MqlTradeResult result);
					TimeSpan executionTime = DateTime.UtcNow - utcNow;
					openedTickets.Remove(num);
					if (!flag || result == null)
					{
						return new OrderCloseResult
						{
							Error = $"OrderSend failed. Retcode={result?.Retcode} Comment={result?.Comment}",
							ExecutionTime = executionTime
						};
					}
					return new OrderCloseResult
					{
						ClosePrice = (decimal)((result.Price != 0.0) ? result.Price : ((double)price)),
						ExecutionTime = executionTime,
						PendingExecutionTime = TimeSpan.Zero
					};
				}
				}
			}
		}
		catch (Exception ex)
		{
			TimeSpan executionTime3 = DateTime.UtcNow - utcNow;
			SynchronizeOrders(symbol, cancelToken);
			return new OrderCloseResult
			{
				Error = ex.Message,
				ExecutionTime = executionTime3
			};
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string symbol = request.Symbol;
		string orderId = request.OrderId;
		_ = request.Side;
		decimal slPrice = request.SlPrice;
		decimal tpPrice = request.TpPrice;
		int magic = request.Magic;
		string comment = request.Comment;
		try
		{
			long position = long.Parse(orderId);
			lock (tradeSync)
			{
				api.OrderSend(new MqlTradeRequest
				{
					Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_SLTP,
					Position = (ulong)position,
					Symbol = symbol,
					Sl = (double)slPrice,
					Tp = (double)tpPrice,
					Magic = (ulong)magic,
					Comment = (comment ?? "")
				}, out MqlTradeResult _);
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
			long order = long.Parse(id);
			lock (tradeSync)
			{
				api.OrderSend(new MqlTradeRequest
				{
					Action = ENUM_TRADE_REQUEST_ACTIONS.TRADE_ACTION_REMOVE,
					Order = (ulong)order
				}, out MqlTradeResult _);
			}
			return true;
		}
		catch
		{
		}
		return false;
	}

	private (double openPrice, long type)? CheckIsMarket(long ticket)
	{
		if (!api.PositionSelectByTicket((ulong)ticket))
		{
			return null;
		}
		long num = api.PositionGetInteger(ENUM_POSITION_PROPERTY_INTEGER.POSITION_TYPE);
		if (num == 0L || num == 1)
		{
			return (api.PositionGetDouble(ENUM_POSITION_PROPERTY_DOUBLE.POSITION_PRICE_OPEN), num);
		}
		return null;
	}

	private long? CheckIsPending(long ticket)
	{
		if (!api.OrderSelect((ulong)ticket))
		{
			return null;
		}
		long num = api.OrderGetInteger(ENUM_ORDER_PROPERTY_INTEGER.ORDER_TYPE);
		if (num == 2 || num == 3 || num == 4 || num == 5)
		{
			return num;
		}
		return null;
	}

	private (long state, double openPrice)? CheckIsHistoryPending(long ticket)
	{
		api.HistorySelect(DateTime.Now.AddDays(-1.0), DateTime.Now.AddDays(1.0));
		int num = api.HistoryOrdersTotal();
		for (int i = 0; i < num; i++)
		{
			ulong num2 = api.HistoryOrderGetTicket(i);
			if (num2 == (ulong)ticket)
			{
				return (api.HistoryOrderGetInteger(num2, ENUM_ORDER_PROPERTY_INTEGER.ORDER_STATE), api.HistoryOrderGetDouble(num2, ENUM_ORDER_PROPERTY_DOUBLE.ORDER_PRICE_OPEN));
			}
		}
		return null;
	}

	private double? CheckIsHistoryPositions(long ticket)
	{
		api.HistorySelectByPosition(ticket);
		int num = api.HistoryDealsTotal();
		for (int i = 0; i < num; i++)
		{
			ulong ticketNumber = api.HistoryDealGetTicket(i);
			if (api.HistoryDealGetInteger(ticketNumber, ENUM_DEAL_PROPERTY_INTEGER.DEAL_POSITION_ID) == ticket)
			{
				long num2 = api.HistoryDealGetInteger(ticketNumber, ENUM_DEAL_PROPERTY_INTEGER.DEAL_ENTRY);
				if (num2 == 1 || num2 == 2)
				{
					return api.HistoryDealGetDouble(ticketNumber, ENUM_DEAL_PROPERTY_DOUBLE.DEAL_PRICE);
				}
			}
		}
		return null;
	}
}
