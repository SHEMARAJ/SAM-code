using System.Collections.Generic;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam;

public interface ITradeVisualizerListener
{
	void SaveTraceInfo(string pathname);

	void OnStop();

	byte[] PrepareDiagnosticsToTrace(ITradeVisualizerDiagnosticsData data);

	ITradeVisualizerDiagnosticsData GetDiagnosticsFromTrace(byte[] chunk);

	void ShowDiagnostics(ITradeVisualizerDiagnosticsData data);

	void ShowChart(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] liveOrders, TradeSignal[] tradeSignals, TradeOpportunityInformation[] opportunities);

	ITradeVisualizerDebugData[] GetDebug(List<ITradeVisualizerDiagnosticsData> data);
}
