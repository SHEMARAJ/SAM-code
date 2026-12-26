using System;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Sam.Controls;

namespace Sam.Models.Algo;

public class AlgoTwoLegStandardDiagnosticsSetters(int slotsCount) : ITradeVisualizerDebugData
{
	public DiagnosticsDateTimeValue CurrentTime { get; set; }

	public DiagnosticsDoubleValue Bid1 { get; set; }

	public DiagnosticsDoubleValue Ask1 { get; set; }

	public DiagnosticsIntValue SpreadPt1 { get; set; }

	public DiagnosticsDateTimeValue Time1 { get; set; }

	public DiagnosticsDoubleValue Bid2 { get; set; }

	public DiagnosticsDoubleValue Ask2 { get; set; }

	public DiagnosticsIntValue SpreadPt2 { get; set; }

	public DiagnosticsDateTimeValue Time2 { get; set; }

	public DiagnosticsDoubleValue ShiftedBid1 { get; set; }

	public DiagnosticsDoubleValue ShiftedAsk1 { get; set; }

	public DiagnosticsDoubleValue GapBuyPt { get; set; }

	public DiagnosticsDoubleValue GapSellPt { get; set; }

	public DiagnosticsDoubleValue LongBasketPt { get; set; }

	public DiagnosticsDoubleValue ShortBasketPt { get; set; }

	public DiagnosticsIntValue[] OrderProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue[] BuyProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsIntValue[] SellProfitPt { get; set; } = new DiagnosticsIntValue[slotsCount];

