using System;
using System.Collections.Generic;
using QuickFix;
using QuickFix.FIX44;
using QuickFix.Fields;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

internal class Exchange24FixClient(string config, string login, string password, bool useLogging) : ConnectorBase, IApplication
{
	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private int uniqueOrderCounter;

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "24EXCHANGE FIX";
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
			return lastLoggedSessionIdMD != null;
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
				marketDataRequest.SetField(new Symbol(symbol));
				marketDataRequest.SetField(new SecurityType("FOR"));
				marketDataRequest.SetField(new CFICode("SPOT"));
				marketDataRequest.SetField(new SettlType("SP"));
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
				marketDataRequest.SetField(new Symbol(symbol));
				marketDataRequest.SetField(new SecurityType("FOR"));
				marketDataRequest.SetField(new CFICode("SPOT"));
				marketDataRequest.SetField(new SettlType("SP"));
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
			lastLoggedSessionIdMD = sessionID;
			flag = lastLoggedSessionIdMD != null;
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
			lastLoggedSessionIdMD = null;
			smbToQuote.Clear();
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
	}

	private void OnQuoteReceive(MarketDataSnapshotFullRefresh message, SessionID _)
	{
		try
		{
			string key = message.GetString(55);
			TickEventArgs value = null;
			lock (smbToQuote)
			{
				smbToQuote.TryGetValue(key, out value);
			}
			if (value == null)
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
					value.Bid = num2;
					break;
				case '1':
					value.Ask = num2;
					break;
				}
			}
			OnTick(value);
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		return new List<OrderInformation>();
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		return new OrderOpenResult
		{
			Error = "Not implemented."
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
		return new OrderCloseResult
		{
			Error = "Not implemented."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
