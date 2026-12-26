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

public class PrimeXmFixClient(string account, string login_trade, string password_trade, string login_quote, string password_quote, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private readonly Dictionary<string, TickEventArgs> subscriptionIdToQuote = new Dictionary<string, TickEventArgs>();

	private readonly string quoteSenderCompId = ReadSessionSetting(config, 0, "SenderCompID");

	private readonly string quoteTargetCompId = ReadSessionSetting(config, 0, "TargetCompID");

	private readonly string tradeSenderCompId = ReadSessionSetting(config, 1, "SenderCompID");

	private readonly string tradeTargetCompId = ReadSessionSetting(config, 1, "TargetCompID");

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
		return "PRIMEXM FIX " + login_quote;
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
			if (!smbToQuote.TryGetValue(symbol, out var value))
			{
				value = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateSubscribeReqId()
				};
				smbToQuote[symbol] = value;
				subscriptionIdToQuote[value.SubscriptionId] = value;
			}
			if (lastLoggedSessionIdMD != null)
			{
				SendMarketDataSubscribe(value);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			TickEventArgs value2;
			if (lastLoggedSessionIdMD != null)
			{
				if (smbToQuote.TryGetValue(symbol, out var value))
				{
					smbToQuote.Remove(symbol);
					subscriptionIdToQuote.Remove(value.SubscriptionId);
					MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(1));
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
			else if (smbToQuote.TryGetValue(symbol, out value2))
			{
				smbToQuote.Remove(symbol);
				subscriptionIdToQuote.Remove(value2.SubscriptionId);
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

	private string GenerateSubscribeReqId()
	{
		string result = uniqueOrderCounter.ToString("00");
		uniqueOrderCounter++;
		if (uniqueOrderCounter >= 100)
		{
			uniqueOrderCounter = 0;
		}
		return result;
	}

	private void SendMarketDataSubscribe(TickEventArgs quote)
	{
		if (quote != null && lastLoggedSessionIdMD != null)
		{
			MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(quote.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
			MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
			noMDEntryTypesGroup.Set(new MDEntryType('0'));
			marketDataRequest.AddGroup(noMDEntryTypesGroup);
			MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup2 = new MarketDataRequest.NoMDEntryTypesGroup();
			noMDEntryTypesGroup2.Set(new MDEntryType('1'));
			marketDataRequest.AddGroup(noMDEntryTypesGroup2);
			MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
			noRelatedSymGroup.Set(new Symbol(quote.Symbol));
			marketDataRequest.AddGroup(noRelatedSymGroup);
			Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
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

	private static string ReadSessionSetting(string cfg, int sessionIndex, string key)
	{
		if (string.IsNullOrWhiteSpace(cfg) || string.IsNullOrWhiteSpace(key))
		{
			return string.Empty;
		}
		int num = -1;
		string[] array = cfg.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (text.Length == 0)
			{
				continue;
			}
			if (text.StartsWith('['))
			{
				if (text.Equals("[SESSION]", StringComparison.OrdinalIgnoreCase))
				{
					num++;
				}
			}
			else if (num == sessionIndex && text.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
			{
				return text.Substring(key.Length + 1).Trim();
			}
		}
		return string.Empty;
	}

	private bool MatchesCompId(string expected, string actual)
	{
		if (!string.IsNullOrWhiteSpace(expected) && !string.IsNullOrWhiteSpace(actual))
		{
			return string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private bool IsQuoteSession(SessionID sessionID)
	{
		if (!tradeSession)
		{
			return true;
		}
		if (MatchesCompId(quoteSenderCompId, sessionID.SenderCompID) && MatchesCompId(quoteTargetCompId, sessionID.TargetCompID))
		{
			return true;
		}
		if (MatchesCompId(tradeSenderCompId, sessionID.SenderCompID) && MatchesCompId(tradeTargetCompId, sessionID.TargetCompID))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(sessionID.SenderCompID) && sessionID.SenderCompID.StartsWith('Q'))
		{
			return true;
		}
		lock (smbToQuote)
		{
			return lastLoggedSessionIdMD == null || lastLoggedSessionIdMD.Equals(sessionID);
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
			if (IsQuoteSession(sessionID))
			{
				lastLoggedSessionIdMD = sessionID;
			}
			else
			{
				lastLoggedSessionIdTR = sessionID;
			}
			flag = lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
		if (!flag)
		{
			return;
		}
		lock (smbToQuote)
		{
			foreach (TickEventArgs value in smbToQuote.Values)
			{
				try
				{
					SendMarketDataSubscribe(value);
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
				}
			}
		}
		OnLoggedIn();
	}

	public void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (IsQuoteSession(sessionID))
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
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
			if (IsQuoteSession(sessionID))
			{
				message.SetField(new Password(password_quote));
				message.SetField(new Username(login_quote));
			}
			else
			{
				message.SetField(new Password(password_trade));
				message.SetField(new Username(login_trade));
			}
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
		if (message is MassQuote)
		{
			OnMassQuoteReceive(message as MassQuote, sessionID);
		}
		if (message is MarketDataSnapshotFullRefresh)
		{
			OnQuoteReceive(message as MarketDataSnapshotFullRefresh, sessionID);
		}
		else if (message is ExecutionReport)
		{
			OnExecutionReport(message as ExecutionReport, sessionID);
		}
	}

	private void OnMassQuoteReceive(MassQuote message, SessionID sessionID)
	{
		MassQuote.NoQuoteSetsGroup noQuoteSetsGroup = new MassQuote.NoQuoteSetsGroup();
		MassQuote.NoQuoteSetsGroup.NoQuoteEntriesGroup noQuoteEntriesGroup = new MassQuote.NoQuoteSetsGroup.NoQuoteEntriesGroup();
		if (message.IsSetField(117))
		{
			string text = message.GetString(117);
			if (text != null)
			{
				MassQuoteAcknowledgement massQuoteAcknowledgement = new MassQuoteAcknowledgement();
				massQuoteAcknowledgement.SetField(new QuoteID(text));
				Session.SendToTarget(massQuoteAcknowledgement, sessionID);
			}
		}
		try
		{
			int num = message.GetInt(296);
			for (int i = 1; i <= num; i++)
			{
				message.GetGroup(i, noQuoteSetsGroup);
				string key = noQuoteSetsGroup.GetString(302);
				TickEventArgs e = null;
				lock (smbToQuote)
				{
					if (subscriptionIdToQuote.TryGetValue(key, out var value))
					{
						e = value;
					}
				}
				try
				{
					if (e == null || !noQuoteSetsGroup.IsSetField(295))
					{
						continue;
					}
					int num2 = noQuoteSetsGroup.GetInt(295);
					for (int j = 1; j <= num2; j++)
					{
						noQuoteSetsGroup.GetGroup(j, noQuoteEntriesGroup);
						if (noQuoteEntriesGroup.GetInt(299) == 0)
						{
							if (noQuoteEntriesGroup.IsSetField(188))
							{
								e.Bid = noQuoteEntriesGroup.GetDecimal(188);
							}
							if (noQuoteEntriesGroup.IsSetField(190))
							{
								e.Ask = noQuoteEntriesGroup.GetDecimal(190);
							}
							OnTick(e);
						}
					}
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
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
		bool flag = ex.GetString(11)[0] == 'C';
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (smbToQuote)
		{
			bool flag2 = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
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
						orderInformation.Volume -= ex.CumQty.Value;
						if (orderInformation.Volume <= 0m)
						{
							Positions.Remove(orderInformation);
						}
					}
					else
					{
						orderInformation.Volume = ex.CumQty.Value;
					}
					flag2 = true;
					tradeResult = orderInformation;
					tradeResultReceived.Set();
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
			newOrderSingle.SetField(new Account(account));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			if (c != '1')
			{
				if (request.LifeTimeMs > 0)
				{
					newOrderSingle.SetField(new IntField(10000, request.LifeTimeMs));
				}
				if (request.Slippage > 0)
				{
					newOrderSingle.SetField(new DecimalField(10001, (decimal)(Math.Pow(10.0, -request.Digits) * (double)request.Slippage)));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
				}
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
			char c = '1';
			if (request.Type == OrderType.Limit)
			{
				c = '2';
			}
			if (request.Type == OrderType.Stop)
			{
				c = '3';
			}
			lock (smbToQuote)
			{
				orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
			}
			if (orderInformation != null)
			{
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new Account(account));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				if (c != '1')
				{
					if (request.LifetimeMs > 0)
					{
						newOrderSingle.SetField(new IntField(10000, request.LifetimeMs));
					}
					if (request.Slippage > 0)
					{
						newOrderSingle.SetField(new DecimalField(10001, (decimal)(Math.Pow(10.0, -request.Digits) * (double)request.Slippage)));
					}
					if (c == '2')
					{
						newOrderSingle.SetField(new Price(request.Price));
					}
					if (c == '3')
					{
						newOrderSingle.SetField(new StopPx(request.Price));
					}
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
		return new OrderCloseResult
		{
			Error = "Timeout error."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}
}
