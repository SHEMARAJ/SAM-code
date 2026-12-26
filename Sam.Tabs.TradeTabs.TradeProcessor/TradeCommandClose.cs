using System;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeCommandClose(TradeOrderInformation order, OrderReason reason, FillPolicy fill, double price, DateTime time, string quoteId, bool virtualOrder, bool forceMarketOrder, int gapPt = 0) : TradeCommand(time)
{
	public TradeOrderInformation CommandOrder = order;

	public int GapPt = gapPt;

	public OrderReason Reason = reason;

	public double CommandPrice = price;

	public TradeOrderInformation ResultOrder;

	public string ResultError;

	public FillPolicy FillPolicy = fill;

	public string QuoteId = quoteId;

	public bool Virtual = virtualOrder;

	public bool ForceMarketOrder = forceMarketOrder;

	public DateTime FinishTime;

	public double SentPrice;

	public OrderType SentOrderType;

	public bool SilentSkip;
}
