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

internal class MaxxTraderFixClient(string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int uniqueOrderCounter;

	private readonly MarketDataIncrementalRefresh.NoMDEntriesGroup quotesGroup = new MarketDataIncrementalRefresh.NoMDEntriesGroup();

	private readonly Dictionary<string, TickEventArgs> receivedQuotes = new Dictionary<string, TickEventArgs>();

	public override string ViewId()
	{
		return "MAXX TRADER FIX";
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
					SubscriptionId = GenerateClOrdId("S")
				};
				smbToQuote[symbol] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest();
				marketDataRequest.SetField(new MDReqID(e.SubscriptionId));
				marketDataRequest.SetField(new SubscriptionRequestType('1'));
				marketDataRequest.SetField(new MarketDepth(0));
				marketDataRequest.SetField(new MDUpdateType(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				noRelatedSymGroup.Set(new SecurityType("FXSPOT"));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				try
				{
					Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
					return;
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
					return;
				}
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD != null && smbToQuote.TryGetValue(symbol, out var value) && !string.IsNullOrEmpty(value.SubscriptionId))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest();
				marketDataRequest.SetField(new MDReqID(value.SubscriptionId));
				marketDataRequest.SetField(new SubscriptionRequestType('2'));
				marketDataRequest.SetField(new MarketDepth(0));
				marketDataRequest.SetField(new MDUpdateType(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				noRelatedSymGroup.Set(new SecurityType("FXSPOT"));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				try
				{
					Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
					return;
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
					return;
				}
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

	private string GenerateClOrdId(string side)
	{
		string result = side + DateTime.UtcNow.ToString("yyyyMMddHHmmss" + uniqueOrderCounter.ToString("00"));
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
			if (sessionID.SessionQualifier.StartsWith('Q'))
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
			if (sessionID.SessionQualifier.StartsWith('Q'))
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
		}
	}

	public void FromApp(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public void ToApp(QuickFix.Message message, SessionID sessionID)
	{
	}

	private void Crack(QuickFix.Message message, SessionID sessionID)
	{
		if (message is MarketDataIncrementalRefresh message2)
		{
			OnQuoteReceive(message2, sessionID);
		}
		else if (message is ExecutionReport ex)
		{
			OnExecutionReport(ex, sessionID);
		}
	}

	private void OnQuoteReceive(MarketDataIncrementalRefresh message, SessionID _)
	{
		try
		{
			receivedQuotes.Clear();
			int num = message.GetInt(268);
			for (int i = 1; i <= num; i++)
			{
				message.GetGroup(i, quotesGroup);
				string key = quotesGroup.GetString(55);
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
					continue;
				}
				int num2 = quotesGroup.GetInt(279);
				if (num2 >= 0 && num2 <= 1)
				{
					int num3 = quotesGroup.GetInt(269);
					decimal num4 = quotesGroup.GetDecimal(270);
					switch (num3)
					{
					case 0:
						e.Bid = num4;
						e.QuoteId = quotesGroup.GetString(299);
						break;
					case 1:
						e.Ask = num4;
						e.QuoteId = quotesGroup.GetString(299);
						break;
					}
					if (e.Bid > 0m && e.Ask > 0m)
					{
						receivedQuotes[key] = e;
					}
				}
			}
			foreach (KeyValuePair<string, TickEventArgs> receivedQuote in receivedQuotes)
			{
				OnTick(receivedQuote.Value);
			}
		}
		catch (Exception ex)
		{
			OnLogError(ex.ToString());
		}
	}

	private void OnExecutionReport(ExecutionReport ex, SessionID _)
	{
		char c = ex.GetChar(39);
		string pid = ex.Symbol.Value;
		bool flag = ex.GetString(11)[0] == 'C';
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (smbToQuote)
		{
			bool flag2 = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value = ex.CumQty.Value;
				if (value > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation == null && !flag)
					{
						orderInformation = new OrderInformation
						{
							Id = pid,
							Symbol = pid,
							Side = orderSide,
							OpenTime = DateTime.UtcNow
						};
						Positions.Add(orderInformation);
					}
					if (orderInformation != null)
					{
						orderInformation.OpenPrice = ex.GetDecimal(6);
						if (orderInformation.Side != orderSide)
						{
							orderInformation.Volume -= value;
							if (orderInformation.Volume <= 0m)
							{
								Positions.Remove(orderInformation);
							}
						}
						else
						{
							orderInformation.Volume = value;
						}
						flag2 = true;
						tradeResult = orderInformation;
						tradeResultReceived.Set();
					}
				}
			}
			if ((c == '4' || c == '8') && !flag2)
			{
				tradeResult = null;
				tradeResultReceived.Set();
			}
			if (c == 'C' && !flag2)
			{
				tradeResult = null;
				tradeResultReceived.Set();
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (smbToQuote)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public string Pending(FillPolicy fill, string symbol, decimal price, decimal lot, OrderSide side, OrderType type)
	{
		lock (tradeLock)
		{
			string text = GenerateClOrdId("O");
			char c = '1';
			if (type == OrderType.Limit)
			{
				c = '2';
			}
			if (type == OrderType.Stop)
			{
				c = '3';
			}
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(text), new Symbol(symbol), new Side((side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new OrderQty(lot));
			switch (fill)
			{
			case FillPolicy.IOC:
				newOrderSingle.SetField(new TimeInForce('3'));
				break;
			case FillPolicy.FOK:
				newOrderSingle.SetField(new TimeInForce('4'));
				break;
			default:
				newOrderSingle.SetField(new TimeInForce('1'));
				break;
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(price));
			}
			if (c == '3')
			{
				newOrderSingle.SetField(new StopPx(price));
			}
			try
			{
				if (lastLoggedSessionIdTR != null)
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					return text;
				}
			}
			catch
			{
				return string.Empty;
			}
		}
		return string.Empty;
	}

	public void Cancel(string clid, OrderSide side)
	{
		lock (tradeLock)
		{
			string val = GenerateClOrdId("X");
			OrderCancelRequest orderCancelRequest = new OrderCancelRequest();
			orderCancelRequest.SetField(new OrigClOrdID(clid));
			orderCancelRequest.SetField(new ClOrdID(val));
			orderCancelRequest.SetField(new Side((side == OrderSide.Buy) ? '1' : '2'));
			orderCancelRequest.SetField(new TransactTime(DateTime.UtcNow, showMilliseconds: true));
			try
			{
				if (lastLoggedSessionIdTR != null)
				{
					Session.SendToTarget(orderCancelRequest, lastLoggedSessionIdTR);
				}
			}
			catch
			{
			}
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			string val = GenerateClOrdId("O");
			char c = '1';
			if (request.Type == OrderType.Limit)
			{
				c = '2';
			}
			if (request.Type == OrderType.Stop)
			{
				c = '3';
			}
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			newOrderSingle.SetField(new HandlInst('1'));
			newOrderSingle.SetField(new SenderSubID(login));
			newOrderSingle.SetField(new Password(password));
			if (request.Fill == FillPolicy.IOC)
			{
				newOrderSingle.SetField(new TimeInForce('3'));
			}
			else if (request.Fill == FillPolicy.FOK)
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			else
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(request.Price));
			}
			if (c == '3')
			{
				newOrderSingle.SetField(new StopPx(request.Price));
			}
			if (!string.IsNullOrEmpty(request.QuoteId))
			{
				newOrderSingle.SetField(new QuoteID(request.QuoteId));
			}
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				if (lastLoggedSessionIdTR != null)
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
					{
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
				char c = '1';
				if (request.Type == OrderType.Limit)
				{
					c = '2';
				}
				if (request.Type == OrderType.Stop)
				{
					c = '3';
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				newOrderSingle.SetField(new HandlInst('1'));
				newOrderSingle.SetField(new SenderSubID(login));
				newOrderSingle.SetField(new Password(password));
				if (request.Fill == FillPolicy.IOC)
				{
					newOrderSingle.SetField(new TimeInForce('3'));
				}
				else if (request.Fill == FillPolicy.FOK)
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				else
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
				}
				if (!string.IsNullOrEmpty(request.QuoteId))
				{
					newOrderSingle.SetField(new QuoteID(request.QuoteId));
				}
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					if (lastLoggedSessionIdTR != null)
					{
						Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
						while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
						{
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
		return false;
	}

	public bool GetPositionsRequest()
	{
		RequestForPositions requestForPositions = new RequestForPositions();
		requestForPositions.SetField(new PosReqID(GenerateClOrdId("P")));
		requestForPositions.SetField(new PosReqType(0));
		requestForPositions.SetField(new NoPartyIDs(1));
		RequestForPositions.NoPartyIDsGroup noPartyIDsGroup = new RequestForPositions.NoPartyIDsGroup();
		noPartyIDsGroup.SetField(new PartyID("*"));
		requestForPositions.AddGroup(noPartyIDsGroup);
		try
		{
			if (lastLoggedSessionIdTR != null)
			{
				Session.SendToTarget(requestForPositions, lastLoggedSessionIdTR);
				return true;
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
		return false;
	}
}
