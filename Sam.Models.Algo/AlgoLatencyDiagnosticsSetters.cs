using System;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Sam.Controls;

namespace Sam.Models.Algo;

public class AlgoLatencyDiagnosticsSetters : ITradeVisualizerDiagnosticsSetters, ITradeVisualizerDebugData
{
	public DiagnosticsDoubleValue[] FastBid { get; set; }

	public DiagnosticsDoubleValue[] FastAsk { get; set; }

	public DiagnosticsIntValue[] FastSpreadPt { get; set; }

	public DiagnosticsIntValue[] FastSpreadAvPt { get; set; }

	public DiagnosticsDateTimeValue[] FastTime { get; set; }

	public DiagnosticsStringValue[] FastPingMs { get; set; }

	public DiagnosticsIntValue[] FastLeverage { get; set; }

	public DiagnosticsDoubleValue[] FastBidDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] FastAskDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] FastBidMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] FastAskMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] FastVolatilityPt { get; set; }

	public DiagnosticsDoubleValue[] SignalBid { get; set; }

	public DiagnosticsDoubleValue[] SignalAsk { get; set; }

	public DiagnosticsIntValue[] SignalSpreadPt { get; set; }

	public DiagnosticsIntValue[] SignalSpreadAvPt { get; set; }

	public DiagnosticsDateTimeValue[] SignalTime { get; set; }

	public DiagnosticsStringValue[] SignalPingMs { get; set; }

	public DiagnosticsIntValue[] SignalLeverage { get; set; }

	public DiagnosticsDoubleValue[] SignalBidDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] SignalAskDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] SignalBidMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] SignalAskMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] SignalVolatilityPt { get; set; }

	public DiagnosticsDoubleValue[] SlowBid { get; set; }

	public DiagnosticsDoubleValue[] SlowAsk { get; set; }

	public DiagnosticsIntValue[] SlowSpreadPt { get; set; }

	public DiagnosticsIntValue[] SlowSpreadAvPt { get; set; }

	public DiagnosticsDateTimeValue[] SlowTime { get; set; }

	public DiagnosticsStringValue[] SlowPingMs { get; set; }

	public DiagnosticsIntValue[] SlowLeverage { get; set; }

	public DiagnosticsDoubleValue[] SlowBidDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] SlowAskDeviationPt { get; set; }

	public DiagnosticsDoubleValue[] SlowBidMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] SlowAskMomentumPt { get; set; }

	public DiagnosticsDoubleValue[] SlowVolatilityPt { get; set; }

	public DiagnosticsDoubleValue[][] ShiftedFastBid { get; set; }

	public DiagnosticsDoubleValue[][] ShiftedFastAsk { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapBuyPt { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapSellPt { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapBuyPt { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapSellPt { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapBuyNorm { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapSellNorm { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapBuyNorm { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapSellNorm { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapBuyPtAv { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapSellPtAv { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapBuyPtAv { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapSellPtAv { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapBuyNormAv { get; set; }

	public DiagnosticsDoubleValue[][] OpenGapSellNormAv { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapBuyNormAv { get; set; }

	public DiagnosticsDoubleValue[][] CloseGapSellNormAv { get; set; }

	public DiagnosticsEnumValue<LatencyMode>[] SlotMode { get; set; }

	public DiagnosticsDoubleValue[] SlotOrderVolume1 { get; set; }

	public DiagnosticsDoubleValue[] SlotOrderVolume2 { get; set; }

	public DiagnosticsIntValue[] SlotSessionBalancePt { get; set; }

	public DiagnosticsIntValue[] SlotOpportunityInitialBalancePt { get; set; }

	public DiagnosticsIntValue[] SlotFloatingProfitPt { get; set; }

	public DiagnosticsIntValue[] SlotHiddenProfitPt { get; set; }

	public DiagnosticsDoubleValue[] SlotHiddenProfitNormalized { get; set; }

	public DiagnosticsDoubleValue[] SlotNextVolume1 { get; set; }

	public DiagnosticsDoubleValue[] SlotNextVolume2 { get; set; }

	public DiagnosticsEnumValue<LatencySignalBroker>[] SlotSignalBroker { get; set; }

	public DiagnosticsIntValue[] SlotKeepHedgeOpenedCounter { get; set; }

	public DiagnosticsIntValue SessionProfitPt { get; set; }

	public DiagnosticsIntValue InitialBalancePt { get; set; }

	public DiagnosticsIntValue CurrentEquityPt { get; set; }

	public DiagnosticsIntValue MaximumDrawdownPt { get; set; }

	public DiagnosticsIntValue DrawdownThresholdPt { get; set; }

	public DiagnosticsDoubleValue LiveEquity1 { get; set; }

	public DiagnosticsDoubleValue LiveEquity2 { get; set; }

	public DiagnosticsIntValue Opportunities1 { get; set; }

	public DiagnosticsIntValue Opportunities2 { get; set; }

	public DiagnosticsIntValue Toxic1 { get; set; }

	public DiagnosticsIntValue Toxic2 { get; set; }

	public DiagnosticsIntValue Positions1 { get; set; }

	public DiagnosticsIntValue Positions2 { get; set; }

	public DiagnosticsDateTimeValue CurrentTime { get; set; }

	public DiagnosticsDateTimeValue CurrentDate { get; set; }

	public DiagnosticsIntValue ConnectorNo { get; set; }

	public DiagnosticsStringValue Type { get; set; }

	public DiagnosticsIntValue QueueSize { get; set; }

	public DiagnosticsDoubleValue TicksDelayMs { get; set; }

	protected static T[][] Create2D<T>(int fastCount, int signalCount, int slowCount)
	{
		int num = ((signalCount > 0) ? signalCount : slowCount);
		T[][] array = new T[fastCount][];
		for (int i = 0; i < fastCount; i++)
		{
			array[i] = new T[num];
		}
		return array;
	}

	public AlgoLatencyDiagnosticsSetters(int slotsCount, int fastCount, int signalCount, int slowCount)
	{
		FastBid = new DiagnosticsDoubleValue[fastCount];
		FastAsk = new DiagnosticsDoubleValue[fastCount];
		FastSpreadPt = new DiagnosticsIntValue[fastCount];
		FastSpreadAvPt = new DiagnosticsIntValue[fastCount];
		FastTime = new DiagnosticsDateTimeValue[fastCount];
		FastPingMs = new DiagnosticsStringValue[fastCount];
		FastLeverage = new DiagnosticsIntValue[fastCount];
		FastBidDeviationPt = new DiagnosticsDoubleValue[fastCount];
		FastAskDeviationPt = new DiagnosticsDoubleValue[fastCount];
		FastBidMomentumPt = new DiagnosticsDoubleValue[fastCount];
		FastAskMomentumPt = new DiagnosticsDoubleValue[fastCount];
		FastVolatilityPt = new DiagnosticsDoubleValue[fastCount];
		SignalBid = new DiagnosticsDoubleValue[signalCount];
		SignalAsk = new DiagnosticsDoubleValue[signalCount];
		SignalSpreadPt = new DiagnosticsIntValue[signalCount];
		SignalSpreadAvPt = new DiagnosticsIntValue[signalCount];
		SignalTime = new DiagnosticsDateTimeValue[signalCount];
		SignalPingMs = new DiagnosticsStringValue[signalCount];
		SignalLeverage = new DiagnosticsIntValue[signalCount];
		SignalBidDeviationPt = new DiagnosticsDoubleValue[signalCount];
		SignalAskDeviationPt = new DiagnosticsDoubleValue[signalCount];
		SignalBidMomentumPt = new DiagnosticsDoubleValue[signalCount];
		SignalAskMomentumPt = new DiagnosticsDoubleValue[signalCount];
		SignalVolatilityPt = new DiagnosticsDoubleValue[signalCount];
		SlowBid = new DiagnosticsDoubleValue[slowCount];
		SlowAsk = new DiagnosticsDoubleValue[slowCount];
		SlowSpreadPt = new DiagnosticsIntValue[slowCount];
		SlowSpreadAvPt = new DiagnosticsIntValue[slowCount];
		SlowTime = new DiagnosticsDateTimeValue[slowCount];
		SlowPingMs = new DiagnosticsStringValue[slowCount];
		SlowLeverage = new DiagnosticsIntValue[slowCount];
		SlowBidDeviationPt = new DiagnosticsDoubleValue[slowCount];
		SlowAskDeviationPt = new DiagnosticsDoubleValue[slowCount];
		SlowBidMomentumPt = new DiagnosticsDoubleValue[slowCount];
		SlowAskMomentumPt = new DiagnosticsDoubleValue[slowCount];
		SlowVolatilityPt = new DiagnosticsDoubleValue[slowCount];
		ShiftedFastBid = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		ShiftedFastAsk = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapBuyPt = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapSellPt = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapBuyPt = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapSellPt = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapBuyNorm = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapSellNorm = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapBuyNorm = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapSellNorm = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapBuyPtAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapSellPtAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapBuyPtAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapSellPtAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapBuyNormAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		OpenGapSellNormAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapBuyNormAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		CloseGapSellNormAv = Create2D<DiagnosticsDoubleValue>(fastCount, signalCount, slowCount);
		SlotMode = new DiagnosticsEnumValue<LatencyMode>[slotsCount];
		SlotOrderVolume1 = new DiagnosticsDoubleValue[slotsCount];
		SlotOrderVolume2 = new DiagnosticsDoubleValue[slotsCount];
		SlotSessionBalancePt = new DiagnosticsIntValue[slotsCount];
		SlotOpportunityInitialBalancePt = new DiagnosticsIntValue[slotsCount];
		SlotFloatingProfitPt = new DiagnosticsIntValue[slotsCount];
		SlotHiddenProfitPt = new DiagnosticsIntValue[slotsCount];
		SlotHiddenProfitNormalized = new DiagnosticsDoubleValue[slotsCount];
		SlotNextVolume1 = new DiagnosticsDoubleValue[slotsCount];
		SlotNextVolume2 = new DiagnosticsDoubleValue[slotsCount];
		SlotSignalBroker = new DiagnosticsEnumValue<LatencySignalBroker>[slotsCount];
		SlotKeepHedgeOpenedCounter = new DiagnosticsIntValue[slotsCount];
	}

	public void SetValues(ITradeVisualizerDiagnosticsData _data)
	{
		if (!(_data is AlgoLatencyDiagnostics algoLatencyDiagnostics))
		{
			return;
		}
		for (int i = 0; i < FastAsk.Length; i++)
		{
			FastBid[i].Value = algoLatencyDiagnostics.FastBid[i];
			FastAsk[i].Value = algoLatencyDiagnostics.FastAsk[i];
			FastSpreadPt[i].Value = algoLatencyDiagnostics.FastSpreadPt[i];
			FastSpreadAvPt[i].Value = algoLatencyDiagnostics.FastSpreadAvPt[i];
			FastTime[i].Value = algoLatencyDiagnostics.FastTime[i];
			FastPingMs[i].Value = algoLatencyDiagnostics.FastPingMs[i];
			FastLeverage[i].Value = algoLatencyDiagnostics.FastLeverage[i];
			if (FastBidDeviationPt[i] != null)
			{
				FastBidDeviationPt[i].Value = algoLatencyDiagnostics.FastBidDeviationPt[i];
				FastAskDeviationPt[i].Value = algoLatencyDiagnostics.FastAskDeviationPt[i];
			}
			if (FastBidMomentumPt[i] != null)
			{
				FastBidMomentumPt[i].Value = algoLatencyDiagnostics.FastBidMomentumPt[i];
				FastAskMomentumPt[i].Value = algoLatencyDiagnostics.FastAskMomentumPt[i];
			}
			if (FastVolatilityPt[i] != null)
			{
				FastVolatilityPt[i].Value = algoLatencyDiagnostics.FastVolatilityPt[i];
			}
		}
		for (int j = 0; j < SignalAsk.Length; j++)
		{
			SignalBid[j].Value = algoLatencyDiagnostics.SignalBid[j];
			SignalAsk[j].Value = algoLatencyDiagnostics.SignalAsk[j];
			SignalSpreadPt[j].Value = algoLatencyDiagnostics.SignalSpreadPt[j];
			SignalSpreadAvPt[j].Value = algoLatencyDiagnostics.SignalSpreadAvPt[j];
			SignalTime[j].Value = algoLatencyDiagnostics.SignalTime[j];
			SignalPingMs[j].Value = algoLatencyDiagnostics.SignalPingMs[j];
			SignalLeverage[j].Value = algoLatencyDiagnostics.SignalLeverage[j];
			if (SignalBidDeviationPt[j] != null)
			{
				SignalBidDeviationPt[j].Value = algoLatencyDiagnostics.SignalBidDeviationPt[j];
				SignalAskDeviationPt[j].Value = algoLatencyDiagnostics.SignalAskDeviationPt[j];
			}
			if (SignalBidMomentumPt[j] != null)
			{
				SignalBidMomentumPt[j].Value = algoLatencyDiagnostics.SignalBidMomentumPt[j];
				SignalAskMomentumPt[j].Value = algoLatencyDiagnostics.SignalAskMomentumPt[j];
			}
			if (SignalVolatilityPt[j] != null)
			{
				SignalVolatilityPt[j].Value = algoLatencyDiagnostics.SignalVolatilityPt[j];
			}
		}
		for (int k = 0; k < SlowAsk.Length; k++)
		{
			SlowBid[k].Value = algoLatencyDiagnostics.SlowBid[k];
			SlowAsk[k].Value = algoLatencyDiagnostics.SlowAsk[k];
			SlowSpreadPt[k].Value = algoLatencyDiagnostics.SlowSpreadPt[k];
			SlowSpreadAvPt[k].Value = algoLatencyDiagnostics.SlowSpreadAvPt[k];
			SlowTime[k].Value = algoLatencyDiagnostics.SlowTime[k];
			SlowPingMs[k].Value = algoLatencyDiagnostics.SlowPingMs[k];
			SlowLeverage[k].Value = algoLatencyDiagnostics.SlowLeverage[k];
			if (SlowBidDeviationPt[k] != null)
			{
				SlowBidDeviationPt[k].Value = algoLatencyDiagnostics.SlowBidDeviationPt[k];
				SlowAskDeviationPt[k].Value = algoLatencyDiagnostics.SlowAskDeviationPt[k];
			}
			if (SlowBidMomentumPt[k] != null)
			{
				SlowBidMomentumPt[k].Value = algoLatencyDiagnostics.SlowBidMomentumPt[k];
				SlowAskMomentumPt[k].Value = algoLatencyDiagnostics.SlowAskMomentumPt[k];
			}
			if (SlowVolatilityPt[k] != null)
			{
				SlowVolatilityPt[k].Value = algoLatencyDiagnostics.SlowVolatilityPt[k];
			}
		}
		for (int l = 0; l < ShiftedFastAsk.Length; l++)
		{
			for (int m = 0; m < ShiftedFastAsk[l].Length; m++)
			{
				ShiftedFastBid[l][m].Value = algoLatencyDiagnostics.ShiftedFastBid[l][m];
				ShiftedFastAsk[l][m].Value = algoLatencyDiagnostics.ShiftedFastAsk[l][m];
				OpenGapBuyPt[l][m].Value = algoLatencyDiagnostics.OpenGapBuyPt[l][m];
				OpenGapSellPt[l][m].Value = algoLatencyDiagnostics.OpenGapSellPt[l][m];
				CloseGapBuyPt[l][m].Value = algoLatencyDiagnostics.CloseGapBuyPt[l][m];
				CloseGapSellPt[l][m].Value = algoLatencyDiagnostics.CloseGapSellPt[l][m];
				if (OpenGapBuyNorm[l][m] != null)
				{
					OpenGapBuyNorm[l][m].Value = algoLatencyDiagnostics.OpenGapBuyNorm[l][m];
					OpenGapSellNorm[l][m].Value = algoLatencyDiagnostics.OpenGapSellNorm[l][m];
					CloseGapBuyNorm[l][m].Value = algoLatencyDiagnostics.CloseGapBuyNorm[l][m];
					CloseGapSellNorm[l][m].Value = algoLatencyDiagnostics.CloseGapSellNorm[l][m];
				}
				OpenGapBuyPtAv[l][m].Value = algoLatencyDiagnostics.OpenGapBuyPtAv[l][m];
				OpenGapSellPtAv[l][m].Value = algoLatencyDiagnostics.OpenGapSellPtAv[l][m];
				CloseGapBuyPtAv[l][m].Value = algoLatencyDiagnostics.CloseGapBuyPtAv[l][m];
				CloseGapSellPtAv[l][m].Value = algoLatencyDiagnostics.CloseGapSellPtAv[l][m];
				if (OpenGapBuyNormAv[l][m] != null)
				{
					OpenGapBuyNormAv[l][m].Value = algoLatencyDiagnostics.OpenGapBuyNormAv[l][m];
					OpenGapSellNormAv[l][m].Value = algoLatencyDiagnostics.OpenGapSellNormAv[l][m];
					CloseGapBuyNormAv[l][m].Value = algoLatencyDiagnostics.CloseGapBuyNormAv[l][m];
					CloseGapSellNormAv[l][m].Value = algoLatencyDiagnostics.CloseGapSellNormAv[l][m];
				}
			}
		}
		for (int n = 0; n < SlotSessionBalancePt.Length; n++)
		{
			SlotMode[n].Value = algoLatencyDiagnostics.SlotMode[n];
			SlotSignalBroker[n].Value = algoLatencyDiagnostics.SlotSignalBroker[n];
			SlotKeepHedgeOpenedCounter[n].Value = algoLatencyDiagnostics.SlotKeepHedgeOpenedCounter[n];
			SlotOrderVolume1[n].Value = algoLatencyDiagnostics.SlotOrderVolume1[n];
			SlotOrderVolume2[n].Value = algoLatencyDiagnostics.SlotOrderVolume2[n];
			SlotSessionBalancePt[n].Value = algoLatencyDiagnostics.SlotSessionBalancePt[n];
			SlotOpportunityInitialBalancePt[n].Value = algoLatencyDiagnostics.SlotOpportunityInitialBalancePt[n];
			SlotFloatingProfitPt[n].Value = algoLatencyDiagnostics.SlotFloatingProfitPt[n];
			SlotHiddenProfitPt[n].Value = algoLatencyDiagnostics.SlotHiddenProfitPt[n];
			if (SlotHiddenProfitNormalized[n] != null)
			{
				SlotHiddenProfitNormalized[n].Value = algoLatencyDiagnostics.SlotHiddenProfitNormalized[n];
			}
			SlotNextVolume1[n].Value = algoLatencyDiagnostics.SlotNextVolume1[n];
			SlotNextVolume2[n].Value = algoLatencyDiagnostics.SlotNextVolume2[n];
		}
		SessionProfitPt.Value = algoLatencyDiagnostics.SessionProfitPt;
		InitialBalancePt.Value = algoLatencyDiagnostics.InitialBalancePt;
		CurrentEquityPt.Value = algoLatencyDiagnostics.CurrentEquityPt;
		MaximumDrawdownPt.Value = algoLatencyDiagnostics.MaximumDrawdownPt;
		DrawdownThresholdPt.Value = algoLatencyDiagnostics.DrawdownThresholdPt;
		LiveEquity1.Value = algoLatencyDiagnostics.LiveEquity1;
		LiveEquity2.Value = algoLatencyDiagnostics.LiveEquity2;
		Opportunities1.Value = algoLatencyDiagnostics.Opportunities1;
		Opportunities2.Value = algoLatencyDiagnostics.Opportunities2;
		Toxic1.Value = algoLatencyDiagnostics.Toxic1;
		Toxic2.Value = algoLatencyDiagnostics.Toxic2;
		Positions1.Value = algoLatencyDiagnostics.Positions1;
		Positions2.Value = algoLatencyDiagnostics.Positions2;
		CurrentTime.Value = algoLatencyDiagnostics.CurrentTime;
		CurrentDate.Value = algoLatencyDiagnostics.CurrentTime;
		ConnectorNo.Value = algoLatencyDiagnostics.ConnectorNo;
		Type.Value = algoLatencyDiagnostics.Type.ToString();
		QueueSize.Value = algoLatencyDiagnostics.QueueSize;
		TicksDelayMs.Value = algoLatencyDiagnostics.TicksDelayMs;
	}

	public static void Clone(AlgoLatencyDiagnosticsSetters source, AlgoLatencyDiagnosticsSetters destination)
	{
		destination.SessionProfitPt = source.SessionProfitPt.Clone();
		destination.InitialBalancePt = source.InitialBalancePt.Clone();
		destination.CurrentEquityPt = source.CurrentEquityPt.Clone();
		destination.MaximumDrawdownPt = source.MaximumDrawdownPt.Clone();
		destination.DrawdownThresholdPt = source.DrawdownThresholdPt.Clone();
		destination.LiveEquity1 = source.LiveEquity1.Clone();
		destination.LiveEquity2 = source.LiveEquity2.Clone();
		destination.Opportunities1 = source.Opportunities1.Clone();
		destination.Opportunities2 = source.Opportunities2.Clone();
		destination.Toxic1 = source.Toxic1.Clone();
		destination.Toxic2 = source.Toxic2.Clone();
		destination.Positions1 = source.Positions1.Clone();
		destination.Positions2 = source.Positions2.Clone();
		destination.CurrentTime = source.CurrentTime.Clone();
		destination.CurrentDate = source.CurrentDate.Clone();
		destination.ConnectorNo = source.ConnectorNo.Clone();
		destination.Type = source.Type.Clone();
		destination.QueueSize = source.QueueSize.Clone();
		destination.TicksDelayMs = source.TicksDelayMs.Clone();
		for (int i = 0; i < destination.FastAsk.Length; i++)
		{
			destination.FastBid[i] = source.FastBid[i].Clone();
			destination.FastAsk[i] = source.FastAsk[i].Clone();
			destination.FastSpreadPt[i] = source.FastSpreadPt[i].Clone();
			destination.FastSpreadAvPt[i] = source.FastSpreadAvPt[i].Clone();
			destination.FastTime[i] = source.FastTime[i].Clone();
			destination.FastPingMs[i] = source.FastPingMs[i].Clone();
			destination.FastLeverage[i] = source.FastLeverage[i].Clone();
			if (source.FastBidDeviationPt[i] != null)
			{
				destination.FastBidDeviationPt[i] = source.FastBidDeviationPt[i].Clone();
				destination.FastAskDeviationPt[i] = source.FastAskDeviationPt[i].Clone();
			}
			if (source.FastBidMomentumPt[i] != null)
			{
				destination.FastBidMomentumPt[i] = source.FastBidMomentumPt[i].Clone();
				destination.FastAskMomentumPt[i] = source.FastAskMomentumPt[i].Clone();
			}
			if (source.FastVolatilityPt[i] != null)
			{
				destination.FastVolatilityPt[i] = source.FastVolatilityPt[i].Clone();
			}
		}
		for (int j = 0; j < destination.SignalAsk.Length; j++)
		{
			destination.SignalBid[j] = source.SignalBid[j].Clone();
			destination.SignalAsk[j] = source.SignalAsk[j].Clone();
			destination.SignalSpreadPt[j] = source.SignalSpreadPt[j].Clone();
			destination.SignalSpreadAvPt[j] = source.SignalSpreadAvPt[j].Clone();
			destination.SignalTime[j] = source.SignalTime[j].Clone();
			destination.SignalPingMs[j] = source.SignalPingMs[j].Clone();
			destination.SignalLeverage[j] = source.SignalLeverage[j].Clone();
			if (source.SignalBidDeviationPt[j] != null)
			{
				destination.SignalBidDeviationPt[j] = source.SignalBidDeviationPt[j].Clone();
				destination.SignalAskDeviationPt[j] = source.SignalAskDeviationPt[j].Clone();
			}
			if (source.SignalBidMomentumPt[j] != null)
			{
				destination.SignalBidMomentumPt[j] = source.SignalBidMomentumPt[j].Clone();
				destination.SignalAskMomentumPt[j] = source.SignalAskMomentumPt[j].Clone();
			}
			if (source.SignalVolatilityPt[j] != null)
			{
				destination.SignalVolatilityPt[j] = source.SignalVolatilityPt[j].Clone();
			}
		}
		for (int k = 0; k < destination.SlowAsk.Length; k++)
		{
			destination.SlowBid[k] = source.SlowBid[k].Clone();
			destination.SlowAsk[k] = source.SlowAsk[k].Clone();
			destination.SlowSpreadPt[k] = source.SlowSpreadPt[k].Clone();
			destination.SlowSpreadAvPt[k] = source.SlowSpreadAvPt[k].Clone();
			destination.SlowTime[k] = source.SlowTime[k].Clone();
			destination.SlowPingMs[k] = source.SlowPingMs[k].Clone();
			destination.SlowLeverage[k] = source.SlowLeverage[k].Clone();
			if (source.SlowBidDeviationPt[k] != null)
			{
				destination.SlowBidDeviationPt[k] = source.SlowBidDeviationPt[k].Clone();
				destination.SlowAskDeviationPt[k] = source.SlowAskDeviationPt[k].Clone();
			}
			if (source.SlowBidMomentumPt[k] != null)
			{
				destination.SlowBidMomentumPt[k] = source.SlowBidMomentumPt[k].Clone();
				destination.SlowAskMomentumPt[k] = source.SlowAskMomentumPt[k].Clone();
			}
			if (source.SlowVolatilityPt[k] != null)
			{
				destination.SlowVolatilityPt[k] = source.SlowVolatilityPt[k].Clone();
			}
		}
		for (int l = 0; l < destination.ShiftedFastAsk.Length; l++)
		{
			for (int m = 0; m < destination.ShiftedFastAsk[l].Length; m++)
			{
				destination.ShiftedFastBid[l][m] = source.ShiftedFastBid[l][m].Clone();
				destination.ShiftedFastAsk[l][m] = source.ShiftedFastAsk[l][m].Clone();
				destination.OpenGapBuyPt[l][m] = source.OpenGapBuyPt[l][m].Clone();
				destination.OpenGapSellPt[l][m] = source.OpenGapSellPt[l][m].Clone();
				destination.CloseGapBuyPt[l][m] = source.CloseGapBuyPt[l][m].Clone();
				destination.CloseGapSellPt[l][m] = source.CloseGapSellPt[l][m].Clone();
				if (source.OpenGapBuyNorm[l][m] != null)
				{
					destination.OpenGapBuyNorm[l][m] = source.OpenGapBuyNorm[l][m].Clone();
					destination.OpenGapSellNorm[l][m] = source.OpenGapSellNorm[l][m].Clone();
					destination.CloseGapBuyNorm[l][m] = source.CloseGapBuyNorm[l][m].Clone();
					destination.CloseGapSellNorm[l][m] = source.CloseGapSellNorm[l][m].Clone();
				}
				destination.OpenGapBuyPtAv[l][m] = source.OpenGapBuyPtAv[l][m].Clone();
				destination.OpenGapSellPtAv[l][m] = source.OpenGapSellPtAv[l][m].Clone();
				destination.CloseGapBuyPtAv[l][m] = source.CloseGapBuyPtAv[l][m].Clone();
				destination.CloseGapSellPtAv[l][m] = source.CloseGapSellPtAv[l][m].Clone();
				if (source.OpenGapBuyNormAv[l][m] != null)
				{
					destination.OpenGapBuyNormAv[l][m] = source.OpenGapBuyNormAv[l][m].Clone();
					destination.OpenGapSellNormAv[l][m] = source.OpenGapSellNormAv[l][m].Clone();
					destination.CloseGapBuyNormAv[l][m] = source.CloseGapBuyNormAv[l][m].Clone();
					destination.CloseGapSellNormAv[l][m] = source.CloseGapSellNormAv[l][m].Clone();
				}
			}
		}
		for (int n = 0; n < destination.SlotSessionBalancePt.Length; n++)
		{
			destination.SlotSessionBalancePt[n] = source.SlotSessionBalancePt[n].Clone();
			destination.SlotOpportunityInitialBalancePt[n] = source.SlotOpportunityInitialBalancePt[n].Clone();
			destination.SlotFloatingProfitPt[n] = source.SlotFloatingProfitPt[n].Clone();
			destination.SlotHiddenProfitPt[n] = source.SlotHiddenProfitPt[n].Clone();
			if (source.SlotHiddenProfitNormalized[n] != null)
			{
				destination.SlotHiddenProfitNormalized[n] = source.SlotHiddenProfitNormalized[n].Clone();
			}
			destination.SlotOrderVolume1[n] = source.SlotOrderVolume1[n].Clone();
			destination.SlotOrderVolume2[n] = source.SlotOrderVolume2[n].Clone();
			destination.SlotMode[n] = source.SlotMode[n].Clone();
			destination.SlotSignalBroker[n] = source.SlotSignalBroker[n].Clone();
			destination.SlotKeepHedgeOpenedCounter[n] = source.SlotKeepHedgeOpenedCounter[n].Clone();
			destination.SlotNextVolume1[n] = source.SlotNextVolume1[n].Clone();
			destination.SlotNextVolume2[n] = source.SlotNextVolume2[n].Clone();
		}
	}

	public ITradeVisualizerDiagnosticsSetters Clone()
	{
		AlgoLatencyDiagnosticsSetters algoLatencyDiagnosticsSetters = new AlgoLatencyDiagnosticsSetters(SlotSessionBalancePt.Length, FastAsk.Length, SignalAsk.Length, SlowAsk.Length);
		Clone(this, algoLatencyDiagnosticsSetters);
		return algoLatencyDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime.Value ?? DateTime.MinValue;
	}

	public void ConfigureDebug(TradeVisualizer visual)
	{
		visual.AddDebugColumn("Current Time", this, "CurrentTime");
		visual.AddDebugColumn("Type", this, "Type");
		visual.AddDebugColumn("ConnectorNo", this, "ConnectorNo");
		for (int i = 0; i < FastBid.Length; i++)
		{
			visual.AddDebugColumn($"Fast{i + 1}Bid", this, "FastBid", i);
			visual.AddDebugColumn($"Fast{i + 1}Ask", this, "FastAsk", i);
			visual.AddDebugColumn($"Fast{i + 1}SpreadPt", this, "FastSpreadPt", i);
			visual.AddDebugColumn($"Fast{i + 1}SpreadAvPt", this, "FastSpreadAvPt", i);
			visual.AddDebugColumn($"Fast{i + 1}Time", this, "FastTime", i);
			visual.AddDebugColumn($"Fast{i + 1}PingMs", this, "FastPingMs", i);
			visual.AddDebugColumn($"Fast{i + 1}Leverage", this, "FastLeverage", i);
			if (FastBidDeviationPt[i] != null)
			{
				visual.AddDebugColumn($"Fast{i + 1}BidDeviationPt", this, "FastBidDeviationPt", i);
				visual.AddDebugColumn($"Fast{i + 1}AskDeviationPt", this, "FastAskDeviationPt", i);
			}
			if (FastBidMomentumPt[i] != null)
			{
				visual.AddDebugColumn($"Fast{i + 1}BidMomentumPt", this, "FastBidMomentumPt", i);
				visual.AddDebugColumn($"Fast{i + 1}AskMomentumPt", this, "FastAskMomentumPt", i);
			}
			if (FastVolatilityPt[i] != null)
			{
				visual.AddDebugColumn($"Fast{i + 1}VolatilityPt", this, "FastVolatilityPt", i);
			}
		}
		for (int j = 0; j < SignalBid.Length; j++)
		{
			visual.AddDebugColumn($"Signal{j + 1}Bid", this, "SignalBid", j);
			visual.AddDebugColumn($"Signal{j + 1}Ask", this, "SignalAsk", j);
			visual.AddDebugColumn($"Signal{j + 1}SpreadPt", this, "SignalSpreadPt", j);
			visual.AddDebugColumn($"Signal{j + 1}SpreadAvPt", this, "SignalSpreadAvPt", j);
			visual.AddDebugColumn($"Signal{j + 1}Time", this, "SignalTime", j);
			visual.AddDebugColumn($"Signal{j + 1}PingMs", this, "SignalPingMs", j);
			visual.AddDebugColumn($"Signal{j + 1}Leverage", this, "SignalLeverage", j);
			if (SignalBidDeviationPt[j] != null)
			{
				visual.AddDebugColumn($"Signal{j + 1}BidDeviationPt", this, "SignalBidDeviationPt", j);
				visual.AddDebugColumn($"Signal{j + 1}AskDeviationPt", this, "SignalAskDeviationPt", j);
			}
			if (SignalBidMomentumPt[j] != null)
			{
				visual.AddDebugColumn($"Signal{j + 1}BidMomentumPt", this, "SignalBidMomentumPt", j);
				visual.AddDebugColumn($"Signal{j + 1}AskMomentumPt", this, "SignalAskMomentumPt", j);
			}
			if (SignalVolatilityPt[j] != null)
			{
				visual.AddDebugColumn($"Signal{j + 1}VolatilityPt", this, "SignalVolatilityPt", j);
			}
		}
		for (int k = 0; k < SlowBid.Length; k++)
		{
			visual.AddDebugColumn($"Slow{k + 1}Bid", this, "SlowBid", k);
			visual.AddDebugColumn($"Slow{k + 1}Ask", this, "SlowAsk", k);
			visual.AddDebugColumn($"Slow{k + 1}SpreadPt", this, "SlowSpreadPt", k);
			visual.AddDebugColumn($"Slow{k + 1}SpreadAvPt", this, "SlowSpreadAvPt", k);
			visual.AddDebugColumn($"Slow{k + 1}Time", this, "SlowTime", k);
			visual.AddDebugColumn($"Slow{k + 1}PingMs", this, "SlowPingMs", k);
			visual.AddDebugColumn($"Slow{k + 1}Leverage", this, "SlowLeverage", k);
			if (SlowBidDeviationPt[k] != null)
			{
				visual.AddDebugColumn($"Slow{k + 1}BidDeviationPt", this, "SlowBidDeviationPt", k);
				visual.AddDebugColumn($"Slow{k + 1}AskDeviationPt", this, "SlowAskDeviationPt", k);
			}
			if (SlowBidMomentumPt[k] != null)
			{
				visual.AddDebugColumn($"Slow{k + 1}BidMomentumPt", this, "SlowBidMomentumPt", k);
				visual.AddDebugColumn($"Slow{k + 1}AskMomentumPt", this, "SlowAskMomentumPt", k);
			}
			if (SlowVolatilityPt[k] != null)
			{
				visual.AddDebugColumn($"Slow{k + 1}VolatilityPt", this, "SlowVolatilityPt", k);
			}
		}
		for (int l = 0; l < OpenGapBuyPt.Length; l++)
		{
			for (int m = 0; m < OpenGapBuyPt[l].Length; m++)
			{
				visual.AddDebugColumn($"ShiftedFastBid{l + 1}-{m + 1}", this, "ShiftedFastBid", l, m);
				visual.AddDebugColumn($"ShiftedFastAsk{l + 1}-{m + 1}", this, "ShiftedFastAsk", l, m);
				visual.AddDebugColumn($"OpenGapBuyPt{l + 1}-{m + 1}", this, "OpenGapBuyPt", l, m);
				visual.AddDebugColumn($"OpenGapSellPt{l + 1}-{m + 1}", this, "OpenGapSellPt", l, m);
				visual.AddDebugColumn($"CloseGapBuyPt{l + 1}-{m + 1}", this, "CloseGapBuyPt", l, m);
				visual.AddDebugColumn($"CloseGapSellPt{l + 1}-{m + 1}", this, "CloseGapSellPt", l, m);
				if (OpenGapBuyNorm[l][m] != null)
				{
					visual.AddDebugColumn($"OpenGapBuyNorm{l + 1}-{m + 1}", this, "OpenGapBuyNorm", l, m);
					visual.AddDebugColumn($"OpenGapSellNorm{l + 1}-{m + 1}", this, "OpenGapSellNorm", l, m);
					visual.AddDebugColumn($"CloseGapBuyNorm{l + 1}-{m + 1}", this, "CloseGapBuyNorm", l, m);
					visual.AddDebugColumn($"CloseGapSellNorm{l + 1}-{m + 1}", this, "CloseGapSellNorm", l, m);
				}
				visual.AddDebugColumn($"OpenGapBuyPtAv{l + 1}-{m + 1}", this, "OpenGapBuyPtAv", l, m);
				visual.AddDebugColumn($"OpenGapSellPtAv{l + 1}-{m + 1}", this, "OpenGapSellPtAv", l, m);
				visual.AddDebugColumn($"CloseGapBuyPtAv{l + 1}-{m + 1}", this, "CloseGapBuyPtAv", l, m);
				visual.AddDebugColumn($"CloseGapSellPtAv{l + 1}-{m + 1}", this, "CloseGapSellPtAv", l, m);
				if (OpenGapBuyNormAv[l][m] != null)
				{
					visual.AddDebugColumn($"OpenGapBuyNormAv{l + 1}-{m + 1}", this, "OpenGapBuyNormAv", l, m);
					visual.AddDebugColumn($"OpenGapSellNormAv{l + 1}-{m + 1}", this, "OpenGapSellNormAv", l, m);
					visual.AddDebugColumn($"CloseGapBuyNormAv{l + 1}-{m + 1}", this, "CloseGapBuyNormAv", l, m);
					visual.AddDebugColumn($"CloseGapSellNormAv{l + 1}-{m + 1}", this, "CloseGapSellNormAv", l, m);
				}
			}
		}
		for (int n = 0; n < SlotMode.Length; n++)
		{
			visual.AddDebugColumn($"Slot{n + 1}Mode", this, "SlotMode", n);
			visual.AddDebugColumn($"Slot{n + 1}OrderVolume1", this, "SlotOrderVolume1", n);
			visual.AddDebugColumn($"Slot{n + 1}OrderVolume2", this, "SlotOrderVolume2", n);
			visual.AddDebugColumn($"Slot{n + 1}SessionBalancePt", this, "SlotSessionBalancePt", n);
			visual.AddDebugColumn($"Slot{n + 1}OpportunityInitialBalancePt", this, "SlotOpportunityInitialBalancePt", n);
			visual.AddDebugColumn($"Slot{n + 1}FloatingProfitPt", this, "SlotFloatingProfitPt", n);
			visual.AddDebugColumn($"Slot{n + 1}HiddenProfitPt", this, "SlotHiddenProfitPt", n);
			if (SlotHiddenProfitNormalized[n] != null)
			{
				visual.AddDebugColumn($"Slot{n + 1}HiddenProfitNorm", this, "SlotHiddenProfitNormalized", n);
			}
			visual.AddDebugColumn($"Slot{n + 1}NextVolume1", this, "SlotNextVolume1", n);
			visual.AddDebugColumn($"Slot{n + 1}NextVolume2", this, "SlotNextVolume2", n);
			visual.AddDebugColumn($"Slot{n + 1}SignalBroker", this, "SlotSignalBroker", n);
			visual.AddDebugColumn($"Slot{n + 1}KeepHedgeOpenedCounter", this, "SlotKeepHedgeOpenedCounter", n);
		}
		visual.AddDebugColumn("SessionProfitPt", this, "SessionProfitPt");
		visual.AddDebugColumn("InitialBalancePt", this, "InitialBalancePt");
		visual.AddDebugColumn("CurrentEquityPt", this, "CurrentEquityPt");
		visual.AddDebugColumn("MaximumDrawdownPt", this, "MaximumDrawdownPt");
		visual.AddDebugColumn("DrawdownThresholdPt", this, "DrawdownThresholdPt");
		visual.AddDebugColumn("LiveEquity1", this, "LiveEquity1");
		visual.AddDebugColumn("LiveEquity2", this, "LiveEquity2");
		visual.AddDebugColumn("Opportunities1", this, "Opportunities1");
		visual.AddDebugColumn("Opportunities2", this, "Opportunities2");
		visual.AddDebugColumn("Toxic1", this, "Toxic1");
		visual.AddDebugColumn("Toxic2", this, "Toxic2");
		visual.AddDebugColumn("Positions1", this, "Positions1");
		visual.AddDebugColumn("Positions2", this, "Positions2");
	}
}
