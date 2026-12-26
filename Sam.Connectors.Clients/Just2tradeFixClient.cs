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

public class Just2tradeFixClient(string login_quote, string password_quote, string login_trade, string password_trade, string config, bool tradeSession, bool useLogging, bool netting) : ConnectorBase, IApplication
{
	private class SmbInfo
	{
		public string Symbol { get; } = string.Empty;

		public string Id { get; } = string.Empty;

		public SmbInfo(string symbol)
		{
			string[] array = symbol.Split("##");
			if (array != null && array.Length >= 2)
			{
				Symbol = array[0];
				Id = array[1];
			}
		}

		public static string FromBroker(string symbol, string id)
		{
			return symbol + "##" + id;
		}
	}

	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> idToQuote = new Dictionary<string, TickEventArgs>();

	private readonly Dictionary<string, string> symbolToId = new Dictionary<string, string>();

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
		return "JUST2TRADE FIX " + login_quote;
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
		lock (idToQuote)
		{
			return lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (idToQuote)
		{
			if (lastLoggedSessionIdMD == null)
			{
				return;
			}
			id = new SmbInfo(symbol).Id;
			symbolToId[symbol] = id;
			if (!idToQuote.ContainsKey(id))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId()
				};
				idToQuote[id] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(id));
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
		lock (idToQuote)
		{
			if (lastLoggedSessionIdMD == null)
			{
				return;
			}
			id = new SmbInfo(symbol).Id;
			if (idToQuote.TryGetValue(id, out var value))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(id));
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
			catch
			{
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
		lock (idToQuote)
		{
			if (sessionID.SenderSubID == "QUOTE")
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
		lock (idToQuote)
		{
			if (sessionID.SenderSubID == "QUOTE")
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
			idToQuote.Clear();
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
			message.SetField(new EncryptMethod(0));
			message.SetField(new HeartBtInt(30));
			if (sessionID.SenderSubID.StartsWith('Q'))
			{
				message.SetField(new Password(password_quote));
				message.SetField(new Username(login_quote));
			}
			else
			{
				message.SetField(new Password(password_trade));
				message.SetField(new Username(login_trade));
			}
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
		else if (message is ExecutionReport)
		{
			OnExecutionReport(message as ExecutionReport, sessionID);
		}
	}

	private void OnQuoteReceive(MarketDataSnapshotFullRefresh message, SessionID _)
	{
		try
		{
			string key = message.GetString(55);
			TickEventArgs e = null;
			lock (idToQuote)
			{
				if (idToQuote.TryGetValue(key, out var value))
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
		string id;
		string key = (id = ex.Symbol.Value);
		if (ex.IsSetField(721))
		{
			id = ex.GetString(721);
		}
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (idToQuote)
		{
			if (!idToQuote.TryGetValue(key, out var value))
			{
				return;
			}
			bool flag = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value2 = ex.CumQty.Value;
				if (value2 > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == id);
					if (orderInformation == null)
					{
						orderInformation = new OrderInformation
						{
							Id = id,
							Symbol = value.Symbol,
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
							orderInformation.Volume -= value2;
							if (orderInformation.Volume <= 0m)
							{
								Positions.Remove(orderInformation);
							}
						}
						else
						{
							orderInformation.Volume = value2;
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
		lock (idToQuote)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	private static int PrepareExpireTimeAndGetTimeout(NewOrderSingle request, char otype, decimal price, int lifetimeMs)
	{
		int result = 5000;
		if (otype == '2')
		{
			request.SetField(new Price(price));
		}
		if (otype == '3')
		{
			request.SetField(new StopPx(price));
		}
		if (otype != '1')
		{
			int num = 3;
			if (lifetimeMs > 0)
			{
				num = lifetimeMs / 1000 + 1;
				result = num * 1000 + 2;
			}
			request.SetField(new ExpireTime(DateTime.UtcNow.AddSeconds(num), showMilliseconds: false));
		}
		return result;
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			string val = symbolToId[request.Symbol];
			char val2 = ((request.Side == OrderSide.Buy) ? '1' : '2');
			string val3 = GenerateClOrdId();
			char c = '1';
			if (request.Type == OrderType.Limit)
			{
				c = '2';
			}
			if (request.Type == OrderType.Stop)
			{
				c = '3';
			}
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val3), new Symbol(val), new Side(val2), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			int num = PrepareExpireTimeAndGetTimeout(newOrderSingle, c, request.Price, request.LifeTimeMs);
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
				while (!tradeResultReceived.WaitOne(250) && !request.CancelToken.WaitOne(0) && IsLoggedIn())
				{
					num -= 250;
					if (num < 0)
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

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			OrderInformation orderInformation = null;
			string val = request.Symbol;
			lock (idToQuote)
			{
				orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
				val = symbolToId[request.Symbol];
			}
			if (orderInformation != null)
			{
				string val2 = GenerateClOrdId();
				char c = '1';
				if (request.Type == OrderType.Limit)
				{
					c = '2';
				}
				if (request.Type == OrderType.Stop)
				{
					c = '3';
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(aSide: new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), aClOrdID: new ClOrdID(val2), aSymbol: new Symbol(val), aTransactTime: new TransactTime(DateTime.UtcNow, showMilliseconds: true), aOrdType: new OrdType(c));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				if (!netting)
				{
					newOrderSingle.SetField(new PosMaintRptID(request.OrderId));
				}
				int num = PrepareExpireTimeAndGetTimeout(newOrderSingle, c, request.Price, request.LifetimeMs);
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					while (!tradeResultReceived.WaitOne(250) && IsLoggedIn())
					{
						num -= 250;
						if (num < 0 || request.CancelToken.WaitOne(0))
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
