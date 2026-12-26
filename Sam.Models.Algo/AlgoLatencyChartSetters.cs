using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7;
using Westernpips.WPF.Charts.Markets;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam.Models.Algo;

public class AlgoLatencyChartSetters : ITradeVisualizerChartSetters
{
	public ChartGroup.InternalChart FastPriceChart;

	public ChartGroup.InternalChart FastSlowChart;

	public ChartGroup.InternalChart[] SignalPriceCharts;

	public ChartGroup.InternalChart[] SlowPriceCharts;

	public ChartGroup.InternalChart FastSpreadChart;

	public ChartGroup.InternalChart SlowSpreadChart;

	public ChartGroup.InternalChart OpenGapChart;

	public ChartGroup.InternalChart CloseGapChart;

	public ChartGroup.InternalChart OpenGapChartNorm;

	public ChartGroup.InternalChart CloseGapChartNorm;

	public ChartGroup.InternalChart DeviationChart;

	public ChartGroup.InternalChart MomentumChart;

	public ChartGroup.InternalChart VolatilityChart;

	public ChartGroup.InternalChart ProfitChart;

	public ChartGroup.InternalChart NormalizedProfitChart;

	public ChartGroup.InternalChart BalanceChart;

	public ChartGroup.InternalChart TicksDelayChart;

	public ChartGroup.InternalChart QueueSizeChart;

	public int TicksDelayFlow;

	public int QueueSizeFlow;

	public int[] FastBidFlows;

	public int[] FastAskFlows;

	public int[] FastSlowBidFlows;

	public int[] FastSlowAskFlows;

	public int[] FastSpreadFlows;

	public int[] FastSpreadAvFlows;

	public int[] FastBidDeviationFlows;

	public int[] FastAskDeviationFlows;

	public int[] FastBidMomentumFlows;

	public int[] FastAskMomentumFlows;

	public int[] FastVolatilityFlows;

	public int[][] ShiftedFastBidFlows;

	public int[][] ShiftedFastAskFlows;

	public int[][] ShiftedFastBidFastChartFlows;

	public int[][] ShiftedFastAskFastChartFlows;

	public int[] SlowBidFlows;

	public int[] SlowAskFlows;

	public int[] SlowBidFlows2;

	public int[] SlowAskFlows2;

	public int[] SlowBidDeviationFlows;

	public int[] SlowAskDeviationFlows;

	public int[] SlowBidMomentumFlows;

	public int[] SlowAskMomentumFlows;

	public int[] SlowVolatilityFlows;

	public int[] SignalBidFlows;

	public int[] SignalAskFlows;

	public int[] SignalBidDeviationFlows;

	public int[] SignalAskDeviationFlows;

	public int[] SignalBidMomentumFlows;

	public int[] SignalAskMomentumFlows;

	public int[] SignalVolatilityFlows;

	public int[] SlowSpreadFlows;

	public int[] SlowSpreadAvFlows;

	public int[][] OpenGapBuyFlows;

	public int[][] OpenGapSellFlows;

	public int[][] CloseGapBuyFlows;

	public int[][] CloseGapSellFlows;

	public int[][] OpenGapBuyNormFlows;

	public int[][] OpenGapSellNormFlows;

	public int[][] CloseGapBuyNormFlows;

	public int[][] CloseGapSellNormFlows;

	public int[][] OpenGapBuyFlowsAv;

	public int[][] OpenGapSellFlowsAv;

	public int[][] CloseGapBuyFlowsAv;

	public int[][] CloseGapSellFlowsAv;

	public int[][] OpenGapBuyNormFlowsAv;

	public int[][] OpenGapSellNormFlowsAv;

	public int[][] CloseGapBuyNormFlowsAv;

	public int[][] CloseGapSellNormFlowsAv;

	public int[] PositionsFlows;

	public int[] SignalsFlows;

	public int[] OppFlowsAtSlow;

	public int OppFlowAtProfit;

	public int SessionsBalanceFlow;

	public int OpportunitiesInitialBalanceFlow;

	public int SessionsEquityFlow;

	public int NormalizedProfitFlow;

	private static Color OpportunityFillPositive = Color.FromArgb(50, 100, byte.MaxValue, 0);

	private static Color OpportunityFillNegative = Color.FromArgb(50, byte.MaxValue, 0, 0);

