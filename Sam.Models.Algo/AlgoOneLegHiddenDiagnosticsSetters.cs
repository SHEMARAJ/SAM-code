using System;
using Sam.Controls;

namespace Sam.Models.Algo;

public class AlgoOneLegHiddenDiagnosticsSetters(bool separateSignalProviders, int slotsCount) : ITradeVisualizerDebugData
{
	public DiagnosticsDoubleValue FastBid { get; set; }

	public DiagnosticsDoubleValue FastAsk { get; set; }

	public DiagnosticsIntValue FastSpreadPt { get; set; }

	public DiagnosticsIntValue FastSpreadAvPt { get; set; }

	public DiagnosticsDateTimeValue FastTime { get; set; }

	public DiagnosticsStringValue FastPingMs { get; set; }

	public DiagnosticsDoubleValue[] ShiftedFastBid { get; set; } = new DiagnosticsDoubleValue[2];

	public DiagnosticsDoubleValue[] ShiftedFastAsk { get; set; } = new DiagnosticsDoubleValue[2];

	public DiagnosticsDoubleValue[] SignalBid { get; set; } = new DiagnosticsDoubleValue[separateSignalProviders ? 2 : 0];

	public DiagnosticsDoubleValue[] SignalAsk { get; set; } = new DiagnosticsDoubleValue[separateSignalProviders ? 2 : 0];

	public DiagnosticsIntValue[] SignalSpreadPt { get; set; } = new DiagnosticsIntValue[separateSignalProviders ? 2 : 0];

	public DiagnosticsIntValue[] SignalSpreadAvPt { get; set; } = new DiagnosticsIntValue[separateSignalProviders ? 2 : 0];

	public DiagnosticsDateTimeValue[] SignalTime { get; set; } = new DiagnosticsDateTimeValue[separateSignalProviders ? 2 : 0];

	public DiagnosticsDoubleValue[] SlowBid { get; set; } = new DiagnosticsDoubleValue[2];

	public DiagnosticsDoubleValue[] SlowAsk { get; set; } = new DiagnosticsDoubleValue[2];

	public DiagnosticsIntValue[] SlowSpreadPt { get; set; } = new DiagnosticsIntValue[2];

	public DiagnosticsIntValue[] SlowSpreadAvPt { get; set; } = new DiagnosticsIntValue[2];

	public DiagnosticsDateTimeValue[] SlowTime { get; set; } = new DiagnosticsDateTimeValue[2];

	public DiagnosticsIntValue[] GapBuyPt { get; set; } = new DiagnosticsIntValue[2];

	public DiagnosticsIntValue[] GapSellPt { get; set; } = new DiagnosticsIntValue[2];

