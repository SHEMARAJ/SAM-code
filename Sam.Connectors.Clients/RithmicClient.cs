using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Westernpips.Private7;
using Sam.Connectors.Details.Rithmic;
using Sam.Connectors.Models;
using com.omnesys.rapi;

namespace Sam.Connectors.Clients;

public class RithmicClient(RithmicConnectionModel model, bool tradeSession, bool useLogging) : ConnectorBase
{
	private class Locker<T> where T : class
	{
		private readonly object locker = new object();

		private T value;

		public T Value
		{
			get
			{
				lock (locker)
				{
					return value;
				}
			}
			set
			{
				lock (locker)
				{
					this.value = value;
				}
			}
		}
	}

	private sealed class CustomAdmCallbacks : AdmCallbacks
	{
		public override void Alert(AlertInfo oInfo)
		{
		}
	}

	private sealed class CustomRCallbacks(RithmicClient parent) : RCallbacks
	{
		private void Tick(double? bid, double? ask, string symbol, string exchange)
		{
			string key = symbol + "@@" + exchange;
			lock (parent.idToTick)
			{
				if (parent.idToTick.TryGetValue(key, out var value))
				{
					if (bid.HasValue)
					{
						value.Bid = (decimal)bid.Value;
					}
					if (ask.HasValue)
					{
						value.Ask = (decimal)ask.Value;
					}
					if (value.Bid > 0m && value.Ask > 0m)
					{
						parent.OnTick(value);
					}
				}
			}
		}

		public override void AccountList(AccountListInfo oInfo)
		{
			if (oInfo.Accounts.Count > 0)
			{
				parent.accountInfo.Value = oInfo.Accounts[0];
				parent.engine.subscribeOrder(oInfo.Accounts[0]);
				parent.engine.listTradeRoutes(null);
			}
		}

		public override void TradeRouteList(TradeRouteListInfo oInfo)
		{
			AccountInfo value = parent.accountInfo.Value;
			if (value == null)
			{
				return;
			}
			Dictionary<string, string> dictionary = parent.tradeRoutefromExchange.Value;
			if (dictionary == null)
			{
				dictionary = new Dictionary<string, string>();
			}
			foreach (TradeRouteInfo tradeRoute in oInfo.TradeRoutes)
			{
				if (tradeRoute.FcmId == value.FcmId && tradeRoute.IbId == value.IbId && tradeRoute.Status == Constants.TRADE_ROUTE_STATUS_UP)
				{
					dictionary[tradeRoute.Exchange] = tradeRoute.TradeRoute;
				}
			}
			parent.tradeRoutefromExchange.Value = dictionary;
		}

		public override void LineUpdate(LineInfo oInfo)
		{
			bool flag = oInfo.Status == Constants.LINE_STATUS_COMPLETE && oInfo.CompletionReason == Constants.COMPLETION_REASON_FILL;
			bool flag2 = false;
			bool flag3 = false;
			if (!flag)
			{
				flag2 = oInfo.CompletionReason == Constants.COMPLETION_REASON_CANCEL;
				flag3 = oInfo.CompletionReason == Constants.COMPLETION_REASON_FAILURE || oInfo.CompletionReason == Constants.COMPLETION_REASON_REJECT || oInfo.CompletionReason == Constants.COMPLETION_REASON_UNKNOWN;
			}
			string pid = oInfo.Symbol + "@@" + oInfo.Exchange;
			OrderSide orderSide = ((!(oInfo.BuySellType == Constants.BUY_SELL_TYPE_BUY)) ? OrderSide.Sell : OrderSide.Buy);
			lock (parent.idToTick)
			{
				bool flag4 = false;
				if (flag | flag2)
				{
					decimal num = oInfo.Filled;
					if (num > 0m)
					{
						OrderInformation orderInformation = parent.Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
						if (orderInformation == null)
						{
							orderInformation = new OrderInformation
							{
								Id = pid,
								Symbol = pid,
								Side = orderSide,
								OpenTime = DateTime.UtcNow
							};
							parent.Positions.Add(orderInformation);
						}
						if (orderInformation != null)
						{
							orderInformation.OpenPrice = (decimal)oInfo.AvgFillPrice;
							if (orderInformation.Side != orderSide)
							{
								orderInformation.Volume -= num;
								if (orderInformation.Volume <= 0m)
								{
									parent.Positions.Remove(orderInformation);
								}
							}
							else
							{
								orderInformation.Volume = num;
							}
							flag4 = true;
							parent.tradeResult = orderInformation;
							parent.tradeResultReceived.Set();
						}
					}
				}
				if ((flag2 | flag3) && !flag4)
				{
					parent.tradeResult = null;
					parent.tradeResultReceived.Set();
				}
			}
		}

