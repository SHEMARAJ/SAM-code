using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using QuickFix;
using QuickFix.FIX44;
using QuickFix.Fields;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using Westernpips.Private7;
using Sam.Connectors.Models;

namespace Sam.Connectors.Clients;

public class FortexFixClient(FortexFixConnectionModel model, string config) : ConnectorBase, IApplication
{
	private SocketInitiator initiator;

	private readonly Dictionary<string, TickEventArgs> smbToQuote = new Dictionary<string, TickEventArgs>();

	private SessionID lastLoggedSessionIdMD;

	private SessionID lastLoggedSessionIdTR;

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private string tradeError;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int uniqueOrderCounter;

	private readonly MarketDataSnapshotFullRefresh.NoMDEntriesGroup quotesGroup = new MarketDataSnapshotFullRefresh.NoMDEntriesGroup();

	private const string DefaultSecurityType = "FOR";

	private const string SecurityTypesPath = ".cfg/.dict/fortexfix-securitytypes.xml";

	private static readonly Dictionary<string, string> symbolToSecurityType = LoadSecurityTypes();

	public override bool ValidateConfig(out string erorrMessage)
	{
		if (string.IsNullOrWhiteSpace(model.Account))
		{
			erorrMessage = "Account is required";
			return false;
		}
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "FORTEX FIX " + model.Login;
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
			if (lastLoggedSessionIdMD != null && !smbToQuote.ContainsKey(symbol))
			{
				TickEventArgs e = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId()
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
			if (sessionID.SenderCompID.EndsWith("_QS"))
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
			if (sessionID.SenderCompID.EndsWith("_QS"))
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
			if (sessionID.SenderCompID.EndsWith("_QS"))
			{
				message.SetField(new Password(model.Password));
				message.SetField(new Username(model.Login));
			}
			else
			{
				message.SetField(new Password(model.PasswordTrade));
				message.SetField(new Username(model.LoginTrade));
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
		else if (message is Reject)
		{
			OnLogError(ViewId() + " Reject " + message.ToString().Replace('\u0001', '|'), DateTime.UtcNow);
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

	private static decimal GetDecimalOrZero(QuickFix.Message message, int tag)
	{
		if (!message.IsSetField(tag))
		{
			return 0m;
		}
		return message.GetDecimal(tag);
	}

	private void OnExecutionReport(ExecutionReport ex, SessionID _)
	{
		try
		{
			OnLogInfo(ViewId() + " ExecutionReport " + ex.ToString().Replace('\u0001', '|'), DateTime.UtcNow);
			if (!ex.IsSetField(39))
			{
				return;
			}
			char c = ex.GetChar(39);
			string symbol = (ex.IsSetField(55) ? ex.GetString(55) : string.Empty);
			OrderSide orderSide = (((ex.IsSetField(54) ? ex.GetChar(54) : '1') != '1') ? OrderSide.Sell : OrderSide.Buy);
			decimal decimalOrZero = GetDecimalOrZero(ex, 6);
			if (decimalOrZero == 0m)
			{
				decimalOrZero = GetDecimalOrZero(ex, 31);
			}
			decimal decimalOrZero2 = GetDecimalOrZero(ex, 14);
			if (decimalOrZero2 == 0m)
			{
				decimalOrZero2 = GetDecimalOrZero(ex, 32);
			}
			if (decimalOrZero2 == 0m)
			{
				decimalOrZero2 = GetDecimalOrZero(ex, 38);
			}
			lock (smbToQuote)
			{
				string symbol2 = (smbToQuote.TryGetValue(symbol, out var value) ? value.Symbol : symbol);
				bool flag = false;
				if ((c == '2' || c == '4') && decimalOrZero2 > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == symbol);
					if (orderInformation == null)
					{
						orderInformation = new OrderInformation
						{
							Id = symbol,
							Symbol = symbol2,
							Side = orderSide,
							OpenTime = DateTime.UtcNow
						};
						Positions.Add(orderInformation);
					}
					orderInformation.OpenPrice = decimalOrZero;
					if (orderInformation.Side != orderSide)
					{
						orderInformation.Volume -= decimalOrZero2;
						if (orderInformation.Volume <= 0m)
						{
							Positions.Remove(orderInformation);
						}
					}
					else
					{
						orderInformation.Volume = decimalOrZero2;
					}
					flag = true;
					tradeResult = orderInformation;
					tradeResultReceived.Set();
				}
				if ((c == '4' || c == '8') && !flag)
				{
					tradeResult = null;
					tradeError = (ex.IsSetField(58) ? ex.GetString(58) : "Rejected");
					tradeResultReceived.Set();
				}
				if (c == 'C' && !flag)
				{
					tradeResult = null;
					tradeError = (ex.IsSetField(58) ? ex.GetString(58) : "Expired");
					tradeResultReceived.Set();
				}
			}
		}
		catch (Exception ex2)
		{
			OnLogError(ViewId() + " " + ex2.Message);
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (smbToQuote)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	private static Dictionary<string, string> LoadSecurityTypes()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (!File.Exists(".cfg/.dict/fortexfix-securitytypes.xml"))
			{
				return dictionary;
			}
			foreach (XElement item in XDocument.Load(".cfg/.dict/fortexfix-securitytypes.xml").Root?.Elements("symbol") ?? Array.Empty<XElement>())
			{
				string text = ((string?)item.Attribute("name"))?.Trim();
				string value = ((string?)item.Attribute("type"))?.Trim().ToUpperInvariant();
				if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(value))
				{
					dictionary[text] = value;
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static string GetMarket(string symbol)
	{
		if (!string.IsNullOrEmpty(symbol) && symbolToSecurityType.TryGetValue(symbol, out var value))
		{
			return value;
		}
		return "FOR";
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId()), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
			newOrderSingle.SetField(new Account(model.Account ?? string.Empty));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			newOrderSingle.SetField(new TimeInForce('1'));
			newOrderSingle.SetField(new SecurityType(GetMarket(request.Symbol)));
			tradeResult = null;
			tradeError = null;
			tradeResultReceived.Reset();
			try
			{
				Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
				int num = 30000;
				while (!tradeResultReceived.WaitOne(250) && !request.CancelToken.WaitOne(0) && IsLoggedIn())
				{
					num -= 250;
					if (num < 0)
					{
						break;
					}
				}
				if (tradeResultReceived.WaitOne(0))
				{
					if (tradeResult != null)
					{
						return new OrderOpenResult
						{
							Id = tradeResult.Id,
							ExecutionTime = DateTime.UtcNow - utcNow,
							OpenPrice = tradeResult.OpenPrice
						};
					}
					return new OrderOpenResult
					{
						Error = (string.IsNullOrEmpty(tradeError) ? "Rejected" : tradeError)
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
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId()), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
				newOrderSingle.SetField(new Account(model.Account ?? string.Empty));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				newOrderSingle.SetField(new TimeInForce('1'));
				newOrderSingle.SetField(new SecurityType(GetMarket(request.Symbol)));
				tradeResult = null;
				tradeError = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					int num = 30000;
					while (!tradeResultReceived.WaitOne(250) && IsLoggedIn())
					{
						num -= 250;
						if (num < 0 || request.CancelToken.WaitOne(0))
						{
							break;
						}
					}
					if (tradeResultReceived.WaitOne(0))
					{
						if (tradeResult != null)
						{
							return new OrderCloseResult
							{
								ClosePrice = tradeResult.OpenPrice,
								ExecutionTime = DateTime.UtcNow - utcNow
							};
						}
						return new OrderCloseResult
						{
							Error = (string.IsNullOrEmpty(tradeError) ? "Rejected" : tradeError)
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
