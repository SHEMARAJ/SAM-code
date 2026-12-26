using System;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Westernpips.WPF.Charts.Markets;
using Sam.Controls;
using Yummy.Utils;

namespace Sam.Models.Algo;

public class AlgoLatencyDiagnostics : AlgoLatencyDiagnosticsBase, ITradeVisualizerDiagnosticsData
{
	public AlgoLatencyDiagnostics()
	{
	}

	public AlgoLatencyDiagnostics(int slotsCount, int fastCount, int signalCount, int slowCount)
		: base(slotsCount, fastCount, signalCount, slowCount)
	{
	}

	public AlgoLatencyDiagnostics Clone()
	{
		AlgoLatencyDiagnostics algoLatencyDiagnostics = new AlgoLatencyDiagnostics(SlotOrderVolume1.Length, FastAsk.Length, SignalAsk.Length, SlowAsk.Length);
		AlgoLatencyDiagnosticsBase.Clone(this, algoLatencyDiagnostics);
		return algoLatencyDiagnostics;
	}

	public bool CopyTo(ITradeVisualizerDiagnosticsData destination)
	{
		if (destination is AlgoLatencyDiagnostics destination2)
		{
			AlgoLatencyDiagnosticsBase.Clone(this, destination2);
			return true;
		}
		return false;
	}

	public static void Push(AlgoLatencyDiagnosticsBase d, VEncoder vencoder)
	{
		vencoder.Add(1000);
		vencoder.Add((int)d.Type);
		vencoder.Add(d.ConnectorNo);
		vencoder.Add(d.CurrentTime.Ticks);
		vencoder.Add(d.QueueSize);
		vencoder.Add(d.TicksDelayMs);
		vencoder.Add(d.SessionProfitPt);
		vencoder.Add(d.InitialBalancePt);
		vencoder.Add(d.CurrentEquityPt);
		vencoder.Add(d.MaximumDrawdownPt);
		vencoder.Add(d.DrawdownThresholdPt);
		vencoder.Add(d.LiveEquity1);
		vencoder.Add(d.LiveEquity2);
		vencoder.Add(d.Opportunities1);
		vencoder.Add(d.Opportunities2);
		vencoder.Add(d.Toxic1);
		vencoder.Add(d.Toxic2);
		vencoder.Add(d.Positions1);
		vencoder.Add(d.Positions2);
		for (int i = 0; i < d.FastAsk.Length; i++)
		{
			vencoder.Add(d.FastBid[i]);
			vencoder.Add(d.FastAsk[i]);
			vencoder.Add(d.FastSpreadPt[i]);
			vencoder.Add(d.FastSpreadAvPt[i]);
			vencoder.Add(d.FastTime[i].Ticks);
			vencoder.Add(d.FastBidDeviationPt[i]);
			vencoder.Add(d.FastAskDeviationPt[i]);
			vencoder.Add(d.FastBidMomentumPt[i]);
			vencoder.Add(d.FastAskMomentumPt[i]);
			vencoder.Add(d.FastVolatilityPt[i]);
		}
		for (int j = 0; j < d.SignalAsk.Length; j++)
		{
			vencoder.Add(d.SignalBid[j]);
			vencoder.Add(d.SignalAsk[j]);
			vencoder.Add(d.SignalSpreadPt[j]);
			vencoder.Add(d.SignalSpreadAvPt[j]);
			vencoder.Add(d.SignalTime[j].Ticks);
			vencoder.Add(d.SignalBidDeviationPt[j]);
			vencoder.Add(d.SignalAskDeviationPt[j]);
			vencoder.Add(d.SignalBidMomentumPt[j]);
			vencoder.Add(d.SignalAskMomentumPt[j]);
			vencoder.Add(d.SignalVolatilityPt[j]);
		}
		for (int k = 0; k < d.SlowAsk.Length; k++)
		{
			vencoder.Add(d.SlowBid[k]);
			vencoder.Add(d.SlowAsk[k]);
			vencoder.Add(d.SlowSpreadPt[k]);
			vencoder.Add(d.SlowSpreadAvPt[k]);
			vencoder.Add(d.SlowTime[k].Ticks);
			vencoder.Add(d.SlowBidDeviationPt[k]);
			vencoder.Add(d.SlowAskDeviationPt[k]);
			vencoder.Add(d.SlowBidMomentumPt[k]);
			vencoder.Add(d.SlowAskMomentumPt[k]);
			vencoder.Add(d.SlowVolatilityPt[k]);
		}
		for (int l = 0; l < d.ShiftedFastAsk.Length; l++)
		{
			for (int m = 0; m < d.ShiftedFastAsk[l].Length; m++)
			{
				vencoder.Add(d.ShiftedFastBid[l][m]);
				vencoder.Add(d.ShiftedFastAsk[l][m]);
				vencoder.Add(d.OpenGapBuyPt[l][m]);
				vencoder.Add(d.OpenGapSellPt[l][m]);
				vencoder.Add(d.CloseGapBuyPt[l][m]);
				vencoder.Add(d.CloseGapSellPt[l][m]);
				vencoder.Add(d.OpenGapBuyNorm[l][m]);
				vencoder.Add(d.OpenGapSellNorm[l][m]);
				vencoder.Add(d.CloseGapBuyNorm[l][m]);
				vencoder.Add(d.CloseGapSellNorm[l][m]);
				vencoder.Add(d.OpenGapBuyPtAv[l][m]);
				vencoder.Add(d.OpenGapSellPtAv[l][m]);
				vencoder.Add(d.CloseGapBuyPtAv[l][m]);
				vencoder.Add(d.CloseGapSellPtAv[l][m]);
				vencoder.Add(d.OpenGapBuyNormAv[l][m]);
				vencoder.Add(d.OpenGapSellNormAv[l][m]);
				vencoder.Add(d.CloseGapBuyNormAv[l][m]);
				vencoder.Add(d.CloseGapSellNormAv[l][m]);
			}
		}
		for (int n = 0; n < d.SlotSessionBalancePt.Length; n++)
		{
			vencoder.Add(d.SlotSessionBalancePt[n]);
			vencoder.Add(d.SlotOpportunityInitialBalancePt[n]);
			vencoder.Add(d.SlotFloatingProfitPt[n]);
			vencoder.Add(d.SlotHiddenProfitPt[n]);
			vencoder.Add(d.SlotHiddenProfitNormalized[n]);
			vencoder.Add(d.SlotOrderVolume1[n]);
			vencoder.Add(d.SlotOrderVolume2[n]);
			vencoder.Add((int)d.SlotMode[n]);
			vencoder.Add((int)d.SlotSignalBroker[n]);
			vencoder.Add(d.SlotNextVolume1[n]);
			vencoder.Add(d.SlotNextVolume2[n]);
			vencoder.Add(d.SlotKeepHedgeOpenedCounter[n]);
		}
	}

	public void Push(VEncoder vencoder)
	{
		Push(this, vencoder);
	}

