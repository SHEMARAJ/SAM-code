using System;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeCommandOpen(int slotNo, OrderReason reason, FillPolicy fill, OrderSide side, double price, double volume, DateTime time, string quoteId, bool forceMarketOrder, int gapPt = 0) : TradeCommand(time)
{
	public int SlotNo = slotNo;

	public OrderReason Reason = reason;

	public OrderSide CommandSide = side;

	public double CommandPrice = price;

	public double CommandVolume = volume;

	public int GapPt = gapPt;

	public TradeOrderInformation ResultOrder;

	public string ResultError;

	public FillPolicy FillPolicy = fill;

	public string QuoteId = quoteId;

	public bool ForceMarketOrder = forceMarketOrder;

	public DateTime FinishTime;

	public double SentPrice;

	public OrderType SentOrderType;

	public double? FastPrice { get; init; }
}
