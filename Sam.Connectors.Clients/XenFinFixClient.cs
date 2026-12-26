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

public class XenFinFixClient(string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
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

	private DateTime lastQuoteTime;

	private readonly PositionReport.NoPositionsGroup noPosGroup = new PositionReport.NoPositionsGroup();

	public override string ViewId()
	{
		return "XENFIN FIX" + login;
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
			return lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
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
					SubscriptionId = GenerateClOrdId("")
				};
				smbToQuote[symbol] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
				marketDataRequest.SetField(new MDUpdateType(0));
				marketDataRequest.SetField(new MDEntrySize(1m));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD != null && smbToQuote.TryGetValue(symbol, out var value) && value.SubscriptionId != null)
			{
				Session.SendToTarget(new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1)), lastLoggedSessionIdMD);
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
			message.SetField(new Username(login));
			message.SetField(new Password(password));
			message.SetField(new StringField(1131, "12"));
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
				lastQuoteTime = message.Header.GetDateTime(52);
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
		bool flag = text[0] == 'C';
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
			if (string.IsNullOrEmpty(symbol))
			{
				return Positions.ToList();
			}
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public void SendSecurityListRequest()
	{
		Session.SendToTarget(new SecurityListRequest(new SecurityReqID(GenerateClOrdId("")), new SecurityListRequestType(4)), lastLoggedSessionIdMD);
	}

	public void SendOrderStatusRequest(string clientOrderId)
	{
		OrderStatusRequest orderStatusRequest = new OrderStatusRequest();
		if (!string.IsNullOrEmpty(clientOrderId))
		{
			orderStatusRequest.SetField(new ClOrdID(clientOrderId));
		}
		orderStatusRequest.SetField(new TransactTime(DateTime.UtcNow, showMilliseconds: true));
		Session.SendToTarget(orderStatusRequest, lastLoggedSessionIdTR);
	}

	public void SendCancelOrderRequest(string clientOrderId)
	{
		if (!string.IsNullOrEmpty(clientOrderId))
		{
			OrderCancelRequest orderCancelRequest = new OrderCancelRequest();
			orderCancelRequest.SetField(new OrigClOrdID(clientOrderId));
			orderCancelRequest.SetField(new ClOrdID(GenerateClOrdId("")));
			orderCancelRequest.SetField(new TransactTime(DateTime.UtcNow, showMilliseconds: true));
			Session.SendToTarget(orderCancelRequest, lastLoggedSessionIdTR);
		}
	}

	public void SendPositionsReportRequest()
	{
		RequestForPositions requestForPositions = new RequestForPositions();
		requestForPositions.SetField(new PosReqID(GenerateClOrdId("P")));
		requestForPositions.SetField(new PosReqType(0));
		requestForPositions.SetField(new SubscriptionRequestType('0'));
		try
		{
			if (lastLoggedSessionIdTR != null)
			{
				Session.SendToTarget(requestForPositions, lastLoggedSessionIdTR);
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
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
			try
			{
				pr.GetGroup(1, noPosGroup);
				decimal num = noPosGroup.GetDecimal(704);
				decimal num2 = noPosGroup.GetDecimal(705);
				if (num != 0m || num2 != 0m)
				{
					OnLogInfo($"{value} long_qty={num} short_qty={num2}");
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
			else if (request.Fill == FillPolicy.FILL)
			{
				newOrderSingle.SetField(new TimeInForce('4'));
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(request.Price));
				if (request.LifeTimeMs > 0)
				{
					newOrderSingle.SetField(new TimeInForce('6'));
					newOrderSingle.SetField(new ExpireTime(lastQuoteTime.AddMilliseconds(request.LifeTimeMs), showMilliseconds: true));
				}
			}
			if (c == '3')
			{
				newOrderSingle.SetField(new StopPx(request.Price));
				if (request.LifeTimeMs > 0)
				{
					newOrderSingle.SetField(new TimeInForce('6'));
					newOrderSingle.SetField(new ExpireTime(lastQuoteTime.AddMilliseconds(request.LifeTimeMs), showMilliseconds: true));
				}
			}
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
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

	public override OrderCloseResult VirtualClose(VirtualCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
			if (orderInformation != null)
			{
				Positions.Remove(orderInformation);
				return new OrderCloseResult
				{
					ClosePrice = request.Price,
					ExecutionTime = DateTime.UtcNow - utcNow
				};
			}
		}
		return new OrderCloseResult
		{
			Error = "Timeout error."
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
				else if (request.Fill == FillPolicy.FILL)
				{
					newOrderSingle.SetField(new TimeInForce('4'));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
					if (request.LifetimeMs > 0)
					{
						newOrderSingle.SetField(new TimeInForce('6'));
						newOrderSingle.SetField(new ExpireTime(lastQuoteTime.AddMilliseconds(request.LifetimeMs), showMilliseconds: true));
					}
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
					if (request.LifetimeMs > 0)
					{
						newOrderSingle.SetField(new TimeInForce('6'));
						newOrderSingle.SetField(new ExpireTime(lastQuoteTime.AddMilliseconds(request.LifetimeMs), showMilliseconds: true));
					}
				}
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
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