	[SupportedOSPlatform("windows")]
	private void AddGaps(int i, int j, ITradeVisualizerDiagnosticsData[] data)
	{
		if (OpenGapChart != null)
		{
			OpenGapChart.AddDoubleTimeValuesTo(OpenGapBuyFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapBuyPt[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			OpenGapChart.AddDoubleTimeValuesTo(OpenGapSellFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapSellPt[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
		}
		if (CloseGapChart != null)
		{
			CloseGapChart.AddDoubleTimeValuesTo(CloseGapBuyFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapBuyPt[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChart.AddDoubleTimeValuesTo(CloseGapSellFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapSellPt[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChart.AddDoubleTimeValuesTo(CloseGapBuyFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapBuyPtAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChart.AddDoubleTimeValuesTo(CloseGapSellFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapSellPtAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
		}
		if (OpenGapChartNorm != null)
		{
			OpenGapChartNorm.AddDoubleTimeValuesTo(OpenGapBuyNormFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapBuyNorm[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			OpenGapChartNorm.AddDoubleTimeValuesTo(OpenGapSellNormFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapSellNorm[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			OpenGapChartNorm.AddDoubleTimeValuesTo(OpenGapBuyNormFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapBuyNormAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			OpenGapChartNorm.AddDoubleTimeValuesTo(OpenGapSellNormFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).OpenGapSellNormAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
		}
		if (CloseGapChartNorm != null)
		{
			CloseGapChartNorm.AddDoubleTimeValuesTo(CloseGapBuyNormFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapBuyNorm[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChartNorm.AddDoubleTimeValuesTo(CloseGapSellNormFlows[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapSellNorm[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChartNorm.AddDoubleTimeValuesTo(CloseGapBuyNormFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapBuyNormAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			CloseGapChartNorm.AddDoubleTimeValuesTo(CloseGapSellNormFlowsAv[j][i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).CloseGapSellNormAv[j][i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
		}
	}

	[SupportedOSPlatform("windows")]
	public void ShowChart(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] orders, TradeSignal[] tradeSignals, TradeOpportunityInformation[] opportunities)
	{
		if (data != null && data.Length != 0)
		{
			int i;
			for (i = 0; i < ShiftedFastAskFlows.Length; i++)
			{
				int j;
				for (j = 0; j < ShiftedFastBidFastChartFlows[i].Length; j++)
				{
					FastPriceChart.AddDoubleTimeValuesTo(ShiftedFastBidFastChartFlows[i][j], (from x in data
						select x as AlgoLatencyDiagnostics into ld
						where ld != null && ld.ShiftedFastBid != null && ld.ShiftedFastBid.Length > j && ld.ShiftedFastBid[j] != null && ld.ShiftedFastBid[j].Length > i && ld.ShiftedFastBid[j][i] != 0.0
						select new DoubleTimeValue(ld.ShiftedFastBid[j][i], ld.CurrentTime)).ToArray());
					FastPriceChart.AddDoubleTimeValuesTo(ShiftedFastAskFastChartFlows[i][j], (from x in data
						select x as AlgoLatencyDiagnostics into ld
						where ld != null && ld.ShiftedFastAsk != null && ld.ShiftedFastAsk.Length > j && ld.ShiftedFastAsk[j] != null && ld.ShiftedFastAsk[j].Length > i && ld.ShiftedFastAsk[j][i] != 0.0
						select new DoubleTimeValue(ld.ShiftedFastAsk[j][i], ld.CurrentTime)).ToArray());
				}
				if (FastSpreadChart != null)
				{
					FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastSpreadPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					FastSpreadChart.AddDoubleTimeValuesTo(FastSpreadAvFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastSpreadAvPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				if (DeviationChart != null)
				{
					DeviationChart.AddDoubleTimeValuesTo(FastBidDeviationFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastBidDeviationPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					DeviationChart.AddDoubleTimeValuesTo(FastAskDeviationFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastAskDeviationPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				if (MomentumChart != null)
				{
					MomentumChart.AddDoubleTimeValuesTo(FastBidMomentumFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastBidMomentumPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					MomentumChart.AddDoubleTimeValuesTo(FastAskMomentumFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastAskMomentumPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				VolatilityChart?.AddDoubleTimeValuesTo(FastVolatilityFlows[i], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).FastVolatilityPt[i], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			}
			int i2;
			for (i2 = 0; i2 < SignalPriceCharts.Length; i2++)
			{
				int j2;
				for (j2 = 0; j2 < ShiftedFastAskFlows.Length; j2++)
				{
					SignalPriceCharts[i2].AddDoubleTimeValuesTo(ShiftedFastBidFlows[j2][i2], (from x in data
						select x as AlgoLatencyDiagnostics into ld
						where ld != null && ld.ShiftedFastBid != null && ld.ShiftedFastBid.Length > j2 && ld.ShiftedFastBid[j2] != null && ld.ShiftedFastBid[j2].Length > i2
						select new DoubleTimeValue(ld.ShiftedFastBid[j2][i2], ld.CurrentTime)).ToArray());
					SignalPriceCharts[i2].AddDoubleTimeValuesTo(ShiftedFastAskFlows[j2][i2], (from x in data
						select x as AlgoLatencyDiagnostics into ld
						where ld != null && ld.ShiftedFastAsk != null && ld.ShiftedFastAsk.Length > j2 && ld.ShiftedFastAsk[j2] != null && ld.ShiftedFastAsk[j2].Length > i2
						select new DoubleTimeValue(ld.ShiftedFastAsk[j2][i2], ld.CurrentTime)).ToArray());
					AddGaps(i2, j2, data);
				}
				SignalPriceCharts[i2].AddDoubleTimeValuesTo(SignalBidFlows[i2], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld != null && ld.SignalBid != null && ld.SignalBid.Length > i2
					select new DoubleTimeValue(ld.SignalBid[i2], ld.CurrentTime)).ToArray());
				SignalPriceCharts[i2].AddDoubleTimeValuesTo(SignalAskFlows[i2], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld != null && ld.SignalAsk != null && ld.SignalAsk.Length > i2
					select new DoubleTimeValue(ld.SignalAsk[i2], ld.CurrentTime)).ToArray());
				if (DeviationChart != null)
				{
					DeviationChart.AddDoubleTimeValuesTo(SignalBidDeviationFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SignalBidDeviationPt[i2], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					DeviationChart.AddDoubleTimeValuesTo(SignalAskDeviationFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SignalAskDeviationPt[i2], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				if (MomentumChart != null)
				{
					MomentumChart.AddDoubleTimeValuesTo(SignalBidMomentumFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SignalBidMomentumPt[i2], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					MomentumChart.AddDoubleTimeValuesTo(SignalAskMomentumFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SignalAskMomentumPt[i2], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				VolatilityChart?.AddDoubleTimeValuesTo(SignalVolatilityFlows[i2], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SignalVolatilityPt[i2], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			}
			int i3;
			for (i3 = 0; i3 < SlowPriceCharts.Length; i3++)
			{
				if (SignalPriceCharts.Length == 0)
				{
					int j3;
					for (j3 = 0; j3 < ShiftedFastAskFlows.Length; j3++)
					{
						if (ShiftedFastBidFlows[j3][i3] != 0)
						{
							SlowPriceCharts[i3].AddDoubleTimeValuesTo(ShiftedFastBidFlows[j3][i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).ShiftedFastBid[j3][i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
						}
						if (ShiftedFastAskFlows[j3][i3] != 0)
						{
							SlowPriceCharts[i3].AddDoubleTimeValuesTo(ShiftedFastAskFlows[j3][i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).ShiftedFastAsk[j3][i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
						}
						AddGaps(i3, j3, data);
					}
				}
				SlowPriceCharts[i3].AddDoubleTimeValuesTo(SlowBidFlows[i3], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld.SlowBid[i3] != 0.0
					select new DoubleTimeValue(ld.SlowBid[i3], ld.CurrentTime)).ToArray());
				SlowPriceCharts[i3].AddDoubleTimeValuesTo(SlowAskFlows[i3], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld.SlowAsk[i3] != 0.0
					select new DoubleTimeValue(ld.SlowAsk[i3], ld.CurrentTime)).ToArray());
				FastSlowChart.AddDoubleTimeValuesTo(SlowBidFlows2[i3], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld.SlowBid[i3] != 0.0
					select new DoubleTimeValue(ld.SlowBid[i3], ld.CurrentTime)).ToArray());
				FastSlowChart.AddDoubleTimeValuesTo(SlowAskFlows2[i3], (from x in data
					select x as AlgoLatencyDiagnostics into ld
					where ld.SlowAsk[i3] != 0.0
					select new DoubleTimeValue(ld.SlowAsk[i3], ld.CurrentTime)).ToArray());
				if (SlowSpreadChart != null)
				{
					SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowSpreadPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					SlowSpreadChart.AddDoubleTimeValuesTo(SlowSpreadAvFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowSpreadAvPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				if (DeviationChart != null)
				{
					DeviationChart.AddDoubleTimeValuesTo(SlowBidDeviationFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowBidDeviationPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					DeviationChart.AddDoubleTimeValuesTo(SlowAskDeviationFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowAskDeviationPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				if (MomentumChart != null)
				{
					MomentumChart.AddDoubleTimeValuesTo(SlowBidMomentumFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowBidMomentumPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
					MomentumChart.AddDoubleTimeValuesTo(SlowAskMomentumFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowAskMomentumPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				}
				VolatilityChart?.AddDoubleTimeValuesTo(SlowVolatilityFlows[i3], data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlowVolatilityPt[i3], (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			}
			TicksDelayChart?.AddDoubleTimeValuesTo(TicksDelayFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).TicksDelayMs, (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			QueueSizeChart?.AddDoubleTimeValuesTo(QueueSizeFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).QueueSize, (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			if (ProfitChart != null)
			{
				ProfitChart.AddDoubleTimeValuesTo(OpportunitiesInitialBalanceFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlotOpportunityInitialBalancePt.Sum(), (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
				ProfitChart.AddDoubleTimeValuesTo(SessionsEquityFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlotSessionBalancePt.Sum() + (x as AlgoLatencyDiagnostics).SlotFloatingProfitPt.Sum(), (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			}
			NormalizedProfitChart?.AddDoubleTimeValuesTo(NormalizedProfitFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlotHiddenProfitNormalized.Sum(), (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
			BalanceChart?.AddDoubleTimeValuesTo(SessionsBalanceFlow, data.Select((ITradeVisualizerDiagnosticsData x) => new DoubleTimeValue((x as AlgoLatencyDiagnostics).SlotSessionBalancePt.Sum(), (x as AlgoLatencyDiagnostics).CurrentTime)).ToArray());
		}
		if (orders != null && orders.Length != 0)
		{
			AddOrders(20);
			if (SlowPriceCharts.Length >= 2)
			{
				AddOrders(21);
			}
		}
		if (tradeSignals != null && tradeSignals.Length != 0)
		{
			AddSignals(20);
			if (SlowPriceCharts.Length >= 2)
			{
				AddSignals(21);
			}
		}
		if (opportunities != null && opportunities.Length != 0)
		{
			List<VRect> list = new List<VRect>();
			for (int num = 0; num < opportunities.Length; num++)
			{
				list.Add(new VRect
				{
					BeginDate = opportunities[num].OpenTime,
					EndDate = opportunities[num].CloseTime,
					Fill = ((opportunities[num].ProfitPt >= 0) ? OpportunityFillPositive : OpportunityFillNegative)
				});
			}
			for (int num2 = 0; num2 < SlowPriceCharts.Length; num2++)
			{
				SlowPriceCharts[num2].AddVRectsTo(OppFlowsAtSlow[num2], list);
			}
			ProfitChart?.AddVRectsTo(OppFlowAtProfit, list);
		}
		void AddOrders(int connectorNo)
		{
			List<Position> list2 = new List<Position>();
			for (int k = 0; k < orders.Length; k++)
			{
				if (orders[k].ConnectorNo == connectorNo)
				{
					list2.Add(new Position
					{
						EntryDate = orders[k].OpenTime,
						EntryPrice = orders[k].OpenPrice,
						ExitDate = orders[k].CloseTime,
						ExitPrice = orders[k].ClosePrice,
						PositionType = ((orders[k].Side != OrderSide.Buy) ? PositionType.Short : PositionType.Long),
						Profit = orders[k].ProfitPt,
						Volume = orders[k].Volume
					});
				}
			}
			if (list2.Count > 0)
			{
				SlowPriceCharts[connectorNo - 20].AddPositionsTo(PositionsFlows[connectorNo - 20], list2);
			}
		}
		void AddSignals(int connectorNo)
		{
			List<Circle> list2 = new List<Circle>();
			for (int k = 0; k < tradeSignals.Length; k++)
			{
				Color fill = ((tradeSignals[k].Side == OrderSide.Buy) ? Colors.Green : Colors.Red);
				if (tradeSignals[k].ConnectorNo == connectorNo)
				{
					list2.Add(new Circle
					{
						Date = tradeSignals[k].Time,
						Price = tradeSignals[k].Price,
						Fill = fill
					});
				}
			}
			if (list2.Count > 0)
			{
				SlowPriceCharts[connectorNo - 20].AddCirclesTo(SignalsFlows[connectorNo - 20], list2);
			}
		}
	}
}