	public static bool Pop(AlgoLatencyDiagnosticsBase d, VDecoder decoder)
	{
		decoder.ReadInt();
		d.Type = (DiagnosticsType)decoder.ReadInt();
		d.ConnectorNo = decoder.ReadInt();
		d.CurrentTime = new DateTime(decoder.ReadInt64());
		d.QueueSize = decoder.ReadInt();
		d.TicksDelayMs = decoder.ReadDouble();
		d.SessionProfitPt = decoder.ReadInt();
		d.InitialBalancePt = decoder.ReadInt();
		d.CurrentEquityPt = decoder.ReadInt();
		d.MaximumDrawdownPt = decoder.ReadInt();
		d.DrawdownThresholdPt = decoder.ReadInt();
		d.LiveEquity1 = decoder.ReadDouble();
		d.LiveEquity2 = decoder.ReadDouble();
		d.Opportunities1 = decoder.ReadInt();
		d.Opportunities2 = decoder.ReadInt();
		d.Toxic1 = decoder.ReadInt();
		d.Toxic2 = decoder.ReadInt();
		d.Positions1 = decoder.ReadInt();
		d.Positions2 = decoder.ReadInt();
		for (int i = 0; i < d.FastAsk.Length; i++)
		{
			d.FastBid[i] = decoder.ReadDouble();
			d.FastAsk[i] = decoder.ReadDouble();
			d.FastSpreadPt[i] = decoder.ReadInt();
			d.FastSpreadAvPt[i] = decoder.ReadInt();
			d.FastTime[i] = new DateTime(decoder.ReadInt64());
			d.FastPingMs[i] = decoder.ReadString();
			d.FastBidDeviationPt[i] = decoder.ReadDouble();
			d.FastAskDeviationPt[i] = decoder.ReadDouble();
			d.FastBidMomentumPt[i] = decoder.ReadDouble();
			d.FastAskMomentumPt[i] = decoder.ReadDouble();
			d.FastVolatilityPt[i] = decoder.ReadDouble();
		}
		for (int j = 0; j < d.SignalAsk.Length; j++)
		{
			d.SignalBid[j] = decoder.ReadDouble();
			d.SignalAsk[j] = decoder.ReadDouble();
			d.SignalSpreadPt[j] = decoder.ReadInt();
			d.SignalSpreadAvPt[j] = decoder.ReadInt();
			d.SignalTime[j] = new DateTime(decoder.ReadInt64());
			d.SignalBidDeviationPt[j] = decoder.ReadDouble();
			d.SignalAskDeviationPt[j] = decoder.ReadDouble();
			d.SignalBidMomentumPt[j] = decoder.ReadDouble();
			d.SignalAskMomentumPt[j] = decoder.ReadDouble();
			d.SignalVolatilityPt[j] = decoder.ReadDouble();
		}
		for (int k = 0; k < d.SlowAsk.Length; k++)
		{
			d.SlowBid[k] = decoder.ReadDouble();
			d.SlowAsk[k] = decoder.ReadDouble();
			d.SlowSpreadPt[k] = decoder.ReadInt();
			d.SlowSpreadAvPt[k] = decoder.ReadInt();
			d.SlowTime[k] = new DateTime(decoder.ReadInt64());
			d.SlowBidDeviationPt[k] = decoder.ReadDouble();
			d.SlowAskDeviationPt[k] = decoder.ReadDouble();
			d.SlowBidMomentumPt[k] = decoder.ReadDouble();
			d.SlowAskMomentumPt[k] = decoder.ReadDouble();
			d.SlowVolatilityPt[k] = decoder.ReadDouble();
		}
		for (int l = 0; l < d.ShiftedFastAsk.Length; l++)
		{
			for (int m = 0; m < d.ShiftedFastAsk[l].Length; m++)
			{
				d.ShiftedFastBid[l][m] = decoder.ReadDouble();
				d.ShiftedFastAsk[l][m] = decoder.ReadDouble();
				d.OpenGapBuyPt[l][m] = decoder.ReadDouble();
				d.OpenGapSellPt[l][m] = decoder.ReadDouble();
				d.CloseGapBuyPt[l][m] = decoder.ReadDouble();
				d.CloseGapSellPt[l][m] = decoder.ReadDouble();
				d.OpenGapBuyNorm[l][m] = decoder.ReadDouble();
				d.OpenGapSellNorm[l][m] = decoder.ReadDouble();
				d.CloseGapBuyNorm[l][m] = decoder.ReadDouble();
				d.CloseGapSellNorm[l][m] = decoder.ReadDouble();
				d.OpenGapBuyPtAv[l][m] = decoder.ReadDouble();
				d.OpenGapSellPtAv[l][m] = decoder.ReadDouble();
				d.CloseGapBuyPtAv[l][m] = decoder.ReadDouble();
				d.CloseGapSellPtAv[l][m] = decoder.ReadDouble();
				d.OpenGapBuyNormAv[l][m] = decoder.ReadDouble();
				d.OpenGapSellNormAv[l][m] = decoder.ReadDouble();
				d.CloseGapBuyNormAv[l][m] = decoder.ReadDouble();
				d.CloseGapSellNormAv[l][m] = decoder.ReadDouble();
			}
		}
		for (int n = 0; n < d.SlotSessionBalancePt.Length; n++)
		{
			d.SlotSessionBalancePt[n] = decoder.ReadInt();
			d.SlotOpportunityInitialBalancePt[n] = decoder.ReadInt();
			d.SlotFloatingProfitPt[n] = decoder.ReadInt();
			d.SlotHiddenProfitPt[n] = decoder.ReadInt();
			d.SlotHiddenProfitNormalized[n] = decoder.ReadDouble();
			d.SlotOrderVolume1[n] = decoder.ReadDouble();
			d.SlotOrderVolume2[n] = decoder.ReadDouble();
			d.SlotMode[n] = (LatencyMode)decoder.ReadInt();
			d.SlotSignalBroker[n] = (LatencySignalBroker)decoder.ReadInt();
			d.SlotNextVolume1[n] = decoder.ReadDouble();
			d.SlotNextVolume2[n] = decoder.ReadDouble();
			d.SlotKeepHedgeOpenedCounter[n] = decoder.ReadInt();
		}
		return true;
	}

	public bool Pop(VDecoder decoder)
	{
		return Pop(this, decoder);
	}

	private static Color Transparency(Color source, byte a)
	{
		return Color.FromArgb(a, source.R, source.G, source.B);
	}

	private static Color GapAvColor(Color source)
	{
		return Transparency(source, 100);
	}

