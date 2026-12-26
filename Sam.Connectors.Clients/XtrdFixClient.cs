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
using Sam.Connectors.Models;

namespace Sam.Connectors.Clients;

public class XtrdFixClient(string config, XtrdFixConnectionModel model) : ConnectorBase, IApplication
{
	private class Book
	{
		public SortedSet<decimal> BidBook = new SortedSet<decimal>();

		public SortedSet<decimal> AskBook = new SortedSet<decimal>();

		public decimal? BestBid { get; private set; }

		public decimal? BestAsk { get; private set; }

		public bool FillBidAsk()
		{
			bool result = false;
			decimal? num = ((BidBook.Count > 0) ? new decimal?(BidBook.Last()) : ((decimal?)null));
			decimal? num2 = ((AskBook.Count > 0) ? new decimal?(AskBook.First()) : ((decimal?)null));
			if (!(num == BestBid))
			{
				BestBid = num;
				result = true;
			}
			if (!(num2 == BestAsk))
			{
				BestAsk = num2;
				result = true;
			}
			return result;
		}
	}

	private class SmbInfo
	{
		public string Exchange { get; } = string.Empty;

		public string BrokerSymbol { get; } = string.Empty;

		public SmbInfo(string symbol)
		{
			string[] array = symbol.Split("##");
			if (array != null && array.Length >= 2)
			{
				Exchange = array[0];
				BrokerSymbol = array[1];
			}
		}

		public static string FromBroker(string exchange, string symbol)
		{
			return exchange + "##" + symbol;
		}
	}

	private readonly Dictionary<string, Book> marketBook = new Dictionary<string, Book>();

	private readonly string login = model.Login;

	private readonly string password = model.Password;

	private readonly string loginTrade = model.LoginTrade;

	private readonly string passwordTrade = model.PasswordTrade;

	private readonly string tradingAccountId = model.TradingAccountId;

	private readonly bool tradeSession = model.TradeSession;

	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int uniqueOrderCounter;

