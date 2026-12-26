namespace Sam;

public interface ITradeVisualizerDiagnosticsSetters : ITradeVisualizerDebugData
{
	void SetValues(ITradeVisualizerDiagnosticsData _data);

	ITradeVisualizerDiagnosticsSetters Clone();

	void ConfigureDebug(TradeVisualizer visual);
}
