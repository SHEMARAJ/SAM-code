using System;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam;

public class TradeVisualizerOpportunity(TradeOpportunityInformation source)
{
	public int SlotNo { get; set; } = source.SlotNo;

	public string Side { get; set; } = source.Side.ToString();

	public DateTime OpenTime { get; set; } = source.OpenTime;

	public int OpenExecutionTimeMs { get; set; } = source.OpenExecutionTimeMs;

	public int OpenSlippagePt { get; set; } = source.OpenSlippagePt;

	public DateTime CloseTime { get; set; } = source.CloseTime;

	public int CloseExecutionTimeMs { get; set; } = source.CloseExecutionTimeMs;

	public int CloseSlippagePt { get; set; } = source.CloseSlippagePt;

	public string CloseReason { get; set; } = source.CloseReason;

	public int ProfitPt { get; set; } = source.ProfitPt;
}
