using System;
using System.Collections.Generic;
using System.Linq;
using QuickFix;
using QuickFix.FIX44;
using QuickFix.Fields;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class SaxoFixClient(string login_trade, string password_trade, string login, string password, string account, string config, bool tradeSession, bool useLogging) : FixClientBase("SAXO FIX", login, password, account, config, tradeSession, useLogging)
{
	private readonly Dictionary<string, string> QuoteIdToSymbol = new Dictionary<string, string>();

	private DateTime? sendingTime;

	private TimeSpan? tradeTimeDifference;

	public override void OnLogon(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.SessionQualifier == "QUOTE")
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

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void OnLogout(SessionID sessionID)
	{
		lock (smbToQuote)
		{
			if (sessionID.SessionQualifier == "QUOTE")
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
		lock (smbToQuote)
		{
			if (lastLoggedSessionIdMD != null && !smbToQuote.ContainsKey(id))
			{
				string text = GenerateClOrdId("S");
				TickEventArgs value = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id,
					SubscriptionId = text
				};
				smbToQuote.Add(id, value);
				QuoteIdToSymbol.TryAdd(text, id);
				MDReqID aMDReqID = new MDReqID(text);
				SubscriptionRequestType aSubscriptionRequestType = new SubscriptionRequestType('1');
				MarketDepth aMarketDepth = new MarketDepth(1);
				MarketDataRequest marketDataRequest = new MarketDataRequest(aMDReqID, aSubscriptionRequestType, aMarketDepth);
				marketDataRequest.NoRelatedSym = new NoRelatedSym(1);
				MarketDataRequest.NoRelatedSymGroup grp = new MarketDataRequest.NoRelatedSymGroup
				{
					Symbol = new Symbol(id)
				};
				marketDataRequest.AddGroup(grp);
				Session.SendToTarget(marketDataRequest, lastLoggedSessionIdMD);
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
		if (lastLoggedSessionIdTR == null)
		{
			return new OrderOpenResult
			{
				Error = "Trade session is null."
			};
		}
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("O")), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
			newOrderSingle.SetField(new Account(account + "INET"));
			newOrderSingle.SetField(new OnBehalfOfCompId(account));
			newOrderSingle.SetField(new EndClientIdentifier("'Manual'"));
			newOrderSingle.SetField(new OrderQty(request.Lot));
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
		if (lastLoggedSessionIdTR == null)
		{
			return new OrderCloseResult
			{
				Error = "Trade session is null."
			};
		}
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
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType('1'));
				newOrderSingle.SetField(new Account(account + "INET"));
				newOrderSingle.SetField(new OnBehalfOfCompId(account));
				newOrderSingle.SetField(new EndClientIdentifier("'Manual'"));
				newOrderSingle.SetField(new OrderQty(request.Volume));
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
		if (message is MassQuote)
		{
			OnMassQuoteReceive(message as MassQuote, sessionID);
		}
		else
		{
			base.Crack(message, sessionID);
		}
	}

	private void OnMassQuoteReceive(MassQuote message, SessionID _)
	{
		try
		{
			lock (smbToQuote)
			{
				try
				{
					string val = message.GetString(117);
					Session.SendToTarget(new MassQuoteAcknowledgement
					{
						QuoteID = new QuoteID(val)
					}, lastLoggedSessionIdMD);
				}
				catch
				{
				}
				TickEventArgs e = null;
				MassQuote.NoQuoteSetsGroup noQuoteSetsGroup = new MassQuote.NoQuoteSetsGroup();
				MassQuote.NoQuoteSetsGroup.NoQuoteEntriesGroup noQuoteEntriesGroup = new MassQuote.NoQuoteSetsGroup.NoQuoteEntriesGroup();
				int num = message.GetInt(296);
				for (int i = 1; i <= num; i++)
				{
					message.GetGroup(i, noQuoteSetsGroup);
					string key = noQuoteSetsGroup.GetString(302);
					if (!QuoteIdToSymbol.ContainsKey(key))
					{
						continue;
					}
					string key2 = QuoteIdToSymbol[key];
					if (!smbToQuote.ContainsKey(key2))
					{
						continue;
					}
					e = smbToQuote[key2];
					int num2 = noQuoteSetsGroup.GetInt(295);
					for (int j = 1; j <= num2; j++)
					{
						noQuoteSetsGroup.GetGroup(j, noQuoteEntriesGroup);
						try
						{
							e.Bid = noQuoteEntriesGroup.GetDecimal(188);
							e.Ask = noQuoteEntriesGroup.GetDecimal(190);
							OnTick(e);
						}
						catch
						{
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public override void ToAdmin(QuickFix.Message message, SessionID sessionID)
	{
		if (message.Header.GetString(35) == "A")
		{
			if (sessionID.SessionQualifier == "QUOTE")
			{
				message.SetField(new Username(login));
				message.SetField(new Password(password));
				message.SetField(new ResetSeqNumFlag(val: true));
			}
			else
			{
				message.SetField(new Username(login_trade));
				message.SetField(new Password(password_trade));
				sendingTime = message.Header.GetDateTime(52);
			}
		}
	}

	public override void FromAdmin(QuickFix.Message message, SessionID sessionID)
	{
		if (sessionID.SessionQualifier == "TRADE" && sendingTime.HasValue && !tradeTimeDifference.HasValue && message.Header.GetString(35) == "A")
		{
			DateTime dateTime = message.Header.GetDateTime(52);
			DateTime value = dateTime;
			DateTime? dateTime2 = sendingTime;
			tradeTimeDifference = value - dateTime2;
			TimeSpan ts = TimeSpan.FromMilliseconds(100L);
			tradeTimeDifference = tradeTimeDifference.Value.Subtract(ts);
		}
		Crack(message, sessionID);
	}

	public override void ToApp(QuickFix.Message message, SessionID sessionID)
	{
		if (sessionID.SessionQualifier == "TRADE" && tradeTimeDifference.HasValue)
		{
			DateTime val = message.Header.GetDateTime(52).Add(tradeTimeDifference.Value);
			message.Header.SetField(new SendingTime(val));
			message.SetField(new TransactTime(val));
		}
	}

	public new string GenerateClOrdId(string prefix)
	{
		uniqueOrderCounter++;
		if (uniqueOrderCounter >= 100)
		{
			uniqueOrderCounter = 0;
		}
		string text = ((uniqueOrderCounter > 9) ? "" : "0");
		return prefix + text + uniqueOrderCounter;
	}
}
