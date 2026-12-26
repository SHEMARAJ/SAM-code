using System;
using Westernpips.Private7;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam;

public class TradeVisualizerOrder(TradeOrderInformation source, int digits, string symbol, int commissionPt)
{
	public int ConnectorNo { get; set; } = source.ConnectorNo;

	public int SlotNo { get; set; } = source.SlotNo;

	public string Symbol { get; set; } = symbol;

	public string Side { get; set; } = source.Side.ToString();

	public TradeVisualizerNormalizedDouble Volume { get; set; } = new TradeVisualizerNormalizedDouble(source.Volume, "G8");

	public TradeVisualizerNormalizedDouble OpenPrice { get; set; } = new TradeVisualizerNormalizedDouble(source.OpenPrice, $"F{digits}");

	public OrderReason OpenReason { get; set; } = source.OpenReason;

	public DateTime OpenTime { get; set; } = source.OpenTime;

	public int OpenExecutionTimeMs { get; set; } = source.OpenExecutionTimeMs;

	public int OpenSlippagePt { get; set; } = source.OpenSlippagePt;

	public int OpenGapPt { get; set; } = source.OpenGapPt;

	public TradeVisualizerNormalizedDouble ClosePrice { get; set; } = new TradeVisualizerNormalizedDouble(source.ClosePrice, $"F{digits}");

	public DateTime CloseTime { get; set; } = source.CloseTime;

	public int CloseExecutionTimeMs { get; set; } = source.CloseExecutionTimeMs;

	public int CloseSlippagePt { get; set; } = source.CloseSlippagePt;

	public int CloseGapPt { get; set; } = source.CloseGapPt;

	public OrderReason CloseReason { get; set; } = source.CloseReason;

	public int ProfitPt { get; set; } = source.ProfitPt;

	public double ProfitPtNormalized { get; set; } = source.ProfitPtNormalized;

	public int CommissionPt { get; set; } = commissionPt;
}