	public DiagnosticsDoubleValue[] OrderProfitMoney { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] BuyProfitMoney { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] SellProfitMoney { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] OrderProfitNormalizedPt { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] BuyProfitNormalizedPt { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] SellProfitNormalizedPt { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] BuyOpenPrice { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue[] SellOpenPrice { get; set; } = new DiagnosticsDoubleValue[slotsCount];

	public DiagnosticsDoubleValue TotalOpenProfitMoney { get; set; }

	public DiagnosticsDoubleValue TotalOpenProfitNormalizedPt { get; set; }

	public DiagnosticsIntValue SessionProfitPt { get; set; }

	public DiagnosticsStringValue Type { get; set; }

	public DiagnosticsIntValue ConnectorNo { get; set; }

	public DiagnosticsEnumValue<TwoLegStandardMode>[] Mode { get; set; } = new DiagnosticsEnumValue<TwoLegStandardMode>[slotsCount];

	public DiagnosticsIntValue QueueSize { get; set; }

	public DiagnosticsDoubleValue TicksDelayMs { get; set; }

	public void SetValues(ITradeVisualizerDiagnosticsData _data)
	{
		if (_data is AlgoTwoLegStandardDiagnostics algoTwoLegStandardDiagnostics)
		{
			SessionProfitPt.Value = algoTwoLegStandardDiagnostics.SessionProfitPt;
			CurrentTime.Value = algoTwoLegStandardDiagnostics.CurrentTime;
			ShiftedBid1.Value = algoTwoLegStandardDiagnostics.ShiftedBid1;
			ShiftedAsk1.Value = algoTwoLegStandardDiagnostics.ShiftedAsk1;
			GapBuyPt.Value = algoTwoLegStandardDiagnostics.GapBuyPt;
			GapSellPt.Value = algoTwoLegStandardDiagnostics.GapSellPt;
			LongBasketPt.Value = algoTwoLegStandardDiagnostics.LongBasketPt;
			ShortBasketPt.Value = algoTwoLegStandardDiagnostics.ShortBasketPt;
			TotalOpenProfitMoney.Value = algoTwoLegStandardDiagnostics.TotalOpenProfitMoney;
			TotalOpenProfitNormalizedPt.Value = algoTwoLegStandardDiagnostics.TotalOpenProfitNormalizedPt;
			Bid1.Value = algoTwoLegStandardDiagnostics.Bid1;
			Ask1.Value = algoTwoLegStandardDiagnostics.Ask1;
			SpreadPt1.Value = algoTwoLegStandardDiagnostics.SpreadPt1;
			Time1.Value = algoTwoLegStandardDiagnostics.Time1;
			Bid2.Value = algoTwoLegStandardDiagnostics.Bid2;
			Ask2.Value = algoTwoLegStandardDiagnostics.Ask2;
			SpreadPt2.Value = algoTwoLegStandardDiagnostics.SpreadPt2;
			Time2.Value = algoTwoLegStandardDiagnostics.Time2;
			for (int i = 0; i < OrderProfitPt.Length; i++)
			{
				OrderProfitPt[i].Value = algoTwoLegStandardDiagnostics.OrderProfitPt[i];
				BuyProfitPt[i].Value = algoTwoLegStandardDiagnostics.BuyProfitPt[i];
				SellProfitPt[i].Value = algoTwoLegStandardDiagnostics.SellProfitPt[i];
				OrderProfitMoney[i].Value = algoTwoLegStandardDiagnostics.OrderProfitMoney[i];
				BuyProfitMoney[i].Value = algoTwoLegStandardDiagnostics.BuyProfitMoney[i];
				SellProfitMoney[i].Value = algoTwoLegStandardDiagnostics.SellProfitMoney[i];
				OrderProfitNormalizedPt[i].Value = algoTwoLegStandardDiagnostics.OrderProfitNormalizedPt[i];
				BuyProfitNormalizedPt[i].Value = algoTwoLegStandardDiagnostics.BuyProfitNormalizedPt[i];
				SellProfitNormalizedPt[i].Value = algoTwoLegStandardDiagnostics.SellProfitNormalizedPt[i];
				BuyOpenPrice[i].Value = algoTwoLegStandardDiagnostics.BuyOpenPrice[i];
				SellOpenPrice[i].Value = algoTwoLegStandardDiagnostics.SellOpenPrice[i];
				Mode[i].Value = algoTwoLegStandardDiagnostics.Mode[i];
			}
			Type.Value = algoTwoLegStandardDiagnostics.Type.ToString();
			ConnectorNo.Value = algoTwoLegStandardDiagnostics.ConnectorNo;
			QueueSize.Value = algoTwoLegStandardDiagnostics.QueueSize;
			TicksDelayMs.Value = algoTwoLegStandardDiagnostics.TicksDelayMs;
		}
	}

	public AlgoTwoLegStandardDiagnosticsSetters Clone()
	{
		AlgoTwoLegStandardDiagnosticsSetters algoTwoLegStandardDiagnosticsSetters = new AlgoTwoLegStandardDiagnosticsSetters(OrderProfitPt.Length)
		{
			CurrentTime = CurrentTime.Clone(),
			SessionProfitPt = SessionProfitPt.Clone(),
			Type = Type.Clone(),
			ConnectorNo = ConnectorNo.Clone(),
			QueueSize = QueueSize.Clone(),
			TicksDelayMs = TicksDelayMs.Clone(),
			ShiftedAsk1 = ShiftedAsk1.Clone(),
			ShiftedBid1 = ShiftedBid1.Clone(),
			GapBuyPt = GapBuyPt.Clone(),
			GapSellPt = GapSellPt.Clone(),
			LongBasketPt = LongBasketPt.Clone(),
			ShortBasketPt = ShortBasketPt.Clone(),
			TotalOpenProfitMoney = TotalOpenProfitMoney.Clone(),
			TotalOpenProfitNormalizedPt = TotalOpenProfitNormalizedPt.Clone(),
			Ask1 = Ask1.Clone(),
			Bid1 = Bid1.Clone(),
			SpreadPt1 = SpreadPt1.Clone(),
			Time1 = Time1.Clone(),
			Ask2 = Ask2.Clone(),
			Bid2 = Bid2.Clone(),
			SpreadPt2 = SpreadPt2.Clone(),
			Time2 = Time2.Clone()
		};
		for (int i = 0; i < algoTwoLegStandardDiagnosticsSetters.OrderProfitPt.Length; i++)
		{
			algoTwoLegStandardDiagnosticsSetters.OrderProfitPt[i] = OrderProfitPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.BuyProfitPt[i] = BuyProfitPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.SellProfitPt[i] = SellProfitPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.OrderProfitMoney[i] = OrderProfitMoney[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.BuyProfitMoney[i] = BuyProfitMoney[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.SellProfitMoney[i] = SellProfitMoney[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.OrderProfitNormalizedPt[i] = OrderProfitNormalizedPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.BuyProfitNormalizedPt[i] = BuyProfitNormalizedPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.SellProfitNormalizedPt[i] = SellProfitNormalizedPt[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.BuyOpenPrice[i] = BuyOpenPrice[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.SellOpenPrice[i] = SellOpenPrice[i].Clone();
			algoTwoLegStandardDiagnosticsSetters.Mode[i] = Mode[i].Clone();
		}
		return algoTwoLegStandardDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime.Value ?? DateTime.MinValue;
	}
}