		public override void BestBidQuote(BidInfo oInfo)
		{
			Tick(oInfo.Price, null, oInfo.Symbol, oInfo.Exchange);
		}

		public override void BestBidAskQuote(BidInfo oBid, AskInfo oAsk)
		{
			Tick(oBid.Price, oAsk.Price, oBid.Symbol, oBid.Exchange);
		}

		public override void BestAskQuote(AskInfo oInfo)
		{
			Tick(null, oInfo.Price, oInfo.Symbol, oInfo.Exchange);
		}

		public override void AskQuote(AskInfo oInfo)
		{
		}

		public override void BidQuote(BidInfo oInfo)
		{
		}

		public override void Alert(AlertInfo oInfo)
		{
			switch (oInfo.AlertType)
			{
			case AlertType.LoginComplete:
				if (!parent.loggedIn.WaitOne(0))
				{
					parent.OnLogInfo(parent.ViewId() + " connected");
					parent.loggedIn.Set();
					parent.OnLoggedIn();
				}
				break;
			case AlertType.ConnectionBroken:
			case AlertType.LoginFailed:
				parent.OnLogError(parent.ViewId() + " Connection failed: " + oInfo.Message);
				parent.loggedIn.Reset();
				parent.OnLoggedOut();
				break;
			}
		}
	}

	private readonly string login = model.Login;

	private readonly string password = model.Password;

	private readonly RithmicSystem system = model.System;

	private readonly RithmicGateway gateway = model.GateWay;

