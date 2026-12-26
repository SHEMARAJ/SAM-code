using System;
using System.Collections.Generic;
using System.Linq;
using QuickFix;
using QuickFix.FIX44;
using QuickFix.Fields;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class ExanteFixClient(string login, string password, string account, string config, bool tradeSession, bool useLogging) : FixClientBase("EXANTE FIX", login, password, account, config, tradeSession, useLogging)
{
	private string Symbol;

	private string SecurityExchange;

	private readonly Dictionary<string, string> ExanteSymbol = new Dictionary<string, string>();

	private readonly Dictionary<string, string> SecurityID = new Dictionary<string, string>();

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void OnLogon(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.TargetCompID.Contains("FEED"))
			{
				lastLoggedSessionIdMD = sessionID;
			}
			else
			{
				lastLoggedSessionIdTR = sessionID;
			}
		}
		base.OnLogon(sessionID);
	}

	public override void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.TargetCompID.Contains("FEED"))
			{
				lastLoggedSessionIdMD = null;
			}
			else
			{
				lastLoggedSessionIdTR = null;
			}
		}
		base.OnLogout(sessionID);
	}

	public override void Subscribe(string symbol, string id)
	{
		try
		{
			string[] array = id.Split('.');
			Symbol = array[1];
			SecurityExchange = array[0];
			ExanteSymbol.TryAdd(symbol, Symbol);
		}
		catch
		{
			OnLogError(ViewId() + " invalid SymbolId");
			return;
		}
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD == null || lastLoggedSessionIdTR == null || smbToQuote.ContainsKey(Symbol))
			{
				return;
			}
			try
			{
				TickEventArgs value = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = GenerateClOrdId("S")
				};
				smbToQuote[Symbol] = value;
				SecurityListRequest securityListRequest = new SecurityListRequest
				{
					SecurityReqID = new SecurityReqID(DateTime.UtcNow.ToString("HHmmssfff")),
					SecurityListRequestType = new SecurityListRequestType(0),
					Symbol = new Symbol(Symbol)
				};
				if (securityListRequest != null)
				{
					Session.SendToTarget(securityListRequest, lastLoggedSessionIdTR);
				}
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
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

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string text = ExanteSymbol[request.Symbol];
		lock (tradeLock)
		{
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("O")), new Symbol(text), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			char val = '4';
			if (request.Fill == FillPolicy.IOC)
			{
				val = '3';
			}
			newOrderSingle.SetField(new TimeInForce(val));
			newOrderSingle.SetField(new NoPartyIDs(1));
			NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
			noPartyIDsGroup.SetField(new PartyID(login));
			noPartyIDsGroup.SetField(new PartyIDSource('D'));
			noPartyIDsGroup.SetField(new PartyRole(3));
			newOrderSingle.AddGroup(noPartyIDsGroup);
			newOrderSingle.SetField(new SecurityID(SecurityID[text]));
			newOrderSingle.SetField(new SecurityIDSource("111"));
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
				while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
				{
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

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		string text = (ExanteSymbol.TryGetValue(request.Symbol, out var value) ? value : request.Symbol);
		lock (tradeLock)
		{
			OrderInformation orderInformation = null;
			lock (smbToQuote)
			{
				orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
			}
			if (orderInformation != null)
			{
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(text), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				char val = '4';
				if (request.Fill == FillPolicy.IOC)
				{
					val = '3';
				}
				newOrderSingle.SetField(new TimeInForce(val));
				newOrderSingle.SetField(new NoPartyIDs(1));
				newOrderSingle.SetField(new PositionEffect('C'));
				NewOrderSingle.NoPartyIDsGroup noPartyIDsGroup = new NewOrderSingle.NoPartyIDsGroup();
				noPartyIDsGroup.SetField(new PartyID(login));
				noPartyIDsGroup.SetField(new PartyIDSource('D'));
				noPartyIDsGroup.SetField(new PartyRole(3));
				newOrderSingle.AddGroup(noPartyIDsGroup);
				if (orderInformation.Track > 0)
				{
					newOrderSingle.SetField(new IntField(5003, orderInformation.Track));
				}
				newOrderSingle.SetField(new SecurityID(SecurityID[text]));
				newOrderSingle.SetField(new SecurityIDSource("111"));
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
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

	public override void GetPositionsRequest()
	{
		initialPositionsCount = 0;
		initialPositionsCounter = 0;
		Positions.Clear();
		OnLoggedIn();
	}

	public override void Crack(QuickFix.Message message, SessionID sessionID)
	{
		if (message is SecurityList)
		{
			OnMessage(message as SecurityList, sessionID);
		}
		else
		{
			base.Crack(message, sessionID);
		}
	}

	public void OnMessage(SecurityList msg, SessionID _)
	{
		if (msg.SecurityRequestResult.Value != 0)
		{
			Dictionary<int, string> dictionary = new Dictionary<int, string>
			{
				{ 1, "Invalid or unsupported request" },
				{ 2, "No instruments found that match selection criteria" },
				{ 3, "Not authorized to retrieve instrument data" },
				{ 4, "Instrument data temporarily unavailable" },
				{ 5, "Request for instrument data not supported" }
			};
			if (msg.SecurityRequestResult.Value > 5)
			{
				msg.SecurityRequestResult.Value = 5;
			}
			OnLogError(ViewId() + " " + dictionary[msg.SecurityRequestResult.Value]);
			return;
		}
		int value = msg.TotNoRelatedSym.Value;
		SecurityList.NoRelatedSymGroup noRelatedSymGroup = new SecurityList.NoRelatedSymGroup();
		string text = "";
		string text2 = "";
		string val = "";
		int num = 0;
		for (int i = 1; i <= value; i++)
		{
			msg.GetGroup(i, noRelatedSymGroup);
			if (!(noRelatedSymGroup.SecurityExchange.Value == SecurityExchange) && value != 1)
			{
				continue;
			}
			try
			{
				int num2 = int.Parse(noRelatedSymGroup.GetString(200));
				if (num2 > num)
				{
					text = noRelatedSymGroup.GetString(55);
					text2 = noRelatedSymGroup.GetString(48);
					val = noRelatedSymGroup.GetString(22);
					num = num2;
				}
			}
			catch
			{
				text = noRelatedSymGroup.GetString(55);
				text2 = noRelatedSymGroup.GetString(48);
				val = noRelatedSymGroup.GetString(22);
				break;
			}
		}
		if (text != "")
		{
			if (text == "FDXM")
			{
				text2 = "FDXM.EUREX.H2018";
			}
			SecurityID.TryAdd(text, text2);
			MarketDataRequest marketDataRequest = new MarketDataRequest
			{
				MDUpdateType = new MDUpdateType(0),
				NoRelatedSym = new NoRelatedSym(1)
			};
			MarketDataRequest.NoMDEntryTypesGroup noMDEntryTypesGroup = new MarketDataRequest.NoMDEntryTypesGroup();
			noMDEntryTypesGroup.Set(new MDEntryType('0'));
			marketDataRequest.AddGroup(noMDEntryTypesGroup);
			noMDEntryTypesGroup.Set(new MDEntryType('1'));
			marketDataRequest.AddGroup(noMDEntryTypesGroup);
			MarketDataRequest.NoRelatedSymGroup grp = new MarketDataRequest.NoRelatedSymGroup
			{
				Symbol = new Symbol(text),
				SecurityID = new SecurityID(text2),
				SecurityIDSource = new SecurityIDSource(val)
			};
			marketDataRequest.AddGroup(grp);
			Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
		}
	}
}
