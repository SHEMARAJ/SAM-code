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

public class LMaxFixClient(string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> idToQuote = new Dictionary<string, TickEventArgs>();

	private readonly Dictionary<string, string> symbolToId = new Dictionary<string, string>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private readonly SymbolIdParser sidParser = new SymbolIdParser();

	private bool sidParserMode;

	private int uniqueOrderCounter;

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public override string ViewId()
	{
		return "LMAX FIX " + login;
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
		if (sidParser.CanParse(symbol))
		{
			SymbolId symbolId = sidParser.Parse(symbol);
			symbol = symbolId.Symbol;
			id = symbolId.Id;
			sidParserMode = true;
		}
		lock (idToQuote)
		{
			if (lastLoggedSessionIdMD == null || !int.TryParse(id, out var _))
			{
				return;
			}
			symbolToId[sidParserMode ? sidParser.Combine(symbol, id) : symbol] = id;
			if (!idToQuote.ContainsKey(id))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = (sidParserMode ? sidParser.Combine(symbol, id) : symbol),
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
				noRelatedSymGroup.Set(new SecurityID(id));
				noRelatedSymGroup.Set(new SecurityIDSource("8"));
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
		if (sidParser.CanParse(symbol))
		{
			id = sidParser.Parse(symbol).Id;
			sidParserMode = true;
		}
		lock (idToQuote)
		{
			if (lastLoggedSessionIdMD != null && idToQuote.TryGetValue(id, out var value))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new SecurityID(id));
				noRelatedSymGroup.Set(new SecurityIDSource("8"));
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
			if (sessionID.TargetCompID.EndsWith('M'))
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
			if (sessionID.TargetCompID.EndsWith('M'))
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
			message.Header.SetField(new Password(password));
			message.Header.SetField(new Username(login));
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
			string key = message.GetString(48);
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
		ex.GetString(37);
		ex.GetString(11);
		string pid = ex.SecurityID.Value;
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (idToQuote)
		{
			if (!idToQuote.TryGetValue(pid, out var value))
			{
				return;
			}
			bool flag = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value2 = ex.CumQty.Value;
				if (value2 > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation == null)
					{
						orderInformation = new OrderInformation
						{
							Id = pid,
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

	private static void PrepareFill(FillPolicy fill, NewOrderSingle request)
	{
		switch (fill)
		{
		case FillPolicy.IOC:
			request.SetField(new TimeInForce('3'));
			break;
		case FillPolicy.FOK:
			request.SetField(new TimeInForce('4'));
			break;
		case FillPolicy.ANY:
			request.SetField(new TimeInForce('4'));
			break;
		default:
			request.SetField(new TimeInForce('1'));
			break;
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		if (tradeSession)
		{
			lock (tradeLock)
			{
				string val = symbolToId[request.Symbol];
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
				if (sidParser.CanParse(request.Symbol))
				{
					SymbolId symbolId = sidParser.Parse(request.Symbol);
					request.Symbol = symbolId.Symbol;
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val2), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(), new OrdType(c));
				newOrderSingle.SetField(new SecurityID(val));
				newOrderSingle.SetField(new SecurityIDSource("8"));
				newOrderSingle.SetField(new OrderQty(request.Lot));
				PrepareFill(request.Fill, newOrderSingle);
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
				}
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					int num = 15000;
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
		if (tradeSession)
		{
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
					if (sidParser.CanParse(request.Symbol))
					{
						SymbolId symbolId = sidParser.Parse(request.Symbol);
						request.Symbol = symbolId.Symbol;
					}
					NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val2), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(), new OrdType(c));
					newOrderSingle.SetField(new OrderQty(request.Volume));
					newOrderSingle.SetField(new SecurityID(val));
					newOrderSingle.SetField(new SecurityIDSource("8"));
					PrepareFill(request.Fill, newOrderSingle);
					if (c == '2')
					{
						newOrderSingle.SetField(new Price(request.Price));
					}
					if (c == '3')
					{
						newOrderSingle.SetField(new StopPx(request.Price));
					}
					tradeResult = null;
					tradeResultReceived.Reset();
					try
					{
						Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
						int num = 15000;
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
