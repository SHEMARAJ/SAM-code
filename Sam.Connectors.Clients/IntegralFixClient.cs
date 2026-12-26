using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using QuickFix;
using QuickFix.FIX44;
using QuickFix.Fields;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class IntegralFixClient(string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	private readonly string login = login;

	private readonly string password = password;

	private readonly string config = config;

	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int uniqueOrderCounter;

	private readonly List<string> tradeCaptureClientOrderIds = new List<string>();

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public override string ViewId()
	{
		return "INTEGRAL FIX" + login;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void Start()
	{
		if (initiator != null)
		{
			return;
		}
		try
		{
			SessionSettings settings = new SessionSettings(config);
			IMessageStoreFactory storeFactory = new FileStoreFactory(settings);
			if (useLogging)
			{
				ILogFactory logFactoryNullable = new FileLogFactory(settings);
				initiator = new SocketInitiator(this, storeFactory, settings, logFactoryNullable);
			}
			else
			{
				initiator = new SocketInitiator(this, storeFactory, settings);
			}
			initiator.Start();
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public override bool IsLoggedIn()
	{
		lock (smbToQuote)
		{
			return lastLoggedSessionIdMD != null && (!tradeSession || lastLoggedSessionIdTR != null);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD != null && !smbToQuote.ContainsKey(symbol))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId()
				};
				smbToQuote[symbol] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
				marketDataRequest.SetField(new DeliverToCompID("ALL"));
				marketDataRequest.SetField(new MDUpdateType(0));
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				noRelatedSymGroup.Set(new Product(4));
				noRelatedSymGroup.Set(new SecurityType("FOR"));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD != null && smbToQuote.TryGetValue(symbol, out var value))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
				marketDataRequest.SetField(new DeliverToCompID("ALL"));
				marketDataRequest.SetField(new MDUpdateType(0));
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				noRelatedSymGroup.Set(new Product(4));
				noRelatedSymGroup.Set(new SecurityType("FOR"));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
			}
		}
	}

	public override void Stop(bool wait)
	{
		if (initiator != null)
		{
			try
			{
				initiator.Stop(!wait);
				initiator.Dispose();
				initiator = null;
				lastLoggedSessionIdMD = null;
				lastLoggedSessionIdTR = null;
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
			}
		}
	}

	private string GenerateClOrdId()
	{
		string result = DateTime.UtcNow.ToString("yyyyMMddHHmmss" + uniqueOrderCounter.ToString("00"));
		uniqueOrderCounter++;
		if (uniqueOrderCounter >= 100)
		{
			uniqueOrderCounter = 0;
		}
		return result;
	}

	public void OnCreate(SessionID sessionID)
	{
	}

	public void OnLogon(SessionID sessionID)
	{
		bool flag = false;
		lock (smbToQuote)
		{
			if (sessionID.SessionQualifier == "QUOTES")
			{
				lastLoggedSessionIdMD = sessionID;
			}
			else
			{
				lastLoggedSessionIdTR = sessionID;
			}
			flag = lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
		if (flag)
		{
			OnLoggedIn();
		}
	}

	public void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.SessionQualifier == "QUOTES")
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
			smbToQuote.Clear();
			Positions.Clear();
		}
		OnLoggedOut();
	}

	public void FromAdmin(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public void ToAdmin(QuickFix.Message message, SessionID sessionID)
	{
		if (message.Header.GetString(35) == "A")
		{
			message.SetField(new ResetSeqNumFlag(val: true));
			message.SetField(new Username(login));
			message.SetField(new Password(password));
		}
	}

	public void FromApp(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public void ToApp(QuickFix.Message message, SessionID sessionID)
	{
	}

	private void Crack(QuickFix.Message message, SessionID _)
	{
		if (message is MarketDataSnapshotFullRefresh)
		{
			OnQuoteReceive(message as MarketDataSnapshotFullRefresh);
		}
		else if (message is ExecutionReport)
		{
			OnExecutionReport(message as ExecutionReport);
		}
		else if (message is TradeCaptureReport)
		{
			OnTradeCaptureReport(message as TradeCaptureReport);
		}
	}

	public List<string> GetTradeCaptureOrdersIds()
	{
		return tradeCaptureClientOrderIds.ToList();
	}

	private void OnTradeCaptureReport(TradeCaptureReport message)
	{
		string item = message.GetString(11);
		if (!tradeCaptureClientOrderIds.Contains(item))
		{
			tradeCaptureClientOrderIds.Add(item);
		}
	}

	private void OnQuoteReceive(MarketDataSnapshotFullRefresh message)
	{
		string key = message.GetString(55);
		TickEventArgs e = null;
		lock (smbToQuote)
		{
			if (smbToQuote.TryGetValue(key, out var value))
			{
				e = value;
			}
		}
		if (e == null)
		{
			return;
		}
		int num = message.GetInt(268);
		for (int i = 1; i <= num; i++)
		{
			message.GetGroup(i, quotesGroup);
			char c = quotesGroup.GetChar(269);
			decimal num2 = quotesGroup.GetDecimal(270);
			switch (c)
			{
			case '0':
				e.Bid = num2;
				break;
			case '1':
				e.Ask = num2;
				break;
			}
		}
		OnTick(e);
	}

	private void OnExecutionReport(ExecutionReport ex)
	{
		try
		{
			char c = ex.GetChar(39);
			ex.GetString(37);
			ex.GetString(11);
			string pid = ex.Symbol.Value;
			OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
			lock (smbToQuote)
			{
				if (c == '2')
				{
					decimal value = ex.CumQty.Value;
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation == null)
					{
						orderInformation = new OrderInformation
						{
							Id = pid,
							Symbol = ex.Symbol.Value,
							Side = orderSide,
							OpenTime = DateTime.UtcNow
						};
						Positions.Add(orderInformation);
					}
					if (orderInformation.Side != orderSide)
					{
						orderInformation.Volume -= value;
						if (orderInformation.Volume == 0m)
						{
							Positions.Remove(orderInformation);
						}
						else if (orderInformation.Volume < 0m)
						{
							orderInformation.Volume = -orderInformation.Volume;
							orderInformation.Side = ((orderInformation.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy);
						}
					}
					else
					{
						orderInformation.Volume += value;
					}
					orderInformation.OpenPrice = ex.GetDecimal(6);
					tradeResult = orderInformation;
					tradeResultReceived.Set();
				}
				if (c == '4' || c == '8')
				{
					OrderInformation orderInformation2 = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation2 != null)
					{
						Positions.Remove(orderInformation2);
						tradeResult = null;
						tradeResultReceived.Set();
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine(ex2.ToString());
		}
	}

	public void ClearOrders()
	{
		lock (smbToQuote)
		{
			Positions.Clear();
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (smbToQuote)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		lock (tradeLock)
		{
			DateTime utcNow = DateTime.UtcNow;
			string val = GenerateClOrdId();
			char c = '1';
			if (request.Type == OrderType.Limit)
			{
				c = '2';
			}
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			newOrderSingle.SetField(new HandlInst('1'));
			newOrderSingle.SetField(new Currency(request.Symbol.Substring(0, 3)));
			newOrderSingle.SetField(new Product(4));
			newOrderSingle.SetField(new ExecInst("B"));
			if (request.Fill == FillPolicy.IOC)
			{
				newOrderSingle.SetField(new TimeInForce('3'));
			}
			else if (request.Fill == FillPolicy.FOK)
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(request.Price));
				newOrderSingle.SetField(new TimeInForce('6'));
				newOrderSingle.SetField(new ExpireTime(DateTime.UtcNow.Date.AddMilliseconds(request.LifeTimeMs)));
			}
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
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
			catch (Exception ex)
			{
				return new OrderOpenResult
				{
					Error = ex.Message
				};
			}
			return new OrderOpenResult
			{
				Error = "Timeout error."
			};
		}
	}

	public void StatusRequest(string clid)
	{
		lock (tradeLock)
		{
			GenerateClOrdId();
			OrderStatusRequest orderStatusRequest = new OrderStatusRequest();
			orderStatusRequest.SetField(new ClOrdID(clid));
			tradeResult = null;
			tradeResultReceived.Reset();
			Session.SendToTarget(orderStatusRequest, lastLoggedSessionIdTR);
		}
	}

	public void TradeCaptureOrdersClear()
	{
		tradeCaptureClientOrderIds.Clear();
	}

	public void TradeCaptureReportRequest(int days_ago)
	{
		lock (tradeLock)
		{
			string val = GenerateClOrdId();
			TradeCaptureReportRequest tradeCaptureReportRequest = new TradeCaptureReportRequest();
			tradeCaptureReportRequest.SetField(new TradeRequestID(val));
			tradeCaptureReportRequest.SetField(new TradeRequestType(0));
			tradeCaptureReportRequest.SetField(new SubscriptionRequestType('0'));
			tradeCaptureReportRequest.SetField(new NoDates(2));
			TradeCaptureReportRequest.NoDatesGroup noDatesGroup = new TradeCaptureReportRequest.NoDatesGroup();
			noDatesGroup.SetField(new TradeDate(DateTime.UtcNow.AddDays(-days_ago).ToString("yyyyMMdd")));
			tradeCaptureReportRequest.AddGroup(noDatesGroup);
			noDatesGroup.SetField(new TradeDate(DateTime.UtcNow.AddDays(-days_ago).ToString("yyyyMMdd")));
			tradeCaptureReportRequest.AddGroup(noDatesGroup);
			tradeResult = null;
			tradeResultReceived.Reset();
			Session.SendToTarget(tradeCaptureReportRequest, lastLoggedSessionIdTR);
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			OrderInformation orderInformation = null;
			lock (smbToQuote)
			{
				orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
			}
			if (orderInformation != null)
			{
				string val = GenerateClOrdId();
				char c = '1';
				if (request.Type == OrderType.Limit)
				{
					c = '2';
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				newOrderSingle.SetField(new HandlInst('1'));
				newOrderSingle.SetField(new Currency(request.Symbol.Substring(0, 3)));
				newOrderSingle.SetField(new Product(4));
				newOrderSingle.SetField(new ExecInst("B"));
				if (request.Fill == FillPolicy.IOC)
				{
					newOrderSingle.SetField(new TimeInForce('3'));
				}
				else if (request.Fill == FillPolicy.FOK)
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
					newOrderSingle.SetField(new TimeInForce('6'));
					newOrderSingle.SetField(new ExpireTime(DateTime.UtcNow.Date.AddMilliseconds(request.LifetimeMs)));
				}
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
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
					}
					if (tradeResultReceived.WaitOne(0) && tradeResult != null)
					{
						return new OrderCloseResult
						{
							ClosePrice = tradeResult.OpenPrice,
							ExecutionTime = DateTime.UtcNow - utcNow
						};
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
		}
		return new OrderCloseResult
		{
			Error = "Timeout error."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		lock (tradeLock)
		{
			string val = GenerateClOrdId();
			OrderCancelRequest orderCancelRequest = new OrderCancelRequest();
			orderCancelRequest.SetField(new OrigClOrdID(request.Id));
			orderCancelRequest.SetField(new ClOrdID(val));
			orderCancelRequest.SetField(new TransactTime(DateTime.UtcNow, showMilliseconds: true));
			orderCancelRequest.SetField(new Product(4));
			orderCancelRequest.SetField(new Side((request.Side == OrderSide.Buy) ? '1' : '2'));
			orderCancelRequest.SetField(new Symbol(request.Symbol));
			tradeResult = null;
			tradeResultReceived.Reset();
			Session.SendToTarget(orderCancelRequest, lastLoggedSessionIdTR);
		}
		return true;
	}
}
