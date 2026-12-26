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

namespace Sam.Connectors;

public abstract class FixClientBase(string Name, string login, string password, string account, string config, bool tradeSession, bool useLogging) : ConnectorBase, IApplication
{
	public string login = login;

	public string password = password;

	public string config = config;

	public bool tradeSession = tradeSession;

	public string account = account;

	public uint requestId = 1u;

	public SocketInitiator initiator;

	public Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	public SessionID lastLoggedSessionIdMD;

	public SessionID lastLoggedSessionIdTR;

	public object tradeLock = new object();

	public ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	public OrderInformation tradeResult;

	public List<OrderInformation> Positions = new List<OrderInformation>();

	public int initialPositionsCounter;

	public int initialPositionsCount = -1;

	public int uniqueOrderCounter;

	public Session _session;

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	public string Name { get; set; } = Name;

	public override string ViewId()
	{
		return Name + login;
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
			return lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession) && (initialPositionsCount == initialPositionsCounter || !tradeSession);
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
		OnLogInfo(ViewId() + " Logout.");
	}

	public string NextRequestID()
	{
		if (requestId == 65535)
		{
			requestId = 1u;
		}
		requestId++;
		return requestId.ToString();
	}

	public string GenerateClOrdId(string prefix)
	{
		string result = prefix + DateTime.UtcNow.ToString("yyyyMMddHHmmss" + uniqueOrderCounter.ToString("00"));
		uniqueOrderCounter++;
		if (uniqueOrderCounter >= 100)
		{
			uniqueOrderCounter = 0;
		}
		return result;
	}

	public abstract void GetPositionsRequest();

	public virtual void OnCreate(SessionID sessionID)
	{
		_session = Session.LookupSession(sessionID);
	}

	public virtual void OnLogon(SessionID sessionID)
	{
		if (lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession))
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

	public virtual void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			smbToQuote.Clear();
			initialPositionsCount = -1;
			initialPositionsCounter = 0;
			Positions.Clear();
		}
		OnLoggedOut();
	}

	public virtual void FromAdmin(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public virtual void ToAdmin(QuickFix.Message message, SessionID sessionID)
	{
		if (message.Header.GetString(35) == "A")
		{
			message.SetField(new Password(password));
			message.SetField(new Username(login));
			message.SetField(new ResetSeqNumFlag(val: true));
		}
	}

	public virtual void FromApp(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public virtual void ToApp(QuickFix.Message message, SessionID sessionID)
	{
	}

	public virtual void Crack(QuickFix.Message message, SessionID sessionID)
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

	public virtual void OnRequestForPositionAck(RequestForPositionsAck ack, SessionID sessionID)
	{
		bool flag = false;
		lock (smbToQuote)
		{
			initialPositionsCounter = 0;
			Positions.Clear();
			initialPositionsCount = ack.TotalNumPosReports.Value;
			flag = (initialPositionsCount == 0 || !tradeSession) && lastLoggedSessionIdMD != null && (lastLoggedSessionIdTR != null || !tradeSession);
		}
		if (flag)
		{
			OnLoggedIn();
		}
	}

	public virtual void OnPositionReport(PositionReport pr, SessionID sessionID)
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

	public virtual void OnQuoteReceive(MarketDataSnapshotFullRefresh message, SessionID _)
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

	public virtual void OnExecutionReport(ExecutionReport ex, SessionID sessionID)
	{
		char c = ex.GetChar(39);
		ex.GetString(11);
		string pid = ex.Symbol.Value;
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (smbToQuote)
		{
			if (c == '2')
			{
				OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
				if (orderInformation == null)
				{
					orderInformation = new OrderInformation
					{
						Id = pid,
						Symbol = ex.Symbol.Value,
						Side = orderSide,
						OpenTime = DateTime.UtcNow
					};
					Positions.Add(orderInformation);
				}
				if (orderInformation.Side != orderSide)
				{
					Positions.Remove(orderInformation);
				}
				orderInformation.OpenPrice = ex.GetDecimal(6);
				orderInformation.Volume = ex.CumQty.Value;
				tradeResult = orderInformation;
				tradeResultReceived.Set();
			}
			if (c == '4' || c == '8')
			{
				OrderInformation orderInformation2 = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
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
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented"
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
