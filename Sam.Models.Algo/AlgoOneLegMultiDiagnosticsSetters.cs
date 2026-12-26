using System;
using Sam.Controls;

namespace Sam.Models.Algo;

public class AlgoOneLegMultiDiagnosticsSetters(int fastCount, int slotsCount) : ITradeVisualizerDebugData
{
	public DiagnosticsDateTimeValue CurrentTime { get; set; }

	public DiagnosticsDateTimeValue CurrentDate { get; set; }

	public DiagnosticsDoubleValue SlowBid { get; set; }

	public DiagnosticsDoubleValue SlowAsk { get; set; }

	public DiagnosticsDoubleValue[] FastBid { get; set; } = new DiagnosticsDoubleValue[fastCount];

	public DiagnosticsDoubleValue[] FastAsk { get; set; } = new DiagnosticsDoubleValue[fastCount];

	public DiagnosticsDoubleValue[] ShiftedFastBid { get; set; } = new DiagnosticsDoubleValue[fastCount];

	public DiagnosticsDoubleValue[] ShiftedFastAsk { get; set; } = new DiagnosticsDoubleValue[fastCount];

	public DiagnosticsIntValue SlowSpreadPt { get; set; }

	public DiagnosticsIntValue SlowSpreadAvPt { get; set; }

	public DiagnosticsIntValue[] FastSpreadPt { get; set; } = new DiagnosticsIntValue[fastCount];

	public DiagnosticsIntValue[] FastSpreadAvPt { get; set; } = new DiagnosticsIntValue[fastCount];

	public DiagnosticsDateTimeValue SlowTime { get; set; }

	public DiagnosticsDateTimeValue[] FastTime { get; set; } = new DiagnosticsDateTimeValue[fastCount];

	public DiagnosticsStringValue[] FastPingMs { get; set; } = new DiagnosticsStringValue[fastCount];

	public DiagnosticsDoubleValue SignalBid { get; set; }

	public DiagnosticsDoubleValue SignalAsk { get; set; }

	public DiagnosticsIntValue SignalSpreadPt { get; set; }

	public DiagnosticsIntValue SignalSpreadAvPt { get; set; }

	public DiagnosticsDateTimeValue SignalTime { get; set; }

	public DiagnosticsIntValue[] GapBuyPt { get; set; } = new DiagnosticsIntValue[fastCount];

	public DiagnosticsIntValue[] GapSellPt { get; set; } = new DiagnosticsIntValue[fastCount];

