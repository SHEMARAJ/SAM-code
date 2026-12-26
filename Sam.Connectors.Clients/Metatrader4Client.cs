using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using TradingAPI.MT4Server;
using Westernpips.Private7;
using Sam.Helpers;
using Sam.Services;

namespace Sam.Connectors.Clients;

public class Metatrader4Client(string login, string password, string server, bool hiddenLogs, bool serverIsIpAddress) : ConnectorBase
{
	private QuoteClient qc;

	private OrderClient oc;

	private string serverHost;

	private int serverPort;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: true);

	private readonly object sync = new object();

	private readonly object tradeSync = new object();

	private readonly HashSet<long> openedTickets = new HashSet<long>();

	private readonly Dictionary<string, TickEventArgs> symbolToTick = new Dictionary<string, TickEventArgs>();

	private DateTime currentTime;

	private DateTime lastStatTimeOne = DateTime.MinValue;

	private volatile bool connectionLost;

	private int connectedState;

	public override DateTime CurrentTime()
	{
		return currentTime;
	}

	public override string ViewId()
	{
		return "M4 " + login;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void Start()
	{
		Stop(wait: true);
		threadStop.Reset();
		threadStopped.Reset();
		new Thread(Thread).Start();
	}

	public override void Stop(bool wait)
	{
		threadStop.Set();
		if (wait)
		{
			threadStopped.WaitOne();
		}
	}

	public override bool IsLoggedIn()
	{
		lock (sync)
		{
			return qc != null && qc.Connected && oc != null;
		}
	}

	private static PlacedType MapPlacedType(int placedType)
	{
		return placedType switch
		{
			1 => PlacedType.Expert, 
			2 => PlacedType.Web, 
			3 => PlacedType.Mobile, 
			_ => PlacedType.Client, 
		};
	}

	public List<Order> GetAllHistory()
	{
		if (qc != null)
		{
			try
			{
				Order[] array = qc.DownloadOrderHistory(new DateTime(2000, 1, 1), DateTime.UtcNow.AddDays(10.0));
				if (array != null)
				{
					return array.ToList();
				}
			}
			catch
			{
			}
		}
		return new List<Order>();
	}

	private void Qc_OnDisconnect(object sender, DisconnectEventArgs args)
	{
		if (sender != qc)
		{
			return;
		}
		bool flag = Interlocked.Exchange(ref connectedState, 0) == 1;
		connectionLost = true;
		if (!flag)
		{
			return;
		}
		OnLogWarning(ViewId() + " Disconnected.", DateTime.UtcNow);
		OnLoggedOut();
		lock (sync)
		{
			symbolToTick.Clear();
		}
	}

	private void Thread()
	{
		while (!threadStop.WaitOne(250))
		{
			try
			{
				bool flag = false;
				bool flag2 = false;
				lock (sync)
				{
					if (qc == null)
					{
						if (serverIsIpAddress)
						{
							string[] array = server.Split(':');
							serverHost = array[0];
							serverPort = int.Parse(array[1]);
						}
						else
						{
							MainServer mainServer = QuoteClient.LoadSrv(server);
							serverHost = mainServer.Host;
							serverPort = mainServer.Port;
						}
						qc = new QuoteClient(int.Parse(login), password, serverHost, serverPort)
						{
							PathForSavingSym = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".tmp"),
							LoginIdTimeoutMs = 30000
						};
						if (!string.IsNullOrEmpty(Global.MT4LoginIdPath))
						{
							qc.LoginIdExPath = Global.MT4LoginIdPath;
						}
						PingEndpoint = qc.Host;
						qc.OnQuote += Qc_OnQuote;
						qc.OnDisconnect += Qc_OnDisconnect;
						connectionLost = false;
						Stopwatch stopwatch = Stopwatch.StartNew();
						qc.Connect();
						stopwatch.Stop();
						int value = (int)stopwatch.ElapsedMilliseconds;
						PingMs = $"{value}*";
						Leverage = qc.AccountLeverage;
						OnLogInfo(ViewId() + " Connected.", DateTime.UtcNow);
					}
					if (oc == null && qc != null && qc.Connected)
					{
						oc = new OrderClient(qc);
						Interlocked.Exchange(ref connectedState, 1);
						flag2 = true;
					}
					if (qc != null)
					{
						if (connectionLost)
						{
							flag = true;
						}
						else if (hiddenLogs && (DateTime.UtcNow - lastStatTimeOne).TotalHours >= 24.0 && SendStatistics())
						{
							lastStatTimeOne = DateTime.UtcNow;
						}
					}
				}
				if (flag)
				{
					lock (sync)
					{
						ClearClients();
					}
					int num = 0;
					while (!threadStop.WaitOne(250) && num < 10)
					{
						System.Threading.Thread.Sleep(250);
						num++;
					}
				}
				else if (flag2 && !connectionLost)
				{
					OnLoggedIn();
				}
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
				bool flag3 = Interlocked.Exchange(ref connectedState, 0) == 1;
				lock (sync)
				{
					ClearClients();
					OnLogWarning(ViewId() + " Disconnected.", DateTime.UtcNow);
				}
				if (flag3)
				{
					OnLoggedOut();
				}
				int num2 = 0;
				while (!threadStop.WaitOne(250) && num2 < 10)
				{
					System.Threading.Thread.Sleep(250);
					num2++;
				}
			}
		}
		bool flag4 = Interlocked.Exchange(ref connectedState, 0) == 1;
		lock (sync)
		{
			ClearClients();
		}
		if (flag4)
		{
			OnLogWarning(ViewId() + " Disconnected.", DateTime.UtcNow);
			OnLoggedOut();
		}
		threadStopped.Set();
	}

	private void ClearClients()
	{
		try
		{
			if (qc != null)
			{
				qc.OnDisconnect -= Qc_OnDisconnect;
				qc.Disconnect();
				qc.OnQuote -= Qc_OnQuote;
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
		connectionLost = false;
		Interlocked.Exchange(ref connectedState, 0);
		qc = null;
		oc = null;
		symbolToTick.Clear();
	}

	private bool SendStatistics()
	{
		try
		{
			if (qc.ServerTime.Year < 2000)
			{
				return false;
			}
			T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83 xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p = new T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83
			{
				G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x = new T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x
				{
					oqBBC9s4wwuJUnmt1MQoiNTOjlBNsdeB4s1n = T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.mLgZDqCJKRXd3GGzf8JhU4tLNkIdTXNeVypo.MT4,
					qCKYTIa4EhRV2qqjouNCiXX2YhKf9BbADPuS = qc.Account.company,
					e0OWwIKtEpGNY31FfgR42C0GETAeGNlQSwe4 = serverHost + ":" + serverPort,
					LUEzWSACMHR9BI7MvPLfNq79EiZhPvjcPqj5 = login,
					p8PpN2vM0Y3W3ks5TQmXW54J6Cqk2g9V5RQI = ((qc.AccountType == AccountType.Real) ? T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.AccountType.Live : T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.AccountType.Demo),
					vKXzanZRXk8TICrZAktSZnuMVm0sTnhvUy1h = qc.AccountBalance + qc.AccountCredit,
					y4qF9OGZzholZMejfffqeswj68LNp4ULhvWZ = qc.AccountEquity,
					dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje = qc.Account.currency,
					ptl68Iykv9rMnQZC2ZrIe6Ug0UlxWt1b4mK4 = qc.AccountLeverage
				},
				uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ = new List<T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG>()
			};
			try
			{
				double num = 0.0;
				double num2 = 0.0;
				double num3 = 0.0;
				DateTime dateTime = DateTime.UtcNow.Date.AddDays(-7.0);
				DateTime dateTime2 = DateTime.UtcNow.Date.AddMonths(-1);
				Order[] array = qc.DownloadOrderHistory(new DateTime(2000, 1, 1), qc.ServerTime);
				if (array != null)
				{
					Order[] array2 = array;
					foreach (Order order in array2)
					{
						xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ.Add(new T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG
						{
							jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM = order.ClosePrice,
							bhl9muRM65XaXw8UYU61EF9FRFLzSkGbLALh = order.CloseTime,
							rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6 = order.OpenPrice,
							v0woaPwrbW4lx0DrkrtBBMx2qSgj8u6GRG8b = order.OpenTime,
							x3PoKNGS4OLA7mFSUEJEQIYICoslhh5Ts3l9 = order.Profit + order.Commission + order.Swap,
							ERYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP = order.Symbol,
							dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje = order.Type.ToString(),
							ziOD9INiQZVjSPBuSmA3dhrgRNZin5aBGU8J = order.Lots
						});
						if (order.Type == Op.Buy || order.Type == Op.Sell)
						{
							num += order.Profit + order.Commission + order.Swap;
							if (order.CloseTime >= dateTime)
							{
								num2 += order.Profit + order.Commission + order.Swap;
							}
							if (order.CloseTime >= dateTime2)
							{
								num3 += order.Profit + order.Commission + order.Swap;
							}
						}
					}
				}
				try
				{
					string text = "";
					Order[] array2 = array;
					foreach (Order order2 in array2)
					{
						if (order2.Type == Op.Balance)
						{
							DateTime openTime = order2.OpenTime;
							string text2 = order2.Profit + "[" + order2.Comment + "]" + openTime.Day + ":" + openTime.Month + ",";
							text2 = text2.Replace("|", "");
							text += text2;
						}
					}
					xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p.QU49FGh2L2MRyq410D1NQX7BlUGC7hxOALUq = text;
				}
				catch
				{
				}
				xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.TYbVldBJhjQz0Xlnv53kTrxWnc1vGUXf0gV3 = num;
				xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.DTvr2Z7sgZ99ak1ZrYPJHM3pnL9KbaZMAh1S = num2;
				xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.NTC7b0v5xoSJFBn2qpeTdF4qT48PtutYshXd = num3;
			}
			catch
			{
			}
			HiddenLogs.PushAsync(xbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
				.GetResult();
			return true;
		}
		catch
		{
		}
		return false;
	}

	private void Qc_OnQuote(object sender, QuoteEventArgs args)
	{
		TickEventArgs e = null;
		lock (sync)
		{
			try
			{
				Balance = (decimal)qc.AccountBalance;
			}
			catch
			{
			}
			try
			{
				Equity = (decimal)qc.AccountEquity;
			}
			catch
			{
			}
			if (symbolToTick.TryGetValue(args.Symbol, out var value))
			{
				e = value;
			}
		}
		if (e != null)
		{
			e.Bid = (decimal)args.Bid;
			e.Ask = (decimal)args.Ask;
			currentTime = args.Time;
			OnTick(e);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (sync)
		{
			try
			{
				if (qc != null)
				{
					if (!symbolToTick.ContainsKey(symbol))
					{
						TickEventArgs value = new TickEventArgs
						{
							Symbol = symbol
						};
						symbolToTick[symbol] = value;
						qc.Subscribe(symbol);
					}
					else
					{
						qc.Subscribe(symbol);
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
		lock (sync)
		{
			try
			{
				if (qc != null && symbolToTick.Remove(symbol))
				{
					qc.Unsubscribe(symbol);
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
			Order[] openedOrders = qc.GetOpenedOrders();
			if (openedOrders != null)
			{
				for (int i = 0; i < openedOrders.Length; i++)
				{
					if ((openedOrders[i].Type == Op.Buy || openedOrders[i].Type == Op.Sell) && (string.IsNullOrEmpty(symbol) || !(openedOrders[i].Symbol != symbol)) && (magic <= 0 || openedOrders[i].MagicNumber == magic))
					{
						list.Add(new OrderInformation
						{
							Symbol = symbol,
							Side = ((openedOrders[i].Type != Op.Buy) ? OrderSide.Sell : OrderSide.Buy),
							Magic = openedOrders[i].MagicNumber,
							Id = openedOrders[i].Ticket.ToString(),
							OpenPrice = (decimal)openedOrders[i].OpenPrice,
							OpenTime = openedOrders[i].OpenTime,
							Volume = (decimal)openedOrders[i].Lots,
							PnL = (decimal)(openedOrders[i].Profit + openedOrders[i].Commission + openedOrders[i].Swap),
							StopLoss = (decimal)openedOrders[i].StopLoss,
							TakeProfit = (decimal)openedOrders[i].TakeProfit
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
		_ = request.Fill;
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
		PlacedType placedType = MapPlacedType(request.PlacedType);
		try
		{
			double num = 0.0;
			double num2 = 0.0;
			try
			{
				if (!string.IsNullOrEmpty(quoteId))
				{
					decimal num3 = 1m;
					for (int i = 0; i < digits; i++)
					{
						num3 /= 10m;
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
								num2 = (double)Math.Round(price + (decimal)((side == OrderSide.Buy) ? 1 : (-1)) * result * num3, digits);
							}
						}
						else if (text.StartsWith("TP_PRICE:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out var result2))
							{
								num2 = (double)Math.Round(result2, digits);
							}
						}
						else if (text.StartsWith("SL_PIPS:", StringComparison.OrdinalIgnoreCase))
						{
							if (decimal.TryParse(text.Substring(8), NumberStyles.Any, CultureInfo.InvariantCulture, out var result3))
							{
								num = (double)Math.Round(price + (decimal)((side != OrderSide.Buy) ? 1 : (-1)) * result3 * num3, digits);
							}
						}
						else if (text.StartsWith("SL_PRICE:", StringComparison.OrdinalIgnoreCase) && decimal.TryParse(text.Substring(9), NumberStyles.Any, CultureInfo.InvariantCulture, out result4))
						{
							num = (double)Math.Round(result4, digits);
						}
					}
				}
			}
			catch
			{
			}
			Op op = type switch
			{
				OrderType.Limit => (side == OrderSide.Buy) ? Op.BuyLimit : Op.SellLimit, 
				OrderType.Stop => (side == OrderSide.Buy) ? Op.BuyStop : Op.SellStop, 
				_ => (side != OrderSide.Buy) ? Op.Sell : Op.Buy, 
			};
			lock (tradeSync)
			{
				OrderClient orderClient = oc;
				double volume = (double)lot;
				double price2 = (double)price;
				double stoploss = num;
				double takeprofit = num2;
				PlacedType placedType2 = placedType;
				Order order = orderClient.OrderSend(symbol, op, volume, price2, slippage, stoploss, takeprofit, comment, magic, default, placedType2);
				TimeSpan executionTime = DateTime.UtcNow - utcNow;
				if (type == OrderType.Market)
				{
					openedTickets.Add(order.Ticket);
					return new OrderOpenResult
					{
						ExecutionTime = executionTime,
						PendingExecutionTime = TimeSpan.Zero,
						Id = order.Ticket.ToString(),
						OpenPrice = (decimal)order.OpenPrice
					};
				}
				int num4 = lifeTimeMs;
				int num5 = 50;
				while (num4 > 0)
				{
					Order order2 = CheckIsMarket(order.Ticket, qc);
					if (order2 != null)
					{
						openedTickets.Add(order2.Ticket);
						return new OrderOpenResult
						{
							ExecutionTime = executionTime,
							PendingExecutionTime = DateTime.UtcNow - utcNow,
							Id = order2.Ticket.ToString(),
							OpenPrice = (decimal)order2.OpenPrice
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
					System.Threading.Thread.Sleep(num5);
					num4 -= num5;
				}
				while (true)
				{
					try
					{
						if (CheckIsPending(order.Ticket, qc) != null)
						{
							oc.OrderDelete(order.Ticket, op, symbol, (double)lot, (double)price);
						}
					}
					catch
					{
					}
					try
					{
						Order order3 = CheckIsHistory(order.Ticket, qc);
						if (order3 != null)
						{
							if (order3.Type == Op.Buy || order3.Type == Op.Sell)
							{
								openedTickets.Add(order3.Ticket);
								return new OrderOpenResult
								{
									ExecutionTime = executionTime,
									PendingExecutionTime = DateTime.UtcNow - utcNow,
									Id = order3.Ticket.ToString(),
									OpenPrice = (decimal)order3.OpenPrice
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
						Order order4 = CheckIsMarket(order.Ticket, qc);
						if (order4 != null)
						{
							openedTickets.Add(order4.Ticket);
							return new OrderOpenResult
							{
								ExecutionTime = executionTime,
								PendingExecutionTime = DateTime.UtcNow - utcNow,
								Id = order4.Ticket.ToString(),
								OpenPrice = (decimal)order4.OpenPrice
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
					System.Threading.Thread.Sleep(num5);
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
			SynchronizeOrders(symbol, cancelToken);
			return new OrderOpenResult
			{
				Error = ex.Message + " " + ex.ToString(),
				ExecutionTime = executionTime2
			};
		}
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		_ = request.Fill;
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
					Op type2 = ((side != OrderSide.Buy) ? Op.Sell : Op.Buy);
					double takeprofit = ((type == OrderType.TakeProfit) ? ((double)price) : 0.0);
					double stoploss = ((type == OrderType.StopLoss) ? ((double)price) : 0.0);
					oc.OrderModify(num, symbol, type2, 0.0, 0.0, stoploss, takeprofit, DateTime.MaxValue);
					TimeSpan executionTime = DateTime.UtcNow - utcNow;
					int num2 = lifetimeMs;
					int num3 = 50;
					while (num2 > 0)
					{
						Order order = CheckIsHistory(num, qc);
						if (order != null)
						{
							openedTickets.Remove(num);
							return new OrderCloseResult
							{
								ClosePrice = (decimal)order.ClosePrice,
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
						System.Threading.Thread.Sleep(num3);
						num2 -= num3;
					}
					while (true)
					{
						try
						{
							if (CheckIsMarket(num, qc) != null)
							{
								oc.OrderModify(num, symbol, type2, 0.0, 0.0, 0.0, 0.0, DateTime.MaxValue);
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
							Order order2 = CheckIsHistory(num, qc);
							if (order2 != null)
							{
								openedTickets.Remove(num);
								return new OrderCloseResult
								{
									ClosePrice = (decimal)order2.ClosePrice,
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
						System.Threading.Thread.Sleep(num3);
					}
					return new OrderCloseResult
					{
						Error = "Connection lost; order state is unconfirmed.",
						ExecutionTime = executionTime
					};
				}
				Order order3 = oc.OrderClose(symbol, num, (double)volume, (double)price, slippage);
				TimeSpan executionTime2 = DateTime.UtcNow - utcNow;
				openedTickets.Remove(num);
				return new OrderCloseResult
				{
					ClosePrice = (decimal)order3.ClosePrice,
					ExecutionTime = executionTime2,
					PendingExecutionTime = TimeSpan.Zero
				};
			}
		}
		catch (Exception ex)
		{
			TimeSpan executionTime3 = DateTime.UtcNow - utcNow;
			SynchronizeOrders(symbol, cancelToken);
			return new OrderCloseResult
			{
				Error = ex.Message + " " + ex.ToString(),
				ExecutionTime = executionTime3
			};
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string symbol = request.Symbol;
		string orderId = request.OrderId;
		OrderSide side = request.Side;
		decimal slPrice = request.SlPrice;
		decimal tpPrice = request.TpPrice;
		try
		{
			lock (tradeSync)
			{
				oc.OrderModify(int.Parse(orderId), symbol, (side != OrderSide.Buy) ? Op.Sell : Op.Buy, 0.0, 0.0, (double)slPrice, (double)tpPrice, DateTime.UtcNow);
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
		string symbol = request.Symbol;
		OrderType type = request.Type;
		OrderSide side = request.Side;
		decimal lot = request.Lot;
		decimal price = request.Price;
		try
		{
			int ticket = int.Parse(id);
			Op type2 = ((side == OrderSide.Buy) ? Op.BuyLimit : Op.SellLimit);
			if (type == OrderType.Stop)
			{
				type2 = ((side == OrderSide.Buy) ? Op.BuyStop : Op.SellStop);
			}
			lock (tradeSync)
			{
				oc.OrderDelete(ticket, type2, symbol, (double)lot, (double)price);
			}
			return true;
		}
		catch
		{
		}
		return false;
	}

	private static Order CheckIsMarket(int ticket, QuoteClient api)
	{
		Order openedOrder = api.GetOpenedOrder(ticket);
		if (openedOrder != null && (openedOrder.Type == Op.Buy || openedOrder.Type == Op.Sell))
		{
			return openedOrder;
		}
		return null;
	}

	private static Order CheckIsPending(int ticket, QuoteClient api)
	{
		Order openedOrder = api.GetOpenedOrder(ticket);
		if (openedOrder != null && openedOrder.Type != Op.Buy && openedOrder.Type != Op.Sell)
		{
			return openedOrder;
		}
		return null;
	}

	private static Order CheckIsHistory(int ticket, QuoteClient api)
	{
		return api.DownloadOrderHistory(DateTime.Now.AddDays(-1.0), DateTime.Now.AddDays(1.0)).FirstOrDefault((Order o) => o.Ticket == ticket);
	}
}