	private readonly ManualResetEvent loggedIn = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: true);

	private readonly Dictionary<string, TickEventArgs> idToTick = new Dictionary<string, TickEventArgs>();

	private REngine engine;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private readonly Locker<AccountInfo> accountInfo = new Locker<AccountInfo>();

	private readonly Locker<Dictionary<string, string>> tradeRoutefromExchange = new Locker<Dictionary<string, string>>();

	public override string ViewId()
	{
		return "RITHMIC " + login;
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
		loggedIn.Reset();
		new Thread(BackgroundThread).Start();
	}

	private void BackgroundThread()
	{
		try
		{
			RithmicConnectionRoute rithmicConnectionRoute = RithmicConnectionFactory.GenerateConnectionData(system, gateway);
			CustomRCallbacks oCallbacks = new CustomRCallbacks(this);
			string path = Path.Combine(AppContext.BaseDirectory, ".tmp");
			REngineParams rEngineParams = new REngineParams
			{
				AdmCallbacks = new CustomAdmCallbacks(),
				AppName = "Western",
				AppVersion = "1.0",
				AdmCnnctPt = rithmicConnectionRoute.AdminDomain,
				DmnSrvrAddr = rithmicConnectionRoute.DomainServerAddress,
				DomainName = rithmicConnectionRoute.Domain,
				LicSrvrAddr = rithmicConnectionRoute.LicenseServerAddress,
				LocBrokAddr = rithmicConnectionRoute.LocationBrokerAddress,
				LoggerAddr = rithmicConnectionRoute.LoggerAddress
			};
			if (useLogging)
			{
				rEngineParams.LogFilePath = Path.Combine(path, "rithmic.log");
			}
			string text = (tradeSession ? rithmicConnectionRoute.PnLConnectionPoint : string.Empty);
			string text2 = (tradeSession ? rithmicConnectionRoute.OrdersConnectionPoint : string.Empty);
			string text3 = (tradeSession ? rithmicConnectionRoute.HistoryConnectionPoint : string.Empty);
			OnLogInfo(ViewId() + " connecting..");
			engine = new REngine(rEngineParams);
			REngine rEngine = engine;
			string marketConnectionPoint = rithmicConnectionRoute.MarketConnectionPoint;
			string sMdUser = login;
			string sMdPassword = password;
			string sPnlCnnctPt = text;
			string sTsCnnctPt = text2;
			string sUser = login;
			string sPassword = password;
			string sIhCnnctPt = text3;
			rEngine.login(oCallbacks, sMdUser, sMdPassword, marketConnectionPoint, sUser, sPassword, sTsCnnctPt, sPnlCnnctPt, login, password, sIhCnnctPt);
			while (!threadStop.WaitOne(100))
			{
			}
		}
		catch (Exception ex)
		{
			loggedIn.Reset();
			OnLoggedOut();
			OnLogError(ViewId() + " " + ex.Message);
		}
		finally
		{
			try
			{
				engine?.logout();
			}
			catch
			{
			}
			try
			{
				engine?.shutdown();
			}
			catch
			{
			}
			threadStopped.Set();
		}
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
		return loggedIn.WaitOne(0);
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (idToTick)
		{
			string sExchange = symbol;
			string[] array = symbol.Split("@@");
			if (array.Length > 1)
			{
				symbol = array[0];
				sExchange = array[1];
			}
			if (!idToTick.ContainsKey(id))
			{
				TickEventArgs value = new TickEventArgs
				{
					Symbol = id,
					SymbolId = id
				};
				idToTick[id] = value;
				SubscriptionFlags eFlags = SubscriptionFlags.Prints | SubscriptionFlags.Best | SubscriptionFlags.MarketMode;
				engine.subscribe(sExchange, symbol, eFlags, null);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (idToTick)
		{
			string sExchange = symbol;
			string[] array = symbol.Split("@@");
			if (array.Length > 1)
			{
				symbol = array[0];
				sExchange = array[1];
			}
			if (idToTick.ContainsKey(id))
			{
				engine.unsubscribe(sExchange, symbol);
				idToTick.Remove(symbol);
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (idToTick)
		{
			if (string.IsNullOrEmpty(symbol))
			{
				return Positions.ToList();
			}
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			try
			{
				AccountInfo value = accountInfo.Value;
				Dictionary<string, string> value2 = tradeRoutefromExchange.Value;
				if (value != null && value2 != null)
				{
					string text = request.Symbol;
					string[] array = request.Symbol.Split("@@");
					if (array.Length > 1)
					{
						request.Symbol = array[0];
						text = array[1];
					}
					if (value2.TryGetValue(text, out var value3))
					{
						if (request.Type == OrderType.Market)
						{
							MarketOrderParams oParamsIn = new MarketOrderParams
							{
								Account = value,
								BuySellType = ((request.Side == OrderSide.Buy) ? "B" : "S"),
								Duration = Constants.ORDER_DURATION_FOK,
								EntryType = Constants.ORDER_ENTRY_TYPE_AUTO,
								Exchange = text,
								Qty = (int)request.Lot,
								Symbol = request.Symbol,
								TradeRoute = value3
							};
							tradeResult = null;
							tradeResultReceived.Reset();
							engine.sendOrder(oParamsIn);
						}
						else
						{
							LimitOrderParams oParamsIn2 = new LimitOrderParams
							{
								Account = value,
								BuySellType = ((request.Side == OrderSide.Buy) ? "B" : "S"),
								Duration = Constants.ORDER_DURATION_FOK,
								EntryType = Constants.ORDER_ENTRY_TYPE_AUTO,
								Exchange = text,
								Qty = (int)request.Lot,
								Symbol = request.Symbol,
								TradeRoute = value3,
								Price = (double)request.Price
							};
							tradeResult = null;
							tradeResultReceived.Reset();
							engine.sendOrder(oParamsIn2);
						}
						int num = 0;
						while (!tradeResultReceived.WaitOne(250) && IsLoggedIn())
						{
							try
							{
								if (request.CancelToken.WaitOne(0))
								{
									break;
								}
							}
							catch
							{
							}
							num += 250;
							if (num >= 15000)
							{
								break;
							}
						}
						if (tradeResultReceived.WaitOne(0) && tradeResult != null)
						{
							return new OrderOpenResult
							{
								Id = tradeResult.Id,
								ExecutionTime = DateTime.UtcNow - utcNow,
								OpenPrice = tradeResult.OpenPrice
							};
						}
					}
				}
			}
			catch (Exception ex)
			{
				return new OrderOpenResult
				{
					Error = ex.Message
				};
			}
		}
		return new OrderOpenResult
		{
			Error = "Timeout error."
		};
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Error."
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			try
			{
				AccountInfo value = accountInfo.Value;
				Dictionary<string, string> value2 = tradeRoutefromExchange.Value;
				OrderInformation orderInformation = null;
				lock (idToTick)
				{
					orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
				}
				if (value != null && value2 != null && orderInformation != null)
				{
					string text = request.Symbol;
					string[] array = request.Symbol.Split("@@");
					if (array.Length > 1)
					{
						request.Symbol = array[0];
						text = array[1];
					}
					if (value2.TryGetValue(text, out var value3))
					{
						if (request.Type == OrderType.Market)
						{
							MarketOrderParams oParamsIn = new MarketOrderParams
							{
								Account = value,
								BuySellType = ((request.Side == OrderSide.Buy) ? "S" : "B"),
								Duration = Constants.ORDER_DURATION_FOK,
								EntryType = Constants.ORDER_ENTRY_TYPE_AUTO,
								Exchange = text,
								Qty = (int)request.Volume,
								Symbol = request.Symbol,
								TradeRoute = value3
							};
							tradeResult = null;
							tradeResultReceived.Reset();
							engine.sendOrder(oParamsIn);
						}
						else
						{
							LimitOrderParams oParamsIn2 = new LimitOrderParams
							{
								Account = value,
								BuySellType = ((request.Side == OrderSide.Buy) ? "S" : "B"),
								Duration = Constants.ORDER_DURATION_FOK,
								EntryType = Constants.ORDER_ENTRY_TYPE_AUTO,
								Exchange = text,
								Qty = (int)request.Volume,
								Symbol = request.Symbol,
								TradeRoute = value3,
								Price = (double)request.Price
							};
							tradeResult = null;
							tradeResultReceived.Reset();
							engine.sendOrder(oParamsIn2);
						}
						int num = 0;
						while (!tradeResultReceived.WaitOne(250) && IsLoggedIn())
						{
							try
							{
								if (request.CancelToken.WaitOne(0))
								{
									break;
								}
							}
							catch
							{
							}
							num += 250;
							if (num >= 15000)
							{
								break;
							}
						}
						if (tradeResultReceived.WaitOne(0) && tradeResult != null)
						{
							return new OrderCloseResult
							{
								ExecutionTime = DateTime.UtcNow - utcNow,
								ClosePrice = tradeResult.OpenPrice
							};
						}
					}
				}
			}
			catch (Exception ex)
			{
				return new OrderCloseResult
				{
					Error = ex.Message
				};
			}
		}
		return new OrderCloseResult
		{
			Error = "Timeout error."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