	public DiagnosticsDoubleValue[] SlotOrderVolume { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsIntValue[] SlotSessionBalancePt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue[] SlotCombinationsBalancePt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue[] SlotFloatingProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue[] SlotHiddenProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue SessionProfitPt { get; set; }

	public DiagnosticsIntValue InitialBalancePt { get; set; }

	public DiagnosticsIntValue CurrentEquityPt { get; set; }

	public DiagnosticsIntValue MaximumDrawdownPt { get; set; }

	public DiagnosticsIntValue DrawdownThresholdPt { get; set; }

	public DiagnosticsDateTimeValue CurrentTime { get; set; }

	public DiagnosticsDateTimeValue CurrentDate { get; set; }

	public DiagnosticsIntValue ConnectorNo { get; set; }

	public DiagnosticsStringValue Type { get; set; }

	public DiagnosticsIntValue QueueSize { get; set; }

	public DiagnosticsDoubleValue TicksDelayMs { get; set; }

	public void SetValues(ITradeVisualizerDiagnosticsData _data)
	{
		if (_data is AlgoOneLegHiddenDiagnostics algoOneLegHiddenDiagnostics)
		{
			FastBid.Value = algoOneLegHiddenDiagnostics.FastBid;
			FastAsk.Value = algoOneLegHiddenDiagnostics.FastAsk;
			FastSpreadPt.Value = algoOneLegHiddenDiagnostics.FastSpreadPt;
			FastSpreadAvPt.Value = algoOneLegHiddenDiagnostics.FastSpreadAvPt;
			FastTime.Value = algoOneLegHiddenDiagnostics.FastTime;
			FastPingMs.Value = algoOneLegHiddenDiagnostics.FastPingMs;
			for (int i = 0; i < SignalAsk.Length; i++)
			{
				SignalBid[i].Value = algoOneLegHiddenDiagnostics.SignalBid[i];
				SignalAsk[i].Value = algoOneLegHiddenDiagnostics.SignalAsk[i];
				SignalSpreadPt[i].Value = algoOneLegHiddenDiagnostics.SignalSpreadPt[i];
				SignalSpreadAvPt[i].Value = algoOneLegHiddenDiagnostics.SignalSpreadAvPt[i];
				SignalTime[i].Value = algoOneLegHiddenDiagnostics.SignalTime[i];
			}
			for (int j = 0; j < 2; j++)
			{
				ShiftedFastBid[j].Value = algoOneLegHiddenDiagnostics.ShiftedFastBid[j];
				ShiftedFastAsk[j].Value = algoOneLegHiddenDiagnostics.ShiftedFastAsk[j];
				SlowBid[j].Value = algoOneLegHiddenDiagnostics.SlowBid[j];
				SlowAsk[j].Value = algoOneLegHiddenDiagnostics.SlowAsk[j];
				SlowSpreadPt[j].Value = algoOneLegHiddenDiagnostics.SlowSpreadPt[j];
				SlowSpreadAvPt[j].Value = algoOneLegHiddenDiagnostics.SlowSpreadAvPt[j];
				SlowTime[j].Value = algoOneLegHiddenDiagnostics.SlowTime[j];
				GapBuyPt[j].Value = algoOneLegHiddenDiagnostics.GapBuyPt[j];
				GapSellPt[j].Value = algoOneLegHiddenDiagnostics.GapSellPt[j];
			}
			for (int k = 0; k < SlotSessionBalancePt.Length; k++)
			{
				SlotOrderVolume[k].Value = algoOneLegHiddenDiagnostics.SlotOrderVolume[k];
				SlotSessionBalancePt[k].Value = algoOneLegHiddenDiagnostics.SlotSessionBalancePt[k];
				SlotCombinationsBalancePt[k].Value = algoOneLegHiddenDiagnostics.SlotCombinationsBalancePt[k];
				SlotFloatingProfitPt[k].Value = algoOneLegHiddenDiagnostics.SlotFloatingProfitPt[k];
				SlotHiddenProfitPt[k].Value = algoOneLegHiddenDiagnostics.SlotHiddenProfitPt[k];
			}
			SessionProfitPt.Value = algoOneLegHiddenDiagnostics.SessionProfitPt;
			InitialBalancePt.Value = algoOneLegHiddenDiagnostics.InitialBalancePt;
			CurrentEquityPt.Value = algoOneLegHiddenDiagnostics.CurrentEquityPt;
			MaximumDrawdownPt.Value = algoOneLegHiddenDiagnostics.MaximumDrawdownPt;
			DrawdownThresholdPt.Value = algoOneLegHiddenDiagnostics.DrawdownThresholdPt;
			CurrentTime.Value = algoOneLegHiddenDiagnostics.CurrentTime;
			CurrentDate.Value = algoOneLegHiddenDiagnostics.CurrentTime;
			ConnectorNo.Value = algoOneLegHiddenDiagnostics.ConnectorNo;
			Type.Value = algoOneLegHiddenDiagnostics.Type.ToString();
			QueueSize.Value = algoOneLegHiddenDiagnostics.QueueSize;
			TicksDelayMs.Value = algoOneLegHiddenDiagnostics.TicksDelayMs;
		}
	}

	public AlgoOneLegHiddenDiagnosticsSetters Clone()
	{
		AlgoOneLegHiddenDiagnosticsSetters algoOneLegHiddenDiagnosticsSetters = new AlgoOneLegHiddenDiagnosticsSetters(SignalAsk.Length != 0, SlotSessionBalancePt.Length)
		{
			FastBid = FastBid.Clone(),
			FastAsk = FastAsk.Clone(),
			FastSpreadPt = FastSpreadPt.Clone(),
			FastSpreadAvPt = FastSpreadAvPt.Clone(),
			FastTime = FastTime.Clone(),
			FastPingMs = FastPingMs.Clone(),
			SessionProfitPt = SessionProfitPt.Clone(),
			InitialBalancePt = InitialBalancePt.Clone(),
			CurrentEquityPt = CurrentEquityPt.Clone(),
			MaximumDrawdownPt = MaximumDrawdownPt.Clone(),
			DrawdownThresholdPt = DrawdownThresholdPt.Clone(),
			CurrentTime = CurrentTime.Clone(),
			CurrentDate = CurrentDate.Clone(),
			ConnectorNo = ConnectorNo.Clone(),
			Type = Type.Clone(),
			QueueSize = QueueSize.Clone(),
			TicksDelayMs = TicksDelayMs.Clone()
		};
		for (int i = 0; i < algoOneLegHiddenDiagnosticsSetters.SignalAsk.Length; i++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalBid[i] = SignalBid[i].Clone();
			algoOneLegHiddenDiagnosticsSetters.SignalAsk[i] = SignalAsk[i].Clone();
			algoOneLegHiddenDiagnosticsSetters.SignalSpreadPt[i] = SignalSpreadPt[i].Clone();
			algoOneLegHiddenDiagnosticsSetters.SignalSpreadAvPt[i] = SignalSpreadAvPt[i].Clone();
			algoOneLegHiddenDiagnosticsSetters.SignalTime[i] = SignalTime[i].Clone();
		}
		for (int j = 0; j < 2; j++)
		{
			algoOneLegHiddenDiagnosticsSetters.ShiftedFastBid[j] = ShiftedFastBid[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.ShiftedFastAsk[j] = ShiftedFastAsk[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlowBid[j] = SlowBid[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlowAsk[j] = SlowAsk[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlowSpreadPt[j] = SlowSpreadPt[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlowSpreadAvPt[j] = SlowSpreadAvPt[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlowTime[j] = SlowTime[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.GapBuyPt[j] = GapBuyPt[j].Clone();
			algoOneLegHiddenDiagnosticsSetters.GapSellPt[j] = GapSellPt[j].Clone();
		}
		for (int k = 0; k < algoOneLegHiddenDiagnosticsSetters.SlotSessionBalancePt.Length; k++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotSessionBalancePt[k] = SlotSessionBalancePt[k].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlotCombinationsBalancePt[k] = SlotCombinationsBalancePt[k].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlotFloatingProfitPt[k] = SlotFloatingProfitPt[k].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlotHiddenProfitPt[k] = SlotHiddenProfitPt[k].Clone();
			algoOneLegHiddenDiagnosticsSetters.SlotOrderVolume[k] = SlotOrderVolume[k].Clone();
		}
		return algoOneLegHiddenDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime.Value ?? DateTime.MinValue;
	}
}
