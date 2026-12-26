using System;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public sealed class TradeCommandOpenRequest
{
	public required int SlotNo { get; init; }

	public required OrderReason Reason { get; init; }

	public required FillPolicy Fill { get; init; }

	public required OrderSide Side { get; init; }

	public required double Volume { get; init; }

	public required DateTime CurrentTime { get; init; }

	public required bool ForceMarketOrder { get; init; }

	public required string QuoteId { get; init; }

	public int GapPt { get; init; }

	public double? FastPrice { get; init; }
}
