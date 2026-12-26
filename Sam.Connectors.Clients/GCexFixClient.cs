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

public class GCexFixClient(string account, string login, string password, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	private class SmbInfo
	{
		public string Symbol { get; } = string.Empty;

		public string Cfi { get; } = string.Empty;

		public string Settl { get; } = string.Empty;

		public SmbInfo(string symbol)
		{
			string[] array = symbol.Split("##");
			if (array != null && array.Length >= 2)
			{
				Symbol = array[0];
				Cfi = array[1];
				Settl = "TOM";
			}
			else
			{
				Symbol = symbol;
				Cfi = "SPOT";
				Settl = "SP";
			}
		}

		public static string FromBroker(string symbol, string cfi)
		{
			if (cfi == "SPOT")
			{
				return symbol;
			}
			return symbol + "##" + cfi;
		}
	}

	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> symbolToQuote = new Dictionary<string, TickEventArgs>();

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
		return "GCEX FIX " + login;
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
		lock (symbolToQuote)
		{
			return lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (symbolToQuote)
		{
			if (lastLoggedSessionIdMD == null)
			{
				return;
			}
			SmbInfo smbInfo = new SmbInfo(symbol);
			if (!symbolToQuote.ContainsKey(smbInfo.Symbol))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId()
				};
				symbolToQuote[smbInfo.Symbol] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
				marketDataRequest.SetField(new Symbol(smbInfo.Symbol));
				marketDataRequest.SetField(new MDUpdateType(0));
				marketDataRequest.SetField(new SecurityType("FOR"));
				marketDataRequest.SetField(new CFICode(smbInfo.Cfi));
				marketDataRequest.SetField(new SettlType(smbInfo.Settl));
				marketDataRequest.SetField(new OnBehalfOfCompID(login));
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
		lock (symbolToQuote)
		{
			if (lastLoggedSessionIdMD == null)
			{
				return;
			}
			SmbInfo smbInfo = new SmbInfo(symbol);
			if (symbolToQuote.TryGetValue(smbInfo.Symbol, out var value))
			{
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
				marketDataRequest.SetField(new Symbol(smbInfo.Symbol));
				marketDataRequest.SetField(new MDUpdateType(0));
				marketDataRequest.SetField(new SecurityType("FOR"));
				marketDataRequest.SetField(new CFICode(smbInfo.Cfi));
				marketDataRequest.SetField(new SettlType(smbInfo.Settl));
				marketDataRequest.SetField(new OnBehalfOfCompID(password));
				try
				{
					Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
				}
				symbolToQuote.Remove(smbInfo.Symbol);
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
		lock (symbolToQuote)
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
		lock (symbolToQuote)
		{
			if (sessionID.SessionQualifier.StartsWith('Q'))
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
			symbolToQuote.Clear();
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
			lock (symbolToQuote)
			{
				if (symbolToQuote.TryGetValue(key, out var value))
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
		string symbol = ex.GetString(55);
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (symbolToQuote)
		{
			if (!symbolToQuote.TryGetValue(symbol, out var value))
			{
				return;
			}
			bool flag = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value2 = ex.CumQty.Value;
				if (value2 > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == symbol);
					if (orderInformation == null)
					{
						orderInformation = new OrderInformation
						{
							Id = symbol,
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
		lock (symbolToQuote)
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
				char val = ((request.Side == OrderSide.Buy) ? '1' : '2');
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
				SmbInfo smbInfo = new SmbInfo(request.Symbol);
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val2), new Symbol(smbInfo.Symbol), new Side(val), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new OnBehalfOfCompID(login));
				newOrderSingle.SetField(new Account(account));
				newOrderSingle.SetField(new CFICode(smbInfo.Cfi));
				newOrderSingle.SetField(new SecurityType("FOR"));
				newOrderSingle.SetField(new Symbol(smbInfo.Symbol));
				newOrderSingle.SetField(new Currency(smbInfo.Symbol.Substring(0, 3)));
				newOrderSingle.SetField(new NoLegs(1));
				newOrderSingle.SetField(new LegSymbol(smbInfo.Symbol));
				newOrderSingle.SetField(new StringField(587, smbInfo.Settl));
				newOrderSingle.SetField(new LegQty(request.Lot));
				newOrderSingle.SetField(new LegSide(val));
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
					int num = 5000;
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
				lock (symbolToQuote)
				{
					orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
				}
				if (orderInformation != null)
				{
					SmbInfo smbInfo = new SmbInfo(request.Symbol);
					string val = GenerateClOrdId();
					char c = '1';
					if (request.Type == OrderType.Limit)
					{
						c = '2';
					}
					if (request.Type == OrderType.Stop)
					{
						c = '3';
					}
					char val2 = ((orderInformation.Side == OrderSide.Buy) ? '2' : '1');
					NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val), new Symbol(smbInfo.Symbol), new Side(val2), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
					newOrderSingle.SetField(new OnBehalfOfCompID(login));
					newOrderSingle.SetField(new Account(account));
					newOrderSingle.SetField(new CFICode(smbInfo.Cfi));
					newOrderSingle.SetField(new SecurityType("FOR"));
					newOrderSingle.SetField(new Symbol(smbInfo.Symbol));
					newOrderSingle.SetField(new Currency(smbInfo.Symbol.Substring(0, 3)));
					newOrderSingle.SetField(new NoLegs(1));
					newOrderSingle.SetField(new LegSymbol(smbInfo.Symbol));
					newOrderSingle.SetField(new StringField(587, smbInfo.Settl));
					newOrderSingle.SetField(new LegQty(request.Volume));
					newOrderSingle.SetField(new LegSide(val2));
					newOrderSingle.SetField(new OrderQty(request.Volume));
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
						int num = 5000;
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
