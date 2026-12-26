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

public class RoeFixClient(string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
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

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public override string ViewId()
	{
		return "ROE FIX" + login;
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
			OnLogError(ViewId() + " " + ex.Message, DateTime.UtcNow);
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
				marketDataRequest.SetField(new MarketDepth(1));
				marketDataRequest.SetField(new MDUpdateType(0));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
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
				marketDataRequest.SetField(new MarketDepth(1));
				marketDataRequest.SetField(new MDUpdateType(0));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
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
			message.SetField(new Username(login));
			message.SetField(new Password(password));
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
		if (message is MarketDataSnapshotFullRefresh message2)
		{
			OnQuoteReceive(message2, sessionID);
		}
		else if (message is ExecutionReport ex)
		{
			OnExecutionReport(ex, sessionID);
		}
		else if (message is PositionReport pr)
		{
			OnPositionReport(pr, sessionID);
		}
		else if (message is RequestForPositionsAck ack)
		{
			OnRequestForPositionAck(ack, sessionID);
		}
	}

	private void OnRequestForPositionAck(RequestForPositionsAck ack, SessionID _)
	{
		lock (smbToQuote)
		{
			OnLogInfo($"Total Positions: {ack.TotalNumPosReports.Value}");
		}
	}

	private void OnPositionReport(PositionReport pr, SessionID _)
	{
		string value = pr.GetString(55);
		lock (smbToQuote)
		{
			string value2 = pr.GetString(704);
			string value3 = pr.GetString(705);
			OnLogInfo($"{value} long_qty={value2} short_qty={value3}");
		}
	}

	private void OnQuoteReceive(MarketDataSnapshotFullRefresh message, SessionID _)
	{
		try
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
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	private void OnExecutionReport(ExecutionReport ex, SessionID _)
	{
		char c = ex.GetChar(39);
		string pid = ex.Symbol.Value;
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (smbToQuote)
		{
			bool flag = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value = ex.CumQty.Value;
				if (value > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation == null)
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
						flag = true;
						tradeResult = orderInformation;
						tradeResultReceived.Set();
					}
				}
			}
			if ((c == '4' || c == '8') && !flag)
			{
				tradeResult = null;
				tradeResultReceived.Set();
			}
			if (c == 'C' && !flag)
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
			if (request.Fill == FillPolicy.IOC)
			{
				newOrderSingle.SetField(new TimeInForce('3'));
			}
			else if (request.Fill == FillPolicy.FOK)
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			else if (request.Fill == FillPolicy.ANY)
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			else
			{
				newOrderSingle.SetField(new TimeInForce('1'));
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(request.Price));
			}
			if (c == '3')
			{
				newOrderSingle.SetField(new StopPx(request.Price));
			}
			newOrderSingle.SetField(new NoPartyIDs(1));
			newOrderSingle.SetField(new PositionEffect('O'));
			NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
			noPartyIDsGroup.SetField(new PartyID(login));
			noPartyIDsGroup.SetField(new PartyIDSource('D'));
			noPartyIDsGroup.SetField(new PartyRole(3));
			newOrderSingle.AddGroup(noPartyIDsGroup);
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
				if (request.Fill == FillPolicy.IOC)
				{
					newOrderSingle.SetField(new TimeInForce('3'));
				}
				else if (request.Fill == FillPolicy.FOK)
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				else if (request.Fill == FillPolicy.ANY)
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				else
				{
					newOrderSingle.SetField(new TimeInForce('1'));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
				}
				newOrderSingle.SetField(new NoPartyIDs(1));
				newOrderSingle.SetField(new PositionEffect('C'));
				NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
				noPartyIDsGroup.SetField(new PartyID(login));
				noPartyIDsGroup.SetField(new PartyIDSource('D'));
				noPartyIDsGroup.SetField(new PartyRole(3));
				newOrderSingle.AddGroup(noPartyIDsGroup);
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
}
