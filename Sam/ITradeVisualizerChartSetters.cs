using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam;

public interface ITradeVisualizerChartSetters
{
	void ShowChart(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] liveOrders, TradeSignal[] tradeSignals, TradeOpportunityInformation[] opportunities);
}
