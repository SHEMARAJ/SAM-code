using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7;
using Westernpips.WPF.Charts.Markets;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam.Models.Algo;

public class AlgoOneLegHiddenChartSetters
{
	public ChartGroup.InternalChart FastPriceChart;

	public ChartGroup.InternalChart[] SignalPriceCharts;

	public ChartGroup.InternalChart[] SlowPriceCharts;

	public ChartGroup.InternalChart FastSpreadChart;

	public ChartGroup.InternalChart SlowSpreadChart;

	public ChartGroup.InternalChart GapChart;

	public ChartGroup.InternalChart ProfitChart;

	public ChartGroup.InternalChart BalanceChart;

	public ChartGroup.InternalChart TicksDelayChart;

	public ChartGroup.InternalChart QueueSizeChart;

	public int TicksDelayFlow;

	public int QueueSizeFlow;

	public int FastBidFlow;

	public int FastAskFlow;

	public int FastSpreadFlow;

	public int FastSpreadAvFlow;

	public int[] ShiftedFastBidFlows;

	public int[] ShiftedFastAskFlows;

	public int[] SignalBidFlows;

	public int[] SignalAskFlows;

	public int[] SlowBidFlows;

	public int[] SlowAskFlows;

	public int[] SlowSpreadFlows;

	public int[] SlowSpreadAvFlows;

	public int[] GapBuyFlows;

	public int[] GapSellFlows;

	public int[] PositionsFlows;

	public int[] SignalsFlows;

	public int SessionsBalanceFlow;

	public int CombinationsBalanceFlow;

	public int SessionsEquityFlow;

	[SupportedOSPlatform("windows")]
	public void Add(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] orders, TradeSignal[] tradeSignals)
	{
		if (data != null && data.Length != 0)
		{
			FastPriceChart.AddDoubleTimeValuesTo(FastBidFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).FastBid, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			FastPriceChart.AddDoubleTimeValuesTo(FastAskFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).FastAsk, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).FastSpreadPt, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadAvFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).FastSpreadAvPt, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			if (SignalPriceCharts.Length != 0)
			{
				int i;
				for (i = 0; i < 2; i++)
				{
					SignalPriceCharts[i].AddDoubleTimeValuesTo(ShiftedFastBidFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).ShiftedFastBid[i], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
					SignalPriceCharts[i].AddDoubleTimeValuesTo(ShiftedFastAskFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).ShiftedFastAsk[i], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
					SignalPriceCharts[i].AddDoubleTimeValuesTo(SignalBidFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SignalBid[i], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
					SignalPriceCharts[i].AddDoubleTimeValuesTo(SignalAskFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SignalAsk[i], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				}
			}
			int i2;
			for (i2 = 0; i2 < 2; i2++)
			{
				if (SignalPriceCharts.Length == 0)
				{
					SlowPriceCharts[i2].AddDoubleTimeValuesTo(ShiftedFastBidFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).ShiftedFastBid[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
					SlowPriceCharts[i2].AddDoubleTimeValuesTo(ShiftedFastAskFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).ShiftedFastAsk[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				}
				SlowPriceCharts[i2].AddDoubleTimeValuesTo(SlowBidFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlowBid[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				SlowPriceCharts[i2].AddDoubleTimeValuesTo(SlowAskFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlowAsk[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlowSpreadPt[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadAvFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlowSpreadAvPt[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				GapChart.AddDoubleTimeValuesTo(GapBuyFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).GapBuyPt[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
				GapChart.AddDoubleTimeValuesTo(GapSellFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).GapSellPt[i2], (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			}
			TicksDelayChart.AddDoubleTimeValuesTo(TicksDelayFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).TicksDelayMs, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			QueueSizeChart.AddDoubleTimeValuesTo(QueueSizeFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).QueueSize, (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(CombinationsBalanceFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlotCombinationsBalancePt.Sum(), (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(SessionsEquityFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlotSessionBalancePt.Sum() + (x as AlgoOneLegHiddenDiagnostics).SlotFloatingProfitPt.Sum(), (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
			BalanceChart.AddDoubleTimeValuesTo(SessionsBalanceFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoOneLegHiddenDiagnostics).SlotSessionBalancePt.Sum(), (x as AlgoOneLegHiddenDiagnostics).CurrentTime)).ToArray());
		}
		if (orders != null && orders.Length != 0)
		{
			AddOrders(1);
			AddOrders(2);
		}
		if (tradeSignals != null && tradeSignals.Length != 0)
		{
			AddSignals(1);
			AddSignals(2);
		}
		void AddOrders(int connectorNo)
		{
			List<Position> list = new List<Position>();
			for (int j = 0; j < orders.Length; j++)
			{
				if (orders[j].ConnectorNo == connectorNo)
				{
					list.Add(new Position
					{
						EntryDate = orders[j].OpenTime,
						EntryPrice = orders[j].OpenPrice,
						ExitDate = orders[j].CloseTime,
						ExitPrice = orders[j].ClosePrice,
						PositionType = ((orders[j].Side != OrderSide.Buy) ? PositionType.Short : PositionType.Long),
						Profit = orders[j].ProfitPt,
						Volume = orders[j].Volume
					});
				}
			}
			if (list.Count > 0)
			{
				SlowPriceCharts[connectorNo - 1].AddPositionsTo(PositionsFlows[connectorNo - 1], list);
			}
		}
		void AddSignals(int connectorNo)
		{
			List<Circle> list = new List<Circle>();
			for (int j = 0; j < tradeSignals.Length; j++)
			{
				if (tradeSignals[j].ConnectorNo == connectorNo)
				{
					list.Add(new Circle
					{
						Date = tradeSignals[j].Time,
						Price = tradeSignals[j].Price,
						Fill = ((tradeSignals[j].Side == OrderSide.Buy) ? Colors.Green : Colors.Red)
					});
				}
			}
			if (list.Count > 0)
			{
				SlowPriceCharts[connectorNo - 1].AddCirclesTo(SignalsFlows[connectorNo - 1], list);
			}
		}
	}
}
