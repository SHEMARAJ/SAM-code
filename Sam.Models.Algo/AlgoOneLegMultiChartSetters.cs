using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7;
using Westernpips.WPF.Charts.Markets;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam.Models.Algo;

public class AlgoOneLegMultiChartSetters
{
	public ChartGroup.InternalChart FastPriceChart;

	public ChartGroup.InternalChart SlowPriceChart;

	public ChartGroup.InternalChart SignalPriceChart;

	public ChartGroup.InternalChart FastSpreadChart;

	public ChartGroup.InternalChart SlowSpreadChart;

	public ChartGroup.InternalChart GapChart;

	public ChartGroup.InternalChart ProfitChart;

	public ChartGroup.InternalChart TicksDelayChart;

	public ChartGroup.InternalChart QueueSizeChart;

	public int TicksDelayFlow;

	public int QueueSizeFlow;

	public int SlowBidFlow;

	public int SlowAskFlow;

	public int SignalBidFlow;

	public int SignalAskFlow;

	public int SlowSpreadFlow;

	public int SlowSpreadAvFlow;

	public int[] FastBidFlows;

	public int[] FastAskFlows;

	public int[] FastSpreadFlows;

	public int[] FastSpreadAvFlows;

	public int[] ShiftedFastBidFlows;

	public int[] ShiftedFastAskFlows;

	public int[] GapBuyFlows;

	public int[] GapSellFlows;

	public int ProfitFlow;

	public int EquityFlow;

	public int PositionsFlow;

	public int SignalsFlow;

	[SupportedOSPlatform("windows")]
	public void Add(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] orders, TradeSignal[] tradeSignals)
	{
		if (data != null && data.Length != 0)
		{
			SlowPriceChart.AddDoubleTimeValuesTo(SlowBidFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SlowBid, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			SlowPriceChart.AddDoubleTimeValuesTo(SlowAskFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SlowAsk, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			if (SignalPriceChart != null)
			{
				SignalPriceChart.AddDoubleTimeValuesTo(SignalBidFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SignalBid, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				SignalPriceChart.AddDoubleTimeValuesTo(SignalAskFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SignalAsk, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			}
			int i;
			for (i = 0; i < FastBidFlows.Length; i++)
			{
				FastPriceChart.AddDoubleTimeValuesTo(FastBidFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).FastBid[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				FastPriceChart.AddDoubleTimeValuesTo(FastAskFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).FastAsk[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				if (SignalPriceChart != null)
				{
					SignalPriceChart.AddDoubleTimeValuesTo(ShiftedFastBidFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).ShiftedFastBid[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
					SignalPriceChart.AddDoubleTimeValuesTo(ShiftedFastAskFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).ShiftedFastAsk[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				}
				else
				{
					SlowPriceChart.AddDoubleTimeValuesTo(ShiftedFastBidFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).ShiftedFastBid[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
					SlowPriceChart.AddDoubleTimeValuesTo(ShiftedFastAskFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).ShiftedFastAsk[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				}
				GapChart.AddDoubleTimeValuesTo(GapBuyFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).GapBuyPt[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				GapChart.AddDoubleTimeValuesTo(GapSellFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).GapSellPt[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).FastSpreadPt[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
				FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadAvFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).FastSpreadAvPt[i], (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			}
			TicksDelayChart.AddDoubleTimeValuesTo(TicksDelayFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).TicksDelayMs, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			QueueSizeChart.AddDoubleTimeValuesTo(QueueSizeFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).QueueSize, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(ProfitFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SessionProfitPt + (x as AlgoOneLegMultiDiagnostics).InitialBalancePt, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(EquityFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SessionProfitPt + (x as AlgoOneLegMultiDiagnostics).InitialBalancePt + (x as AlgoOneLegMultiDiagnostics).OrderProfitPt.Sum(), (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SlowSpreadPt, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
			SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadAvFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegMultiDiagnostics).SlowSpreadAvPt, (x as AlgoOneLegMultiDiagnostics).CurrentTime)).ToArray());
		}
		if (orders != null && orders.Length != 0)
		{
			Position[] array = new Position[orders.Length];
			for (int num = 0; num < orders.Length; num++)
			{
				array[num] = new Position
				{
					EntryDate = orders[num].OpenTime,
					EntryPrice = orders[num].OpenPrice,
					ExitDate = orders[num].CloseTime,
					ExitPrice = orders[num].ClosePrice,
					PositionType = ((orders[num].Side != OrderSide.Buy) ? PositionType.Short : PositionType.Long),
					Profit = orders[num].ProfitPt,
					Volume = orders[num].Volume
				};
			}
			SlowPriceChart.AddPositionsTo(PositionsFlow, array);
		}
		if (tradeSignals != null && tradeSignals.Length != 0)
		{
			Circle[] array2 = new Circle[tradeSignals.Length];
			for (int num2 = 0; num2 < tradeSignals.Length; num2++)
			{
				array2[num2] = new Circle
				{
					Date = tradeSignals[num2].Time,
					Price = tradeSignals[num2].Price,
					Fill = ((tradeSignals[num2].Side == OrderSide.Buy) ? Colors.Green : Colors.Red)
				};
			}
			SlowPriceChart.AddCirclesTo(SignalsFlow, array2);
		}
	}
}
