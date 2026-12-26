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

public class GoldIMatrixFixClient(string login, string password, string account, string config) : ConnectorBase, IApplication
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
		return "GOLD IMATRIX FIX " + login;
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
			return lastLoggedSessionIdMD != null && lastLoggedSessionIdTR != null;
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD == null)
			{
				return;
			}
			string[] array = id.Split('#');
			symbol = array[1];
			string val = array[0];
			if (!smbToQuote.ContainsKey(symbol))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId()
				};
				smbToQuote[symbol] = e;
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(e.SubscriptionId), new SubscriptionRequestType('1'), new MarketDepth(1));
				marketDataRequest.SetField(new MDUpdateType(1));
				MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
				noMDEntryTypesGroup.Set(new MDEntryType('0'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				noMDEntryTypesGroup.Set(new MDEntryType('1'));
				marketDataRequest.AddGroup(noMDEntryTypesGroup);
				MarketDataRequest.NoRelatedSymGroup noRelatedSymGroup = new MarketDataRequest.NoRelatedSymGroup();
				noRelatedSymGroup.Set(new Symbol(symbol));
				noRelatedSymGroup.Set(new CFICode(val));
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
				MarketDataRequest marketDataRequest = new MarketDataRequest(new MDReqID(value.SubscriptionId), new SubscriptionRequestType('2'), new MarketDepth(0));
				marketDataRequest.SetField(new MDUpdateType(1));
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
			flag = lastLoggedSessionIdMD != null && lastLoggedSessionIdTR != null;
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
			if (!string.IsNullOrEmpty(password))
			{
				message.SetField(new Password(password));
			}
			if (!string.IsNullOrEmpty(login))
			{
				message.SetField(new Username(login));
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
		string mtid = ex.GetString(41);
		string value = ex.Symbol.Value;
		OrderSide side = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		bool flag = ex.PositionEffect.Value == 'O';
		lock (smbToQuote)
		{
			if (c == '2')
			{
				OrderInformation orderInformation = null;
				if (flag)
				{
					orderInformation = new OrderInformation
					{
						Id = mtid,
						Symbol = value,
						Side = side,
						OpenTime = DateTime.UtcNow
					};
					Positions.Add(orderInformation);
				}
				else
				{
					orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == mtid);
					if (orderInformation != null)
					{
						Positions.Remove(orderInformation);
					}
				}
				if (orderInformation != null)
				{
					orderInformation.OpenPrice = ex.GetDecimal(6);
					orderInformation.Volume = ex.CumQty.Value;
				}
				tradeResult = orderInformation;
				tradeResultReceived.Set();
			}
			if (c == '4' || c == '8')
			{
				OrderInformation orderInformation2 = Positions.FirstOrDefault((OrderInformation x) => x.Id == mtid);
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
			if (!string.IsNullOrEmpty(symbol))
			{
				return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
			}
			return Positions.ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string text = null;
		lock (smbToQuote)
		{
			if (smbToQuote.TryGetValue(request.Symbol, out var value))
			{
				string[] array = value.SymbolId.Split('#');
				request.Symbol = array[1];
				text = array[0];
			}
		}
		if (text != null)
		{
			lock (tradeLock)
			{
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId()), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(), new OrdType('1'));
				if (!string.IsNullOrEmpty(account))
				{
					newOrderSingle.SetField(new Account(account));
				}
				newOrderSingle.SetField(new CFICode(text));
				newOrderSingle.SetField(new OrderQty(request.Lot));
				newOrderSingle.SetField(new PositionEffect('O'));
				tradeResult = null;
				tradeResultReceived.Reset();
				try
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
		string text = null;
		lock (smbToQuote)
		{
			if (smbToQuote.TryGetValue(request.Symbol, out var value))
			{
				string[] array = value.SymbolId.Split('#');
				request.Symbol = array[1];
				text = array[0];
			}
		}
		if (text != null)
		{
			lock (tradeLock)
			{
				OrderInformation orderInformation = null;
				lock (smbToQuote)
				{
					orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
				}
				if (orderInformation != null)
				{
					NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId()), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(), new OrdType('1'));
					if (!string.IsNullOrEmpty(account))
					{
						newOrderSingle.SetField(new Account(account));
					}
					newOrderSingle.SetField(new CFICode(text));
					newOrderSingle.SetField(new OrderQty(request.Volume));
					newOrderSingle.SetField(new PositionEffect('C'));
					newOrderSingle.SetField(new StringField(41, request.OrderId));
					tradeResult = null;
					tradeResultReceived.Reset();
					try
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
