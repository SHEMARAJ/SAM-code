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

public class CfhFixClient(string login, string password, string account, string config, bool tradeSession) : ConnectorBase, IApplication
{
	private uint requestId = 1u;

	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int initialPositionsCounter;

	private int initialPositionsCount = -1;

	private int uniqueOrderCounter;

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "CFH FIX" + login;
	}

	public override void Start()
	{
		if (initiator == null)
		{
			try
			{
				SessionSettings settings = new SessionSettings(config);
				IMessageStoreFactory storeFactory = new FileStoreFactory(settings);
				ILogFactory logFactoryNullable = new FileLogFactory(settings);
				initiator = new SocketInitiator(this, storeFactory, settings, logFactoryNullable);
				initiator.Start();
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
			}
		}
	}

	public override bool IsLoggedIn()
	{
		lock (smbToQuote)
		{
			return lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession) && (initialPositionsCount == initialPositionsCounter || !tradeSession);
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
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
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
			if (lastLoggedSessionIdMD != null && smbToQuote.TryGetValue(symbol, out var value))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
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

	private string NextRequestID()
	{
		if (requestId == 65535)
		{
			requestId = 1u;
		}
		requestId++;
		return requestId.ToString();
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

	private void GetPositionsRequest()
	{
		RequestForPositions requestForPositions = new RequestForPositions(new PosReqID(NextRequestID()), new PosReqType(0), new Account(account), new AccountType(1), new ClearingBusinessDate(DateTime.UtcNow.ToString("yyyyMMdd-HH:mm:ss")), new TransactTime(DateTime.UtcNow, showMilliseconds: true));
		requestForPositions.SetField(new NoPartyIDs(0));
		requestForPositions.SetField(new IntField(5003, -1));
		try
		{
			Session.SendToTarget(requestForPositions, lastLoggedSessionIdTR);
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public void OnCreate(SessionID sessionID)
	{
	}

	public void OnLogon(SessionID sessionID)
	{
		bool flag = false;
		lock (smbToQuote)
		{
			if (sessionID.TargetCompID.EndsWith("Prices"))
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
			if (tradeSession)
			{
				GetPositionsRequest();
			}
			else
			{
				OnLoggedIn();
			}
		}
	}

	public void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.TargetCompID.EndsWith("Prices"))
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
			smbToQuote.Clear();
			initialPositionsCount = -1;
			initialPositionsCounter = 0;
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
			message.SetField(new Password(password));
			message.SetField(new Username(login));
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
		if (message is MarketDataSnapshotFullRefresh)
		{
			OnQuoteReceive(message as MarketDataSnapshotFullRefresh, sessionID);
		}
		else if (message is PositionReport)
		{
			OnPositionReport(message as PositionReport, sessionID);
		}
		else if (message is RequestForPositionsAck)
		{
			OnRequestForPositionAck(message as RequestForPositionsAck, sessionID);
		}
		else if (message is ExecutionReport)
		{
			OnExecutionReport(message as ExecutionReport, sessionID);
		}
	}

	private void OnRequestForPositionAck(RequestForPositionsAck ack, SessionID _)
	{
		bool flag = false;
		lock (smbToQuote)
		{
			initialPositionsCounter = 0;
			Positions.Clear();
			try
			{
				initialPositionsCount = ack.TotalNumPosReports.Value;
			}
			catch
			{
				initialPositionsCount = 0;
			}
			flag = (initialPositionsCount == 0 || !tradeSession) && lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
		if (flag)
		{
			OnLoggedIn();
		}
	}

	private void OnPositionReport(PositionReport pr, SessionID _)
	{
		bool flag = false;
		string text = pr.GetString(55);
		lock (smbToQuote)
		{
			OrderInformation orderInformation = new OrderInformation
			{
				Symbol = text,
				Id = text,
				OpenPrice = pr.SettlPrice.Value
			};
			string s = (pr.IsSetField(705) ? pr.GetString(705) : pr.GetString(704));
			orderInformation.Volume = long.Parse(s);
			orderInformation.Side = (pr.IsSetField(705) ? OrderSide.Sell : OrderSide.Buy);
			orderInformation.Track = ((!pr.IsSetField(5003)) ? 1 : pr.GetInt(5003));
			if (orderInformation.Volume != 0m)
			{
				Positions.Add(orderInformation);
			}
			initialPositionsCounter++;
			flag = (initialPositionsCount == initialPositionsCounter || !tradeSession) && lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
		if (flag)
		{
			OnLoggedIn();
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
		ex.GetString(37);
		string text = ex.GetString(11);
		string pid = ex.Symbol.Value;
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		int track = ((!ex.IsSetField(5003)) ? 1 : ex.GetInt(5003));
		bool flag = text[0] == 'C';
		lock (smbToQuote)
		{
			if (c == '2')
			{
				OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid && x.Track == track);
				if (orderInformation == null && !flag)
				{
					orderInformation = new OrderInformation
					{
						Id = pid,
						Symbol = ex.Symbol.Value,
						Side = orderSide,
						OpenTime = DateTime.UtcNow,
						Track = track
					};
					Positions.Add(orderInformation);
				}
				if (orderInformation != null)
				{
					if (orderInformation.Side != orderSide)
					{
						Positions.Remove(orderInformation);
					}
					orderInformation.OpenPrice = ex.GetDecimal(6);
					orderInformation.Volume = ex.CumQty.Value;
					tradeResult = orderInformation;
					tradeResultReceived.Set();
				}
			}
			if (c == '4' || c == '8')
			{
				OrderInformation orderInformation2 = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid && x.Track == track);
				if (orderInformation2 != null)
				{
					Positions.Remove(orderInformation2);
				}
				tradeResult = null;
				tradeResultReceived.Set();
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (smbToQuote)
		{
			if (track < 1)
			{
				track = 1;
			}
			return Positions.Where((OrderInformation x) => x.Track == track).ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("O")), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			newOrderSingle.SetField(new TimeInForce('1'));
			newOrderSingle.SetField(new NoPartyIDs(1));
			NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
			noPartyIDsGroup.SetField(new PartyID(login));
			noPartyIDsGroup.SetField(new PartyIDSource('D'));
			noPartyIDsGroup.SetField(new PartyRole(3));
			newOrderSingle.AddGroup(noPartyIDsGroup);
			if (request.Track > 0)
			{
				newOrderSingle.SetField(new IntField(5003, request.Track));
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
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				newOrderSingle.SetField(new TimeInForce('1'));
				newOrderSingle.SetField(new NoPartyIDs(1));
				newOrderSingle.SetField(new PositionEffect('C'));
				NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
				noPartyIDsGroup.SetField(new PartyID(login));
				noPartyIDsGroup.SetField(new PartyIDSource('D'));
				noPartyIDsGroup.SetField(new PartyRole(3));
				newOrderSingle.AddGroup(noPartyIDsGroup);
				if (orderInformation.Track > 0)
				{
					newOrderSingle.SetField(new IntField(5003, orderInformation.Track));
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
		return false;
	}
}