	public DiagnosticsDoubleValue[] OrderVolume { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsIntValue[] OrderProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue SessionProfitPt { get; set; }

	public DiagnosticsIntValue InitialBalancePt { get; set; }

	public DiagnosticsIntValue CurrentEquityPt { get; set; }

	public DiagnosticsIntValue MaximumDrawdownPt { get; set; }

	public DiagnosticsIntValue DrawdownThresholdPt { get; set; }

	public DiagnosticsDoubleValue LiveEquity { get; set; }

	public DiagnosticsDoubleValue NextVolume { get; set; }

	public DiagnosticsStringValue Type { get; set; }

	public DiagnosticsIntValue ConnectorNo { get; set; }

	public DiagnosticsIntValue QueueSize { get; set; }

	public DiagnosticsDoubleValue TicksDelayMs { get; set; }

	public void SetValues(ITradeVisualizerDiagnosticsData _data)
	{
		if (_data is AlgoOneLegMultiDiagnostics algoOneLegMultiDiagnostics)
		{
			SlowBid.Value = algoOneLegMultiDiagnostics.SlowBid;
			SlowAsk.Value = algoOneLegMultiDiagnostics.SlowAsk;
			SlowSpreadPt.Value = algoOneLegMultiDiagnostics.SlowSpreadPt;
			SlowSpreadAvPt.Value = algoOneLegMultiDiagnostics.SlowSpreadAvPt;
			SlowTime.Value = algoOneLegMultiDiagnostics.SlowTime;
			SessionProfitPt.Value = algoOneLegMultiDiagnostics.SessionProfitPt;
			InitialBalancePt.Value = algoOneLegMultiDiagnostics.InitialBalancePt;
			CurrentEquityPt.Value = algoOneLegMultiDiagnostics.CurrentEquityPt;
			MaximumDrawdownPt.Value = algoOneLegMultiDiagnostics.MaximumDrawdownPt;
			DrawdownThresholdPt.Value = algoOneLegMultiDiagnostics.DrawdownThresholdPt;
			LiveEquity.Value = algoOneLegMultiDiagnostics.LiveEquity;
			NextVolume.Value = algoOneLegMultiDiagnostics.NextVolume;
			CurrentTime.Value = algoOneLegMultiDiagnostics.CurrentTime;
			CurrentDate.Value = algoOneLegMultiDiagnostics.CurrentTime;
			QueueSize.Value = algoOneLegMultiDiagnostics.QueueSize;
			TicksDelayMs.Value = algoOneLegMultiDiagnostics.TicksDelayMs;
			if (SignalBid != null)
			{
				SignalBid.Value = algoOneLegMultiDiagnostics.SignalBid;
				SignalAsk.Value = algoOneLegMultiDiagnostics.SignalAsk;
				SignalSpreadPt.Value = algoOneLegMultiDiagnostics.SignalSpreadPt;
				SignalSpreadAvPt.Value = algoOneLegMultiDiagnostics.SignalSpreadAvPt;
				SignalTime.Value = algoOneLegMultiDiagnostics.SignalTime;
			}
			for (int i = 0; i < FastBid.Length; i++)
			{
				FastBid[i].Value = algoOneLegMultiDiagnostics.FastBid[i];
				FastAsk[i].Value = algoOneLegMultiDiagnostics.FastAsk[i];
				ShiftedFastBid[i].Value = algoOneLegMultiDiagnostics.ShiftedFastBid[i];
				ShiftedFastAsk[i].Value = algoOneLegMultiDiagnostics.ShiftedFastAsk[i];
				FastSpreadPt[i].Value = algoOneLegMultiDiagnostics.FastSpreadPt[i];
				FastSpreadAvPt[i].Value = algoOneLegMultiDiagnostics.FastSpreadAvPt[i];
				FastTime[i].Value = algoOneLegMultiDiagnostics.FastTime[i];
				FastPingMs[i].Value = algoOneLegMultiDiagnostics.FastPingMs[i];
				GapBuyPt[i].Value = algoOneLegMultiDiagnostics.GapBuyPt[i];
				GapSellPt[i].Value = algoOneLegMultiDiagnostics.GapSellPt[i];
			}
			for (int j = 0; j < OrderProfitPt.Length; j++)
			{
				OrderVolume[j].Value = algoOneLegMultiDiagnostics.OrderVolume[j];
				OrderProfitPt[j].Value = algoOneLegMultiDiagnostics.OrderProfitPt[j];
			}
			Type.Value = algoOneLegMultiDiagnostics.Type.ToString();
			ConnectorNo.Value = algoOneLegMultiDiagnostics.ConnectorNo;
		}
	}

	public AlgoOneLegMultiDiagnosticsSetters Clone()
	{
		AlgoOneLegMultiDiagnosticsSetters algoOneLegMultiDiagnosticsSetters = new AlgoOneLegMultiDiagnosticsSetters(FastAsk.Length, OrderProfitPt.Length)
		{
			CurrentTime = CurrentTime.Clone(),
			CurrentDate = CurrentDate.Clone(),
			SessionProfitPt = SessionProfitPt.Clone(),
			InitialBalancePt = InitialBalancePt.Clone(),
			CurrentEquityPt = CurrentEquityPt.Clone(),
			MaximumDrawdownPt = MaximumDrawdownPt.Clone(),
			DrawdownThresholdPt = DrawdownThresholdPt.Clone(),
			LiveEquity = LiveEquity.Clone(),
			NextVolume = NextVolume.Clone(),
			SlowAsk = SlowAsk.Clone(),
			SlowBid = SlowBid.Clone(),
			SlowSpreadPt = SlowSpreadPt.Clone(),
			SlowSpreadAvPt = SlowSpreadAvPt.Clone(),
			SlowTime = SlowTime.Clone(),
			SignalBid = SignalBid?.Clone(),
			SignalAsk = SignalAsk?.Clone(),
			SignalSpreadPt = SignalSpreadPt?.Clone(),
			SignalSpreadAvPt = SignalSpreadAvPt?.Clone(),
			SignalTime = SignalTime?.Clone(),
			Type = Type.Clone(),
			ConnectorNo = ConnectorNo.Clone(),
			QueueSize = QueueSize.Clone(),
			TicksDelayMs = TicksDelayMs.Clone()
		};
		for (int i = 0; i < algoOneLegMultiDiagnosticsSetters.FastAsk.Length; i++)
		{
			algoOneLegMultiDiagnosticsSetters.FastAsk[i] = FastAsk[i].Clone();
			algoOneLegMultiDiagnosticsSetters.FastBid[i] = FastBid[i].Clone();
			algoOneLegMultiDiagnosticsSetters.FastSpreadPt[i] = FastSpreadPt[i].Clone();
			algoOneLegMultiDiagnosticsSetters.FastSpreadAvPt[i] = FastSpreadAvPt[i].Clone();
			algoOneLegMultiDiagnosticsSetters.FastTime[i] = FastTime[i].Clone();
			algoOneLegMultiDiagnosticsSetters.FastPingMs[i] = FastPingMs[i].Clone();
			algoOneLegMultiDiagnosticsSetters.GapBuyPt[i] = GapBuyPt[i].Clone();
			algoOneLegMultiDiagnosticsSetters.GapSellPt[i] = GapSellPt[i].Clone();
			algoOneLegMultiDiagnosticsSetters.ShiftedFastAsk[i] = ShiftedFastAsk[i].Clone();
			algoOneLegMultiDiagnosticsSetters.ShiftedFastBid[i] = ShiftedFastBid[i].Clone();
		}
		for (int j = 0; j < algoOneLegMultiDiagnosticsSetters.OrderProfitPt.Length; j++)
		{
			algoOneLegMultiDiagnosticsSetters.OrderProfitPt[j] = OrderProfitPt[j].Clone();
			algoOneLegMultiDiagnosticsSetters.OrderVolume[j] = OrderVolume[j].Clone();
		}
		return algoOneLegMultiDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime.Value ?? DateTime.MinValue;
	}
}