	[SupportedOSPlatform("windows")]
	public static void ConfigureCharts(AlgoLatencyChartSetters cs, int digits, ObservableCollection<ProviderModel> fastProviders, ObservableCollection<ProviderModel> signalProviders, ObservableCollection<ProviderModel> slowProviders, TradeVisualizer visual, AlgoLatencyVisualModel vm)
	{
		cs.FastPriceChart = visual.CreateChartPane("Fast/Slow", digits, 0.1);
		cs.FastSlowChart = cs.FastPriceChart;
		cs.SignalPriceCharts = new ChartGroup.InternalChart[signalProviders.Count];
		cs.SlowPriceCharts = new ChartGroup.InternalChart[slowProviders.Count];
		cs.FastBidFlows = new int[fastProviders.Count];
		cs.FastAskFlows = new int[fastProviders.Count];
		cs.FastSlowBidFlows = new int[fastProviders.Count];
		cs.FastSlowAskFlows = new int[fastProviders.Count];
		cs.FastSpreadFlows = new int[fastProviders.Count];
		cs.FastSpreadAvFlows = new int[fastProviders.Count];
		if (vm.Deviation)
		{
			cs.FastBidDeviationFlows = new int[fastProviders.Count];
			cs.FastAskDeviationFlows = new int[fastProviders.Count];
		}
		if (vm.Momentum)
		{
			cs.FastBidMomentumFlows = new int[fastProviders.Count];
			cs.FastAskMomentumFlows = new int[fastProviders.Count];
		}
		if (vm.Volatility)
		{
			cs.FastVolatilityFlows = new int[fastProviders.Count];
		}
		cs.SignalBidFlows = new int[signalProviders.Count];
		cs.SignalAskFlows = new int[signalProviders.Count];
		if (vm.Deviation)
		{
			cs.SignalBidDeviationFlows = new int[signalProviders.Count];
			cs.SignalAskDeviationFlows = new int[signalProviders.Count];
		}
		if (vm.Momentum)
		{
			cs.SignalBidMomentumFlows = new int[signalProviders.Count];
			cs.SignalAskMomentumFlows = new int[signalProviders.Count];
		}
		if (vm.Volatility)
		{
			cs.SignalVolatilityFlows = new int[signalProviders.Count];
		}
		cs.SlowBidFlows = new int[slowProviders.Count];
		cs.SlowAskFlows = new int[slowProviders.Count];
		cs.SlowBidFlows2 = new int[slowProviders.Count];
		cs.SlowAskFlows2 = new int[slowProviders.Count];
		cs.SlowSpreadFlows = new int[slowProviders.Count];
		cs.SlowSpreadAvFlows = new int[slowProviders.Count];
		if (vm.Deviation)
		{
			cs.SlowBidDeviationFlows = new int[slowProviders.Count];
			cs.SlowAskDeviationFlows = new int[slowProviders.Count];
		}
		if (vm.Momentum)
		{
			cs.SlowBidMomentumFlows = new int[slowProviders.Count];
			cs.SlowAskMomentumFlows = new int[slowProviders.Count];
		}
		if (vm.Volatility)
		{
			cs.SlowVolatilityFlows = new int[slowProviders.Count];
		}
		cs.ShiftedFastAskFlows = new int[fastProviders.Count][];
		cs.ShiftedFastBidFlows = new int[fastProviders.Count][];
		cs.ShiftedFastBidFastChartFlows = new int[fastProviders.Count][];
		cs.ShiftedFastAskFastChartFlows = new int[fastProviders.Count][];
		cs.OpenGapBuyFlows = new int[fastProviders.Count][];
		cs.OpenGapSellFlows = new int[fastProviders.Count][];
		cs.CloseGapBuyFlows = new int[fastProviders.Count][];
		cs.CloseGapSellFlows = new int[fastProviders.Count][];
		if (vm.NormalizedGap)
		{
			cs.OpenGapBuyNormFlows = new int[fastProviders.Count][];
			cs.OpenGapSellNormFlows = new int[fastProviders.Count][];
			cs.CloseGapBuyNormFlows = new int[fastProviders.Count][];
			cs.CloseGapSellNormFlows = new int[fastProviders.Count][];
		}
		cs.OpenGapBuyFlowsAv = new int[fastProviders.Count][];
		cs.OpenGapSellFlowsAv = new int[fastProviders.Count][];
		cs.CloseGapBuyFlowsAv = new int[fastProviders.Count][];
		cs.CloseGapSellFlowsAv = new int[fastProviders.Count][];
		if (vm.NormalizedGap)
		{
			cs.OpenGapBuyNormFlowsAv = new int[fastProviders.Count][];
			cs.OpenGapSellNormFlowsAv = new int[fastProviders.Count][];
			cs.CloseGapBuyNormFlowsAv = new int[fastProviders.Count][];
			cs.CloseGapSellNormFlowsAv = new int[fastProviders.Count][];
		}
		cs.PositionsFlows = new int[slowProviders.Count];
		cs.SignalsFlows = new int[slowProviders.Count];
		cs.OppFlowsAtSlow = new int[slowProviders.Count];
		for (int i = 0; i < cs.SignalPriceCharts.Length; i++)
		{
			cs.SignalPriceCharts[i] = visual.CreateChartPane($"Signal{i + 1}", digits, 0.2);
		}
		for (int j = 0; j < cs.SlowPriceCharts.Length; j++)
		{
			cs.SlowPriceCharts[j] = cs.FastPriceChart;
		}
		cs.OpenGapChart = visual.CreateChartPane("Gap", 5, 0.3);
		cs.SlowSpreadChart = null;
		cs.ProfitChart = visual.CreateChartPane("Profit (pt)", 0, 0.2);
		cs.BalanceChart = null;
		cs.CloseGapChart = null;
		cs.OpenGapChartNorm = null;
		cs.CloseGapChartNorm = null;
		cs.DeviationChart = null;
		cs.MomentumChart = null;
		cs.VolatilityChart = null;
		cs.FastSpreadChart = null;
		cs.NormalizedProfitChart = null;
		cs.TicksDelayChart = null;
		cs.QueueSizeChart = null;
		for (int k = 0; k < cs.FastBidFlows.Length; k++)
		{
			if (cs.FastSpreadChart != null)
			{
				cs.FastSpreadFlows[k] = cs.FastSpreadChart.AddDoubleTimeFlow($"FastSpread{k + 1}", TimeFrame.Tick, Colors.Black, 1, fill: false);
				cs.FastSpreadAvFlows[k] = cs.FastSpreadChart.AddDoubleTimeFlow($"FastSpreadAv{k + 1}", TimeFrame.Tick, Colors.Blue, 2, fill: false);
			}
			if (vm.Deviation && cs.DeviationChart != null)
			{
				cs.FastBidDeviationFlows[k] = cs.DeviationChart.AddDoubleTimeFlow($"FastBidDeviation{k + 1}", TimeFrame.Tick, fastProviders[k].BidColor, fastProviders[k].BidWidth, fill: false);
				cs.FastAskDeviationFlows[k] = cs.DeviationChart.AddDoubleTimeFlow($"FastAskDeviation{k + 1}", TimeFrame.Tick, fastProviders[k].AskColor, fastProviders[k].AskWidth, fill: false);
			}
			if (vm.Momentum && cs.MomentumChart != null)
			{
				cs.FastBidMomentumFlows[k] = cs.MomentumChart.AddDoubleTimeFlow($"FastBidMomentum{k + 1}", TimeFrame.Tick, fastProviders[k].BidColor, fastProviders[k].BidWidth, fill: false);
				cs.FastAskMomentumFlows[k] = cs.MomentumChart.AddDoubleTimeFlow($"FastAskMomentum{k + 1}", TimeFrame.Tick, fastProviders[k].AskColor, fastProviders[k].AskWidth, fill: false);
			}
			if (vm.Volatility && cs.VolatilityChart != null)
			{
				cs.FastVolatilityFlows[k] = cs.VolatilityChart.AddDoubleTimeFlow($"FastVolatility{k + 1}", TimeFrame.Tick, fastProviders[k].AskColor, fastProviders[k].AskWidth, fill: false);
			}
		}
		for (int l = 0; l < cs.SignalBidFlows.Length; l++)
		{
			cs.SignalBidFlows[l] = cs.SignalPriceCharts[l].AddDoubleTimeFlow($"SignalBid{l + 1}", TimeFrame.Tick, signalProviders[l].BidColor, signalProviders[l].BidWidth, fill: false);
			cs.SignalAskFlows[l] = cs.SignalPriceCharts[l].AddDoubleTimeFlow($"SignalAsk{l + 1}", TimeFrame.Tick, signalProviders[l].AskColor, signalProviders[l].AskWidth, fill: false);
			if (vm.Deviation)
			{
				cs.SignalBidDeviationFlows[l] = cs.DeviationChart.AddDoubleTimeFlow($"SignalBidDeviation{l + 1}", TimeFrame.Tick, signalProviders[l].BidColor, signalProviders[l].BidWidth, fill: false);
				cs.SignalAskDeviationFlows[l] = cs.DeviationChart.AddDoubleTimeFlow($"SignalAskDeviation{l + 1}", TimeFrame.Tick, signalProviders[l].AskColor, signalProviders[l].AskWidth, fill: false);
			}
			if (vm.Momentum)
			{
				cs.SignalBidMomentumFlows[l] = cs.MomentumChart.AddDoubleTimeFlow($"SignalBidMomentum{l + 1}", TimeFrame.Tick, signalProviders[l].BidColor, signalProviders[l].BidWidth, fill: false);
				cs.SignalAskMomentumFlows[l] = cs.MomentumChart.AddDoubleTimeFlow($"SignalAskMomentum{l + 1}", TimeFrame.Tick, signalProviders[l].AskColor, signalProviders[l].AskWidth, fill: false);
			}
			if (vm.Volatility)
			{
				cs.SignalVolatilityFlows[l] = cs.VolatilityChart.AddDoubleTimeFlow($"SignalVolatility{l + 1}", TimeFrame.Tick, signalProviders[l].AskColor, signalProviders[l].AskWidth, fill: false);
			}
		}
		for (int m = 0; m < cs.SlowPriceCharts.Length; m++)
		{
			cs.SlowBidFlows[m] = cs.SlowPriceCharts[m].AddDoubleTimeFlow($"SlowBid{m + 1}", TimeFrame.Tick, slowProviders[m].BidColor, slowProviders[m].BidWidth, fill: false);
			cs.SlowAskFlows[m] = cs.SlowPriceCharts[m].AddDoubleTimeFlow($"SlowAsk{m + 1}", TimeFrame.Tick, slowProviders[m].AskColor, slowProviders[m].AskWidth, fill: false);
			cs.SlowBidFlows2[m] = cs.FastSlowChart.AddDoubleTimeFlow($"SlowBid{m + 1}", TimeFrame.Tick, slowProviders[m].BidColor, slowProviders[m].BidWidth, fill: false);
			cs.SlowAskFlows2[m] = cs.FastSlowChart.AddDoubleTimeFlow($"SlowAsk{m + 1}", TimeFrame.Tick, slowProviders[m].AskColor, slowProviders[m].AskWidth, fill: false);
			if (cs.SlowSpreadChart != null)
			{
				cs.SlowSpreadFlows[m] = cs.SlowSpreadChart.AddDoubleTimeFlow($"SlowSpread{m + 1}", TimeFrame.Tick, Colors.Black, 1, fill: false);
				cs.SlowSpreadAvFlows[m] = cs.SlowSpreadChart.AddDoubleTimeFlow($"SlowSpreadAv{m + 1}", TimeFrame.Tick, Colors.Blue, 2, fill: false);
			}
			cs.PositionsFlows[m] = cs.SlowPriceCharts[m].AddPositionFlow("Orders", cs.SlowBidFlows[m]);
			cs.SignalsFlows[m] = cs.SlowPriceCharts[m].AddCircleFlow("Signal", cs.SlowBidFlows[m]);
			if (vm.Deviation && cs.DeviationChart != null)
			{
				cs.SlowBidDeviationFlows[m] = cs.DeviationChart.AddDoubleTimeFlow($"SlowBidDeviation{m + 1}", TimeFrame.Tick, slowProviders[m].BidColor, slowProviders[m].BidWidth, fill: false);
				cs.SlowAskDeviationFlows[m] = cs.DeviationChart.AddDoubleTimeFlow($"SlowAskDeviation{m + 1}", TimeFrame.Tick, slowProviders[m].AskColor, slowProviders[m].AskWidth, fill: false);
			}
			if (vm.Momentum && cs.MomentumChart != null)
			{
				cs.SlowBidMomentumFlows[m] = cs.MomentumChart.AddDoubleTimeFlow($"SlowBidMomentum{m + 1}", TimeFrame.Tick, slowProviders[m].BidColor, slowProviders[m].BidWidth, fill: false);
				cs.SlowAskMomentumFlows[m] = cs.MomentumChart.AddDoubleTimeFlow($"SlowAskMomentum{m + 1}", TimeFrame.Tick, slowProviders[m].AskColor, slowProviders[m].AskWidth, fill: false);
			}
			if (vm.Volatility && cs.VolatilityChart != null)
			{
				cs.SlowVolatilityFlows[m] = cs.VolatilityChart.AddDoubleTimeFlow($"SlowVolatility{m + 1}", TimeFrame.Tick, slowProviders[m].AskColor, slowProviders[m].AskWidth, fill: false);
			}
			cs.OppFlowsAtSlow[m] = cs.SlowPriceCharts[m].AddVRectFlow("Opportunities", cs.SlowBidFlows[m]);
		}
		int num = ((signalProviders.Count > 0) ? signalProviders.Count : slowProviders.Count);
		for (int n = 0; n < cs.ShiftedFastAskFlows.Length; n++)
		{
			cs.ShiftedFastAskFlows[n] = new int[num];
			cs.ShiftedFastBidFlows[n] = new int[num];
			cs.ShiftedFastBidFastChartFlows[n] = new int[num];
			cs.ShiftedFastAskFastChartFlows[n] = new int[num];
			cs.OpenGapBuyFlows[n] = new int[num];
			cs.OpenGapSellFlows[n] = new int[num];
			cs.CloseGapBuyFlows[n] = new int[num];
			cs.CloseGapSellFlows[n] = new int[num];
			if (vm.NormalizedGap)
			{
				cs.OpenGapBuyNormFlows[n] = new int[num];
				cs.OpenGapSellNormFlows[n] = new int[num];
				cs.CloseGapBuyNormFlows[n] = new int[num];
				cs.CloseGapSellNormFlows[n] = new int[num];
			}
			cs.OpenGapBuyFlowsAv[n] = new int[num];
			cs.OpenGapSellFlowsAv[n] = new int[num];
			cs.CloseGapBuyFlowsAv[n] = new int[num];
			cs.CloseGapSellFlowsAv[n] = new int[num];
			if (vm.NormalizedGap)
			{
				cs.OpenGapBuyNormFlowsAv[n] = new int[num];
				cs.OpenGapSellNormFlowsAv[n] = new int[num];
				cs.CloseGapBuyNormFlowsAv[n] = new int[num];
				cs.CloseGapSellNormFlowsAv[n] = new int[num];
			}
			for (int num2 = 0; num2 < num; num2++)
			{
				if (signalProviders.Count > 0)
				{
					cs.ShiftedFastBidFlows[n][num2] = cs.SignalPriceCharts[num2].AddDoubleTimeFlow($"ShiftedFastBid{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, fastProviders[n].BidWidth, fill: false);
					cs.ShiftedFastAskFlows[n][num2] = cs.SignalPriceCharts[num2].AddDoubleTimeFlow($"ShiftedFastAsk{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, fastProviders[n].AskWidth, fill: false);
				}
				else
				{
					cs.ShiftedFastBidFlows[n][num2] = cs.SlowPriceCharts[num2].AddDoubleTimeFlow($"ShiftedFastBid{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, fastProviders[n].BidWidth, fill: false);
					cs.ShiftedFastAskFlows[n][num2] = cs.SlowPriceCharts[num2].AddDoubleTimeFlow($"ShiftedFastAsk{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, fastProviders[n].AskWidth, fill: false);
				}
				cs.ShiftedFastBidFastChartFlows[n][num2] = cs.FastPriceChart.AddDoubleTimeFlow($"ShiftedFastBid{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, fastProviders[n].BidWidth, fill: false);
				cs.ShiftedFastAskFastChartFlows[n][num2] = cs.FastPriceChart.AddDoubleTimeFlow($"ShiftedFastAsk{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, fastProviders[n].AskWidth, fill: false);
				cs.OpenGapBuyFlows[n][num2] = cs.OpenGapChart.AddDoubleTimeFlow($"OpenGapBuy{n + 1}-{num2 + 1}", TimeFrame.Tick, Colors.Red, 1, fill: false);
				cs.OpenGapSellFlows[n][num2] = cs.OpenGapChart.AddDoubleTimeFlow($"OpenGapSell{n + 1}-{num2 + 1}", TimeFrame.Tick, Colors.Blue, 1, fill: false);
				if (cs.CloseGapChart != null)
				{
					cs.CloseGapBuyFlows[n][num2] = cs.CloseGapChart.AddDoubleTimeFlow($"CloseGapBuy{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, 1, fill: false);
					cs.CloseGapSellFlows[n][num2] = cs.CloseGapChart.AddDoubleTimeFlow($"CloseGapSell{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, 1, fill: false);
				}
				if (vm.NormalizedGap)
				{
					if (cs.OpenGapChartNorm != null)
					{
						cs.OpenGapBuyNormFlows[n][num2] = cs.OpenGapChartNorm.AddDoubleTimeFlow($"OpenGapBuyNorm{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, 1, fill: false);
						cs.OpenGapSellNormFlows[n][num2] = cs.OpenGapChartNorm.AddDoubleTimeFlow($"OpenGapSellNorm{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, 1, fill: false);
					}
					if (cs.CloseGapChartNorm != null)
					{
						cs.CloseGapBuyNormFlows[n][num2] = cs.CloseGapChartNorm.AddDoubleTimeFlow($"CloseGapBuyNorm{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].AskColor, 1, fill: false);
						cs.CloseGapSellNormFlows[n][num2] = cs.CloseGapChartNorm.AddDoubleTimeFlow($"CloseGapSellNorm{n + 1}-{num2 + 1}", TimeFrame.Tick, fastProviders[n].BidColor, 1, fill: false);
					}
				}
				cs.OpenGapBuyFlowsAv[n][num2] = 0;
				cs.OpenGapSellFlowsAv[n][num2] = 0;
				if (cs.CloseGapChart != null)
				{
					cs.CloseGapBuyFlowsAv[n][num2] = cs.CloseGapChart.AddDoubleTimeFlow($"CloseGapBuyAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].AskColor), 1, fill: false);
					cs.CloseGapSellFlowsAv[n][num2] = cs.CloseGapChart.AddDoubleTimeFlow($"CloseGapSellAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].BidColor), 1, fill: false);
				}
				if (vm.NormalizedGap)
				{
					if (cs.OpenGapChartNorm != null)
					{
						cs.OpenGapBuyNormFlowsAv[n][num2] = cs.OpenGapChartNorm.AddDoubleTimeFlow($"OpenGapBuyNormAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].AskColor), 1, fill: false);
						cs.OpenGapSellNormFlowsAv[n][num2] = cs.OpenGapChartNorm.AddDoubleTimeFlow($"OpenGapSellNormAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].BidColor), 1, fill: false);
					}
					if (cs.CloseGapChartNorm != null)
					{
						cs.CloseGapBuyNormFlowsAv[n][num2] = cs.CloseGapChartNorm.AddDoubleTimeFlow($"CloseGapBuyNormAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].AskColor), 1, fill: false);
						cs.CloseGapSellNormFlowsAv[n][num2] = cs.CloseGapChartNorm.AddDoubleTimeFlow($"CloseGapSellNormAv{n + 1}-{num2 + 1}", TimeFrame.Tick, GapAvColor(fastProviders[n].BidColor), 1, fill: false);
					}
				}
			}
		}
		if (cs.TicksDelayChart != null)
		{
			cs.TicksDelayFlow = cs.TicksDelayChart.AddDoubleTimeFlow("TicksDelay(ms)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		}
		if (cs.QueueSizeChart != null)
		{
			cs.QueueSizeFlow = cs.QueueSizeChart.AddDoubleTimeFlow("QueueSize", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		}
		if (cs.ProfitChart != null)
		{
			cs.SessionsEquityFlow = cs.ProfitChart.AddDoubleTimeFlow("Equity(pt)", TimeFrame.Tick, Colors.Green, 2, fill: false);
			cs.OpportunitiesInitialBalanceFlow = cs.ProfitChart.AddDoubleTimeFlow("Opp.InitialBalance(pt)", TimeFrame.Tick, Color.FromArgb(100, byte.MaxValue, 0, 0), 2, fill: false);
		}
		if (vm.NormalizedProfit && cs.NormalizedProfitChart != null)
		{
			cs.NormalizedProfitFlow = cs.NormalizedProfitChart.AddDoubleTimeFlow("Normalized Profit", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		}
		if (cs.BalanceChart != null)
		{
			cs.SessionsBalanceFlow = cs.BalanceChart.AddDoubleTimeFlow("Balance(pt)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		}
		if (cs.ProfitChart != null)
		{
			cs.OppFlowAtProfit = cs.ProfitChart.AddVRectFlow("Opportunities", cs.SessionsEquityFlow);
		}
	}

	[SupportedOSPlatform("windows")]
	public static AlgoLatencyChartSetters ConfigureCharts(int digits, ObservableCollection<ProviderModel> fastProviders, ObservableCollection<ProviderModel> signalProviders, ObservableCollection<ProviderModel> slowProviders, TradeVisualizer visual, AlgoLatencyVisualModel vm)
	{
		AlgoLatencyChartSetters algoLatencyChartSetters = new AlgoLatencyChartSetters();
		ConfigureCharts(algoLatencyChartSetters, digits, fastProviders, signalProviders, slowProviders, visual, vm);
		return algoLatencyChartSetters;
	}

	public static void Configure(AlgoLatencyDiagnosticsSetters res, int digits, int slotsCount, int fastCount, int signalCount, int slowCount, TradeVisualizer visual, AlgoLatencyVisualModel vm)
	{
		Brush color = new SolidColorBrush(Color.FromArgb(byte.MaxValue, 180, 180, 200));
		Brush aliceBlue = Brushes.AliceBlue;
		int num = 0;
		string format = $"F{digits}";
		string format2 = "0.##";
		string format3 = "0.########";
		res.Type = new DiagnosticsStringValue(0, 0);
		res.ConnectorNo = new DiagnosticsIntValue(0, 0, null);
		res.CurrentTime = visual.AddDiagnosticsDateTime(num, 0, "HH:mm:ss.fff").Color(color);
		res.QueueSize = new DiagnosticsIntValue(0, 0, null);
		res.TicksDelayMs = new DiagnosticsDoubleValue(0, 0, format2);
		int num2 = 1;
		int num3 = num2 + fastCount;
		int num4 = num3 + signalCount;
		for (int i = 0; i < fastCount; i++)
		{
			visual.AddDiagnosticsString(num, num2 + i).SetValue($"Fast{i + 1}").Color(aliceBlue);
		}
		for (int j = 0; j < signalCount; j++)
		{
			visual.AddDiagnosticsString(num, num3 + j).SetValue($"Signal{j + 1}").Color(aliceBlue);
		}
		for (int k = 0; k < slowCount; k++)
		{
			visual.AddDiagnosticsString(num, num4 + k).SetValue($"Slow{k + 1}").Color(aliceBlue);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Bid").Color(aliceBlue);
		for (int l = 0; l < fastCount; l++)
		{
			res.FastBid[l] = visual.AddDiagnosticsDouble(num, num2 + l, format).Color(color);
		}
		for (int m = 0; m < signalCount; m++)
		{
			res.SignalBid[m] = visual.AddDiagnosticsDouble(num, num3 + m, format).Color(color);
		}
		for (int n = 0; n < slowCount; n++)
		{
			res.SlowBid[n] = visual.AddDiagnosticsDouble(num, num4 + n, format).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Ask").Color(aliceBlue);
		for (int num5 = 0; num5 < fastCount; num5++)
		{
			res.FastAsk[num5] = visual.AddDiagnosticsDouble(num, num2 + num5, format).Color(color);
		}
		for (int num6 = 0; num6 < signalCount; num6++)
		{
			res.SignalAsk[num6] = visual.AddDiagnosticsDouble(num, num3 + num6, format).Color(color);
		}
		for (int num7 = 0; num7 < slowCount; num7++)
		{
			res.SlowAsk[num7] = visual.AddDiagnosticsDouble(num, num4 + num7, format).Color(color);
		}
		int num8 = ((signalCount > 0) ? signalCount : slowCount);
		for (int num9 = 0; num9 < num8; num9++)
		{
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue($"ShiftedBid.{num9 + 1}").Color(aliceBlue);
			for (int num10 = 0; num10 < fastCount; num10++)
			{
				res.ShiftedFastBid[num10][num9] = visual.AddDiagnosticsDouble(num, num2 + num10, format).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue($"ShiftedAsk.{num9 + 1}").Color(aliceBlue);
			for (int num11 = 0; num11 < fastCount; num11++)
			{
				res.ShiftedFastAsk[num11][num9] = visual.AddDiagnosticsDouble(num, num2 + num11, format).Color(color);
			}
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Spread(pt)").Color(aliceBlue);
		for (int num12 = 0; num12 < fastCount; num12++)
		{
			res.FastSpreadPt[num12] = visual.AddDiagnosticsInt(num, num2 + num12).Color(color);
		}
		for (int num13 = 0; num13 < signalCount; num13++)
		{
			res.SignalSpreadPt[num13] = visual.AddDiagnosticsInt(num, num3 + num13).Color(color);
		}
		for (int num14 = 0; num14 < slowCount; num14++)
		{
			res.SlowSpreadPt[num14] = visual.AddDiagnosticsInt(num, num4 + num14).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("AvSpread(pt)").Color(aliceBlue);
		for (int num15 = 0; num15 < fastCount; num15++)
		{
			res.FastSpreadAvPt[num15] = visual.AddDiagnosticsInt(num, num2 + num15).Color(color);
		}
		for (int num16 = 0; num16 < signalCount; num16++)
		{
			res.SignalSpreadAvPt[num16] = visual.AddDiagnosticsInt(num, num3 + num16).Color(color);
		}
		for (int num17 = 0; num17 < slowCount; num17++)
		{
			res.SlowSpreadAvPt[num17] = visual.AddDiagnosticsInt(num, num4 + num17).Color(color);
		}
		if (vm.Deviation)
		{
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue("BidDeviation(pt)").Color(aliceBlue);
			for (int num18 = 0; num18 < fastCount; num18++)
			{
				res.FastBidDeviationPt[num18] = visual.AddDiagnosticsDouble(num, num2 + num18, format2).Color(color);
			}
			for (int num19 = 0; num19 < signalCount; num19++)
			{
				res.SignalBidDeviationPt[num19] = visual.AddDiagnosticsDouble(num, num3 + num19, format2).Color(color);
			}
			for (int num20 = 0; num20 < slowCount; num20++)
			{
				res.SlowBidDeviationPt[num20] = visual.AddDiagnosticsDouble(num, num4 + num20, format2).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue("AskDeviation(pt)").Color(aliceBlue);
			for (int num21 = 0; num21 < fastCount; num21++)
			{
				res.FastAskDeviationPt[num21] = visual.AddDiagnosticsDouble(num, num2 + num21, format2).Color(color);
			}
			for (int num22 = 0; num22 < signalCount; num22++)
			{
				res.SignalAskDeviationPt[num22] = visual.AddDiagnosticsDouble(num, num3 + num22, format2).Color(color);
			}
			for (int num23 = 0; num23 < slowCount; num23++)
			{
				res.SlowAskDeviationPt[num23] = visual.AddDiagnosticsDouble(num, num4 + num23, format2).Color(color);
			}
		}
		if (vm.Momentum)
		{
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue("BidMomentum(pt)").Color(aliceBlue);
			for (int num24 = 0; num24 < fastCount; num24++)
			{
				res.FastBidMomentumPt[num24] = visual.AddDiagnosticsDouble(num, num2 + num24, format2).Color(color);
			}
			for (int num25 = 0; num25 < signalCount; num25++)
			{
				res.SignalBidMomentumPt[num25] = visual.AddDiagnosticsDouble(num, num3 + num25, format2).Color(color);
			}
			for (int num26 = 0; num26 < slowCount; num26++)
			{
				res.SlowBidMomentumPt[num26] = visual.AddDiagnosticsDouble(num, num4 + num26, format2).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue("AskMomentum(pt)").Color(aliceBlue);
			for (int num27 = 0; num27 < fastCount; num27++)
			{
				res.FastAskMomentumPt[num27] = visual.AddDiagnosticsDouble(num, num2 + num27, format2).Color(color);
			}
			for (int num28 = 0; num28 < signalCount; num28++)
			{
				res.SignalAskMomentumPt[num28] = visual.AddDiagnosticsDouble(num, num3 + num28, format2).Color(color);
			}
			for (int num29 = 0; num29 < slowCount; num29++)
			{
				res.SlowAskMomentumPt[num29] = visual.AddDiagnosticsDouble(num, num4 + num29, format2).Color(color);
			}
		}
		if (vm.Volatility)
		{
			num++;
			visual.AddDiagnosticsString(num, 0).SetValue("Volatility(pt)").Color(aliceBlue);
			for (int num30 = 0; num30 < fastCount; num30++)
			{
				res.FastVolatilityPt[num30] = visual.AddDiagnosticsDouble(num, num2 + num30, format2).Color(color);
			}
			for (int num31 = 0; num31 < signalCount; num31++)
			{
				res.SignalVolatilityPt[num31] = visual.AddDiagnosticsDouble(num, num3 + num31, format2).Color(color);
			}
			for (int num32 = 0; num32 < slowCount; num32++)
			{
				res.SlowVolatilityPt[num32] = visual.AddDiagnosticsDouble(num, num4 + num32, format2).Color(color);
			}
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Time").Color(aliceBlue);
		for (int num33 = 0; num33 < fastCount; num33++)
		{
			res.FastTime[num33] = visual.AddDiagnosticsDateTime(num, num2 + num33, "HH:mm:ss.fff").Color(color);
		}
		for (int num34 = 0; num34 < signalCount; num34++)
		{
			res.SignalTime[num34] = visual.AddDiagnosticsDateTime(num, num3 + num34, "HH:mm:ss.fff").Color(color);
		}
		for (int num35 = 0; num35 < slowCount; num35++)
		{
			res.SlowTime[num35] = visual.AddDiagnosticsDateTime(num, num4 + num35, "HH:mm:ss.fff").Color(color);
		}
		num++;
		int val = num;
		visual.AddDiagnosticsString(num, 0).SetValue("Ping(ms)").Color(aliceBlue);
		for (int num36 = 0; num36 < fastCount; num36++)
		{
			res.FastPingMs[num36] = visual.AddDiagnosticsString(num, num2 + num36).Color(color);
		}
		for (int num37 = 0; num37 < signalCount; num37++)
		{
			res.SignalPingMs[num37] = visual.AddDiagnosticsString(num, num3 + num37).Color(color);
		}
		for (int num38 = 0; num38 < slowCount; num38++)
		{
			res.SlowPingMs[num38] = visual.AddDiagnosticsString(num, num4 + num38).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Leverage").Color(aliceBlue);
		for (int num39 = 0; num39 < fastCount; num39++)
		{
			res.FastLeverage[num39] = visual.AddDiagnosticsInt(num, num2 + num39).Color(color);
		}
		for (int num40 = 0; num40 < signalCount; num40++)
		{
			res.SignalLeverage[num40] = visual.AddDiagnosticsInt(num, num3 + num40).Color(color);
		}
		for (int num41 = 0; num41 < slowCount; num41++)
		{
			res.SlowLeverage[num41] = visual.AddDiagnosticsInt(num, num4 + num41).Color(color);
		}
		int num42 = num4 + slowCount + 1;
		num = 0;
		visual.AddDiagnosticsString(num, num42 - 1).SetValue(" ");
		res.CurrentDate = visual.AddDiagnosticsDateTime(num, num42, "yyyy.MM.dd").Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Session Profit(pt)").Color(aliceBlue);
		res.SessionProfitPt = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Initial Balance(pt)").Color(aliceBlue);
		res.InitialBalancePt = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Current Equity(pt)").Color(aliceBlue);
		res.CurrentEquityPt = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Equity DD Threshold(pt)").Color(aliceBlue);
		res.DrawdownThresholdPt = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Maximum Drawdown(pt)").Color(aliceBlue);
		res.MaximumDrawdownPt = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		num++;
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("LiveEquity").Color(aliceBlue);
		res.LiveEquity1 = visual.AddDiagnosticsDouble(num, num42 + 1, format2).Color(color);
		res.LiveEquity2 = visual.AddDiagnosticsDouble(num, num42 + 2, format2).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Opportunities").Color(aliceBlue);
		res.Opportunities1 = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		res.Opportunities2 = visual.AddDiagnosticsInt(num, num42 + 2).Color(color);
		num++;
		visual.AddDiagnosticsString(num, num42).SetValue("Toxic").Color(aliceBlue);
		res.Toxic1 = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		res.Toxic2 = visual.AddDiagnosticsInt(num, num42 + 2).Color(color);
		num++;
		int val2 = num;
		visual.AddDiagnosticsString(num, num42).SetValue("Positions").Color(aliceBlue);
		res.Positions1 = visual.AddDiagnosticsInt(num, num42 + 1).Color(color);
		res.Positions2 = visual.AddDiagnosticsInt(num, num42 + 2).Color(color);
		num = Math.Max(val2, val) + 2;
		visual.AddDiagnosticsString(num - 1, 0).SetValue("  ");
		visual.AddDiagnosticsString(num, 0).SetValue("  ");
		for (int num43 = 0; num43 < slotsCount; num43++)
		{
			visual.AddDiagnosticsString(num, 2 + num43 * 3).SetValue($"Slot{num43 + 1}").Color(aliceBlue)
				.Bold();
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Mode").Color(aliceBlue);
		for (int num44 = 0; num44 < slotsCount; num44++)
		{
			res.SlotMode[num44] = visual.AddDiagnosticsEnum<LatencyMode>(num, 2 + num44 * 3).Color(color);
		}
		for (int num45 = 0; num45 < slotsCount; num45++)
		{
			res.SlotSignalBroker[num45] = visual.AddDiagnosticsEnum<LatencySignalBroker>(num, 3 + num45 * 3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("HedgeCounter").Color(aliceBlue);
		for (int num46 = 0; num46 < slotsCount; num46++)
		{
			res.SlotKeepHedgeOpenedCounter[num46] = visual.AddDiagnosticsInt(num, 2 + num46 * 3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("NextVolume").Color(aliceBlue);
		for (int num47 = 0; num47 < slotsCount; num47++)
		{
			res.SlotNextVolume1[num47] = visual.AddDiagnosticsDouble(num, 2 + num47 * 3, format3).Color(color);
			res.SlotNextVolume2[num47] = visual.AddDiagnosticsDouble(num, 3 + num47 * 3, format3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Volume").Color(aliceBlue);
		for (int num48 = 0; num48 < slotsCount; num48++)
		{
			res.SlotOrderVolume1[num48] = visual.AddDiagnosticsDouble(num, 2 + num48 * 3, format3).Color(color);
			res.SlotOrderVolume2[num48] = visual.AddDiagnosticsDouble(num, 3 + num48 * 3, format3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Balance(pt)").Color(aliceBlue);
		for (int num49 = 0; num49 < slotsCount; num49++)
		{
			res.SlotSessionBalancePt[num49] = visual.AddDiagnosticsInt(num, 2 + num49 * 3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Opp.InitialBalance(pt)").Color(aliceBlue);
		for (int num50 = 0; num50 < slotsCount; num50++)
		{
			res.SlotOpportunityInitialBalancePt[num50] = visual.AddDiagnosticsInt(num, 2 + num50 * 3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Floating(pt)").Color(aliceBlue);
		for (int num51 = 0; num51 < slotsCount; num51++)
		{
			res.SlotFloatingProfitPt[num51] = visual.AddDiagnosticsInt(num, 2 + num51 * 3).Color(color);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Hidden(pt)").Color(aliceBlue);
		for (int num52 = 0; num52 < slotsCount; num52++)
		{
			res.SlotHiddenProfitPt[num52] = visual.AddDiagnosticsInt(num, 2 + num52 * 3).Color(color);
			if (vm.NormalizedProfit)
			{
				res.SlotHiddenProfitNormalized[num52] = visual.AddDiagnosticsDouble(num, 3 + num52 * 3, format2).Color(color);
			}
		}
		num42 = num4 + slowCount + 1 + 5;
		num = 0;
		visual.AddDiagnosticsString(num, num42 - 2).SetValue(" ");
		visual.AddDiagnosticsString(num, num42 - 1).SetValue(" ");
		visual.AddDiagnosticsString(num, num42).SetValue("Gaps").Color(aliceBlue)
			.Bold();
		for (int num53 = 0; num53 < fastCount; num53++)
		{
			visual.AddDiagnosticsString(num, num42 + 1 + num53 * 2).SetValue($"Fast{num53 + 1}").Color(aliceBlue);
			visual.AddDiagnosticsString(num, num42 + 2 + num53 * 2).SetValue($"Av{num53 + 1}").Color(aliceBlue);
		}
		for (int num54 = 0; num54 < num8; num54++)
		{
			num++;
			visual.AddDiagnosticsString(num, num42).SetValue($"OpenBuy.{num54 + 1}(pt)").Color(aliceBlue);
			for (int num55 = 0; num55 < fastCount; num55++)
			{
				res.OpenGapBuyPt[num55][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num55 * 2, format2).Color(color);
				res.OpenGapBuyPtAv[num55][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num55 * 2, format2).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, num42).SetValue($"OpenSell.{num54 + 1}(pt)").Color(aliceBlue);
			for (int num56 = 0; num56 < fastCount; num56++)
			{
				res.OpenGapSellPt[num56][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num56 * 2, format2).Color(color);
				res.OpenGapSellPtAv[num56][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num56 * 2, format2).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, num42).SetValue($"CloseBuy.{num54 + 1}(pt)").Color(aliceBlue);
			for (int num57 = 0; num57 < fastCount; num57++)
			{
				res.CloseGapBuyPt[num57][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num57 * 2, format2).Color(color);
				res.CloseGapBuyPtAv[num57][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num57 * 2, format2).Color(color);
			}
			num++;
			visual.AddDiagnosticsString(num, num42).SetValue($"CloseSell.{num54 + 1}(pt)").Color(aliceBlue);
			for (int num58 = 0; num58 < fastCount; num58++)
			{
				res.CloseGapSellPt[num58][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num58 * 2, format2).Color(color);
				res.CloseGapSellPtAv[num58][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num58 * 2, format2).Color(color);
			}
			if (vm.NormalizedGap)
			{
				num++;
				visual.AddDiagnosticsString(num, num42).SetValue($"OpenBuyNorm.{num54 + 1}(pt)").Color(aliceBlue);
				for (int num59 = 0; num59 < fastCount; num59++)
				{
					res.OpenGapBuyNorm[num59][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num59 * 2, format2).Color(color);
					res.OpenGapBuyNormAv[num59][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num59 * 2, format2).Color(color);
				}
				num++;
				visual.AddDiagnosticsString(num, num42).SetValue($"OpenSellNorm.{num54 + 1}(pt)").Color(aliceBlue);
				for (int num60 = 0; num60 < fastCount; num60++)
				{
					res.OpenGapSellNorm[num60][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num60 * 2, format2).Color(color);
					res.OpenGapSellNormAv[num60][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num60 * 2, format2).Color(color);
				}
				num++;
				visual.AddDiagnosticsString(num, num42).SetValue($"CloseBuyNorm.{num54 + 1}(pt)").Color(aliceBlue);
				for (int num61 = 0; num61 < fastCount; num61++)
				{
					res.CloseGapBuyNorm[num61][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num61 * 2, format2).Color(color);
					res.CloseGapBuyNormAv[num61][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num61 * 2, format2).Color(color);
				}
				num++;
				visual.AddDiagnosticsString(num, num42).SetValue($"CloseSellNorm.{num54 + 1}(pt)").Color(aliceBlue);
				for (int num62 = 0; num62 < fastCount; num62++)
				{
					res.CloseGapSellNorm[num62][num54] = visual.AddDiagnosticsDouble(num, num42 + 1 + num62 * 2, format2).Color(color);
					res.CloseGapSellNormAv[num62][num54] = visual.AddDiagnosticsDouble(num, num42 + 2 + num62 * 2, format2).Color(color);
				}
			}
		}
	}

	public static AlgoLatencyDiagnosticsSetters Configure(int digits, int slotsCount, int fastCount, int signalCount, int slowCount, TradeVisualizer visual, AlgoLatencyVisualModel vm)
	{
		AlgoLatencyDiagnosticsSetters algoLatencyDiagnosticsSetters = new AlgoLatencyDiagnosticsSetters(slotsCount, fastCount, signalCount, slowCount);
		Configure(algoLatencyDiagnosticsSetters, digits, slotsCount, fastCount, signalCount, slowCount, visual, vm);
		return algoLatencyDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime;
	}
}