	public override string ViewId()
	{
		return "XTRD FIX" + login;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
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
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(0));
				SmbInfo smbInfo = new SmbInfo(symbol);
				marketDataRequest.SetField(new MDUpdateType(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(smbInfo.BrokerSymbol));
				noRelatedSymGroup.Set(new SecurityExchange(smbInfo.Exchange));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				marketBook[symbol] = new Book();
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
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(0));
				SmbInfo smbInfo = new SmbInfo(value.Symbol);
				marketDataRequest.SetField(new MDUpdateType(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(smbInfo.BrokerSymbol));
				noRelatedSymGroup.Set(new SecurityExchange(smbInfo.Exchange));
				marketDataRequest.AddGroup(noRelatedSymGroup);
				try
				{
					Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
				}
				catch (Exception ex)
				{
					OnLogError(ViewId() + " " + ex.Message);
				}
				marketBook.Remove(symbol);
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
			if (sessionID.SessionQualifier.StartsWith('Q'))
			{
				message.SetField(new Username(login));
				message.SetField(new Password(password));
			}
			else
			{
				message.SetField(new Username(loginTrade));
				message.SetField(new Password(passwordTrade));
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
		if (message is MarketDataSnapshotFullRefresh message2)
		{
			OnQuoteReceive(message2, sessionID);
		}
		else if (message is MarketDataIncrementalRefresh message3)
		{
			OnMarketDataIncremental(message3, sessionID);
		}
		else if (message is ExecutionReport ex)
		{
			OnExecutionReport(ex, sessionID);
		}
	}

	private void OnMarketDataIncremental(MarketDataIncrementalRefresh message, SessionID _)
	{
		try
		{
			string symbol = message.GetString(55);
			string key = SmbInfo.FromBroker(message.GetString(207), symbol);
			TickEventArgs value = null;
			lock (smbToQuote)
			{
				int num = message.GetInt(268);
				if (marketBook.TryGetValue(key, out var value2))
				{
					for (int i = 1; i <= num; i++)
					{
						MarketDataSnapshotFullRefresh.NoMDEntriesGroup noMDEntriesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();
						message.GetGroup(i, noMDEntriesGroup);
						char c = noMDEntriesGroup.GetChar(279);
						char c2 = noMDEntriesGroup.GetChar(269);
						decimal item = noMDEntriesGroup.GetDecimal(270);
						switch (c)
						{
						case '0':
							switch (c2)
							{
							case '0':
								value2.BidBook.Add(item);
								break;
							case '1':
								value2.AskBook.Add(item);
								break;
							}
							break;
						case '2':
							switch (c2)
							{
							case '0':
								value2.BidBook.Remove(item);
								break;
							case '1':
								value2.AskBook.Remove(item);
								break;
							}
							break;
						}
					}
					if (value2.FillBidAsk() && smbToQuote.TryGetValue(key, out value))
					{
						if (value2.BestBid.HasValue)
						{
							value.Bid = value2.BestBid.Value;
						}
						if (value2.BestAsk.HasValue)
						{
							value.Ask = value2.BestAsk.Value;
						}
					}
				}
			}
			if (value != null)
			{
				OnTick(value);
			}
		}
		catch
		{
		}
	}

	private void OnQuoteReceive(MarketDataSnapshotFullRefresh message, SessionID _)
	{
		try
		{
			string symbol = message.GetString(55);
			string key = SmbInfo.FromBroker(message.GetString(207), symbol);
			TickEventArgs value = null;
			lock (smbToQuote)
			{
				int num = message.GetInt(268);
				if (marketBook.TryGetValue(key, out var value2))
				{
					for (int i = 1; i <= num; i++)
					{
						MarketDataSnapshotFullRefresh.NoMDEntriesGroup noMDEntriesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();
						message.GetGroup(i, noMDEntriesGroup);
						char c = noMDEntriesGroup.GetChar(269);
						decimal item = noMDEntriesGroup.GetDecimal(270);
						switch (c)
						{
						case '0':
							value2.BidBook.Add(item);
							break;
						case '1':
							value2.AskBook.Add(item);
							break;
						}
					}
				}
				if (value2.FillBidAsk() && smbToQuote.TryGetValue(key, out value))
				{
					if (value2.BestBid.HasValue)
					{
						value.Bid = value2.BestBid.Value;
					}
					if (value2.BestAsk.HasValue)
					{
						value.Ask = value2.BestAsk.Value;
					}
				}
			}
			if (value != null)
			{
				OnTick(value);
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	private void OnExecutionReport(ExecutionReport ex, SessionID _)
	{
		char c = ex.GetChar(39);
		string symbol = ex.GetString(55);
		string exchange = ex.GetString(100);
		string pid = SmbInfo.FromBroker(exchange, symbol);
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
			SmbInfo smbInfo = new SmbInfo(request.Symbol);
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
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(val), new Symbol(smbInfo.BrokerSymbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new Account(tradingAccountId));
			newOrderSingle.SetField(new OrderQty(request.Lot));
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
			newOrderSingle.SetField(new ExDestination(smbInfo.Exchange));
			newOrderSingle.SetField(smbInfo.BrokerSymbol.StartsWith("PERP") ? new SecurityType("PERPSWAP") : new SecurityType("FUT"));
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				if (lastLoggedSessionIdTR != null)
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					int num = 15000;
					while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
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
				SmbInfo smbInfo = new SmbInfo(request.Symbol);
				char c = '1';
				if (request.Type == OrderType.Limit)
				{
					c = '2';
				}
				if (request.Type == OrderType.Stop)
				{
					c = '3';
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(smbInfo.BrokerSymbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new Account(tradingAccountId));
				newOrderSingle.SetField(new OrderQty(request.Volume));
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
				newOrderSingle.SetField(new ExDestination(smbInfo.Exchange));
				newOrderSingle.SetField(smbInfo.BrokerSymbol.StartsWith("PERP") ? new SecurityType("PERPSWAP") : new SecurityType("FUT"));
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
