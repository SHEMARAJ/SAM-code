using System;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Westernpips.WPF.Charts.Markets;
using Sam.Controls;
using Yummy.Utils;

namespace Sam.Models.Algo;

public class AlgoTwoLegStandardDiagnostics : AlgoTwoLegStandardDiagnosticsBase, ITradeVisualizerDiagnosticsData
{
	private AlgoTwoLegStandardDiagnostics()
	{
	}

	public AlgoTwoLegStandardDiagnostics(int slotsCount)
	{
		OrderProfitPt = new int[slotsCount];
		BuyProfitPt = new int[slotsCount];
		SellProfitPt = new int[slotsCount];
		OrderProfitMoney = new double[slotsCount];
		BuyProfitMoney = new double[slotsCount];
		SellProfitMoney = new double[slotsCount];
		OrderProfitNormalizedPt = new double[slotsCount];
		BuyProfitNormalizedPt = new double[slotsCount];
		SellProfitNormalizedPt = new double[slotsCount];
		BuyOpenPrice = new double[slotsCount];
		SellOpenPrice = new double[slotsCount];
		Mode = new TwoLegStandardMode[slotsCount];
	}

	public AlgoTwoLegStandardDiagnostics Clone()
	{
		AlgoTwoLegStandardDiagnostics algoTwoLegStandardDiagnostics = new AlgoTwoLegStandardDiagnostics(Mode.Length);
		AlgoTwoLegStandardDiagnosticsBase.Clone(this, algoTwoLegStandardDiagnostics);
		return algoTwoLegStandardDiagnostics;
	}

	public bool CopyTo(ITradeVisualizerDiagnosticsData destination)
	{
		if (destination is AlgoTwoLegStandardDiagnostics destination2)
		{
			AlgoTwoLegStandardDiagnosticsBase.Clone(this, destination2);
			return true;
		}
		return false;
	}

	public void Push(VEncoder vencoder)
	{
		vencoder.Add(1015);
		vencoder.Add((int)Type);
		vencoder.Add(ConnectorNo);
		vencoder.Add(CurrentTime.Ticks);
		vencoder.Add(QueueSize);
		vencoder.Add(TicksDelayMs);
		vencoder.Add(Bid1);
		vencoder.Add(Ask1);
		vencoder.Add(Time1.Ticks);
		vencoder.Add(SpreadPt1);
		vencoder.Add(Bid2);
		vencoder.Add(Ask2);
		vencoder.Add(Time2.Ticks);
		vencoder.Add(SpreadPt2);
		vencoder.Add(ShiftedBid1);
		vencoder.Add(ShiftedAsk1);
		vencoder.Add(GapBuyPt);
		vencoder.Add(GapSellPt);
		vencoder.Add(LongBasketPt);
		vencoder.Add(ShortBasketPt);
		vencoder.Add(SessionProfitPt);
		vencoder.Add(TotalOpenProfitMoney);
		vencoder.Add(TotalOpenProfitNormalizedPt);
		for (int i = 0; i < OrderProfitPt.Length; i++)
		{
			vencoder.Add(OrderProfitPt[i]);
			vencoder.Add(BuyProfitPt[i]);
			vencoder.Add(SellProfitPt[i]);
			vencoder.Add(OrderProfitMoney[i]);
			vencoder.Add(BuyProfitMoney[i]);
			vencoder.Add(SellProfitMoney[i]);
			vencoder.Add(OrderProfitNormalizedPt[i]);
			vencoder.Add(BuyProfitNormalizedPt[i]);
			vencoder.Add(SellProfitNormalizedPt[i]);
			vencoder.Add(BuyOpenPrice[i]);
			vencoder.Add(SellOpenPrice[i]);
			vencoder.Add((int)Mode[i]);
		}
	}

	public bool Pop(VDecoder decoder)
	{
		int num = decoder.ReadInt();
		if (num >= 1010 && num <= 1015)
		{
			Type = (DiagnosticsType)decoder.ReadInt();
			ConnectorNo = decoder.ReadInt();
			CurrentTime = new DateTime(decoder.ReadInt64());
			QueueSize = decoder.ReadInt();
			TicksDelayMs = decoder.ReadDouble();
			Bid1 = decoder.ReadDouble();
			Ask1 = decoder.ReadDouble();
			Time1 = new DateTime(decoder.ReadInt64());
			SpreadPt1 = decoder.ReadInt();
			Bid2 = decoder.ReadDouble();
			Ask2 = decoder.ReadDouble();
			Time2 = new DateTime(decoder.ReadInt64());
			SpreadPt2 = decoder.ReadInt();
			ShiftedBid1 = decoder.ReadDouble();
			ShiftedAsk1 = decoder.ReadDouble();
			GapBuyPt = decoder.ReadDouble();
			GapSellPt = decoder.ReadDouble();
			LongBasketPt = decoder.ReadDouble();
			ShortBasketPt = decoder.ReadDouble();
			SessionProfitPt = decoder.ReadInt();
			if (num >= 1015)
			{
				TotalOpenProfitMoney = decoder.ReadDouble();
				TotalOpenProfitNormalizedPt = decoder.ReadDouble();
			}
			for (int i = 0; i < OrderProfitPt.Length; i++)
			{
				OrderProfitPt[i] = decoder.ReadInt();
				if (num >= 1011)
				{
					BuyProfitPt[i] = decoder.ReadInt();
					SellProfitPt[i] = decoder.ReadInt();
				}
				if (num >= 1012)
				{
					if (num >= 1013)
					{
						OrderProfitMoney[i] = decoder.ReadDouble();
						BuyProfitMoney[i] = decoder.ReadDouble();
						SellProfitMoney[i] = decoder.ReadDouble();
						if (num >= 1014)
						{
							OrderProfitNormalizedPt[i] = decoder.ReadDouble();
							BuyProfitNormalizedPt[i] = decoder.ReadDouble();
							SellProfitNormalizedPt[i] = decoder.ReadDouble();
						}
					}
					BuyOpenPrice[i] = decoder.ReadDouble();
					SellOpenPrice[i] = decoder.ReadDouble();
				}
				Mode[i] = (TwoLegStandardMode)decoder.ReadInt();
			}
			return true;
		}
		return false;
	}

	public static void ConfigureDebug(AlgoTwoLegStandardDiagnosticsSetters setters, TradeVisualizer visual)
	{
		visual.AddDebugColumn("Current Time", setters, "CurrentTime");
		visual.AddDebugColumn("Type", setters, "Type");
		visual.AddDebugColumn("ConnectorNo", setters, "ConnectorNo");
		visual.AddDebugColumn("QueueSize", setters, "QueueSize");
		visual.AddDebugColumn("TicksDelayMs", setters, "TicksDelayMs");
		visual.AddDebugColumn("Bid 1", setters, "Bid1");
		visual.AddDebugColumn("Ask 1", setters, "Ask1");
		visual.AddDebugColumn("Spread1(pt)", setters, "SpreadPt1");
		visual.AddDebugColumn("Time1", setters, "Time1");
		visual.AddDebugColumn("Bid 2", setters, "Bid2");
		visual.AddDebugColumn("Ask 2", setters, "Ask2");
		visual.AddDebugColumn("Spread2(pt)", setters, "SpreadPt2");
		visual.AddDebugColumn("Time2", setters, "Time2");
		visual.AddDebugColumn("Shifted Bid 1", setters, "ShiftedBid1");
		visual.AddDebugColumn("Shifted Ask 1", setters, "ShiftedAsk1");
		visual.AddDebugColumn("GapBuy(pt)", setters, "GapBuyPt");
		visual.AddDebugColumn("GapSell(pt)", setters, "GapSellPt");
		visual.AddDebugColumn("LongBasket(pt)", setters, "LongBasketPt");
		visual.AddDebugColumn("ShortBasket(pt)", setters, "ShortBasketPt");
		visual.AddDebugColumn("Total Open Profit($)", setters, "TotalOpenProfitMoney");
		visual.AddDebugColumn("Total Open Profit(norm pt)", setters, "TotalOpenProfitNormalizedPt");
		for (int i = 0; i < setters.OrderProfitPt.Length; i++)
		{
			visual.AddDebugColumn($"Order{i + 1} Profit(pt)", setters, "OrderProfitPt", i);
			visual.AddDebugColumn($"Buy{i + 1} Profit(pt)", setters, "BuyProfitPt", i);
			visual.AddDebugColumn($"Sell{i + 1} Profit(pt)", setters, "SellProfitPt", i);
			visual.AddDebugColumn($"Order{i + 1} Profit($)", setters, "OrderProfitMoney", i);
			visual.AddDebugColumn($"Buy{i + 1} Profit($)", setters, "BuyProfitMoney", i);
			visual.AddDebugColumn($"Sell{i + 1} Profit($)", setters, "SellProfitMoney", i);
			visual.AddDebugColumn($"Order{i + 1} Profit(norm pt)", setters, "OrderProfitNormalizedPt", i);
			visual.AddDebugColumn($"Buy{i + 1} Profit(norm pt)", setters, "BuyProfitNormalizedPt", i);
			visual.AddDebugColumn($"Sell{i + 1} Profit(norm pt)", setters, "SellProfitNormalizedPt", i);
			visual.AddDebugColumn($"Buy{i + 1} Open Price", setters, "BuyOpenPrice", i);
			visual.AddDebugColumn($"Sell{i + 1} Open Price", setters, "SellOpenPrice", i);
			visual.AddDebugColumn($"Mode{i + 1}", setters, "Mode", i);
		}
		visual.AddDebugColumn("Session Profit(pt)", setters, "SessionProfitPt");
	}

	[SupportedOSPlatform("windows")]
	public static AlgoTwoLegStandardChartSetters ConfigureCharts(int digits, ObservableCollection<ProviderModel> providers, TradeVisualizer visual, bool useShiftedPrice = false)
	{
		AlgoTwoLegStandardChartSetters algoTwoLegStandardChartSetters = new AlgoTwoLegStandardChartSetters
		{
			PriceChart = visual.CreateChartPane("Price", digits, 0.5),
			GapChart = visual.CreateChartPane("Gap", digits, 0.5),
			BasketChart = visual.CreateChartPane("Basket", digits, 0.5),
			ProfitChart = visual.CreateChartPane("Profit(pt)", digits, 0.5),
			TicksDelayChart = visual.CreateChartPane("TicksDelay(ms)", 3, 0.0),
			QueueSizeChart = visual.CreateChartPane("QueueSize", 0, 0.0),
			UseShiftedPrice1 = useShiftedPrice
		};
		algoTwoLegStandardChartSetters.Bid1Flow = algoTwoLegStandardChartSetters.PriceChart.AddDoubleTimeFlow(useShiftedPrice ? "ShiftedBid1" : "Bid1", TimeFrame.Tick, providers[0].BidColor, providers[0].BidWidth, fill: false);
		algoTwoLegStandardChartSetters.Ask1Flow = algoTwoLegStandardChartSetters.PriceChart.AddDoubleTimeFlow(useShiftedPrice ? "ShiftedAsk1" : "Ask1", TimeFrame.Tick, providers[0].AskColor, providers[0].AskWidth, fill: false);
		algoTwoLegStandardChartSetters.Bid2Flow = algoTwoLegStandardChartSetters.PriceChart.AddDoubleTimeFlow("Bid2", TimeFrame.Tick, providers[1].BidColor, providers[1].BidWidth, fill: false);
		algoTwoLegStandardChartSetters.Ask2Flow = algoTwoLegStandardChartSetters.PriceChart.AddDoubleTimeFlow("Ask2", TimeFrame.Tick, providers[1].AskColor, providers[1].AskWidth, fill: false);
		algoTwoLegStandardChartSetters.TicksDelayFlow = algoTwoLegStandardChartSetters.TicksDelayChart.AddDoubleTimeFlow("TicksDelay(ms)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoTwoLegStandardChartSetters.QueueSizeFlow = algoTwoLegStandardChartSetters.QueueSizeChart.AddDoubleTimeFlow("QueueSize", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoTwoLegStandardChartSetters.GapBuyFlow = algoTwoLegStandardChartSetters.GapChart.AddDoubleTimeFlow("GapBuy", TimeFrame.Tick, providers[0].AskColor, 1, fill: false);
		algoTwoLegStandardChartSetters.GapSellFlow = algoTwoLegStandardChartSetters.GapChart.AddDoubleTimeFlow("GapSell", TimeFrame.Tick, providers[0].BidColor, 1, fill: false);
		algoTwoLegStandardChartSetters.LongBasketFlow = algoTwoLegStandardChartSetters.BasketChart.AddDoubleTimeFlow("LongBasket(pt)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoTwoLegStandardChartSetters.ShortBasketFlow = algoTwoLegStandardChartSetters.BasketChart.AddDoubleTimeFlow("ShortBasket(pt)", TimeFrame.Tick, Colors.Red, 1, fill: false);
		algoTwoLegStandardChartSetters.PositionsFlows = new int[providers.Count];
		algoTwoLegStandardChartSetters.SignalsFlows = new int[providers.Count];
		algoTwoLegStandardChartSetters.PositionsFlows[0] = algoTwoLegStandardChartSetters.PriceChart.AddPositionFlow("Orders", algoTwoLegStandardChartSetters.Bid1Flow);
		algoTwoLegStandardChartSetters.PositionsFlows[1] = algoTwoLegStandardChartSetters.PriceChart.AddPositionFlow("Orders", algoTwoLegStandardChartSetters.Bid2Flow);
		algoTwoLegStandardChartSetters.SignalsFlows[0] = algoTwoLegStandardChartSetters.PriceChart.AddCircleFlow("Signal", algoTwoLegStandardChartSetters.Bid1Flow);
		algoTwoLegStandardChartSetters.SignalsFlows[1] = algoTwoLegStandardChartSetters.PriceChart.AddCircleFlow("Signal", algoTwoLegStandardChartSetters.Bid2Flow);
		algoTwoLegStandardChartSetters.EquityFlow = algoTwoLegStandardChartSetters.ProfitChart.AddDoubleTimeFlow("Equity(pt)", TimeFrame.Tick, Colors.Green, 1, fill: false);
		algoTwoLegStandardChartSetters.ProfitFlow = algoTwoLegStandardChartSetters.ProfitChart.AddDoubleTimeFlow("Profit(pt)", TimeFrame.Tick, Colors.Blue, 2, fill: false);
		return algoTwoLegStandardChartSetters;
	}

	public static AlgoTwoLegStandardDiagnosticsSetters Configure(int digits, int slotsCount, TradeVisualizer visual)
	{
		int num = 0;
		string format = $"F{digits}";
		AlgoTwoLegStandardDiagnosticsSetters algoTwoLegStandardDiagnosticsSetters = new AlgoTwoLegStandardDiagnosticsSetters(slotsCount)
		{
			Type = new DiagnosticsStringValue(0, 0),
			ConnectorNo = new DiagnosticsIntValue(0, 0, null),
			CurrentTime = visual.AddDiagnosticsDateTime(num, 0, "HH:mm:ss.fff"),
			QueueSize = new DiagnosticsIntValue(0, 0, null),
			TicksDelayMs = new DiagnosticsDoubleValue(0, 0, "F3")
		};
		visual.AddDiagnosticsString(num, 1).SetValue("Provider1");
		visual.AddDiagnosticsString(num, 2).SetValue("Provider2");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Bid");
		algoTwoLegStandardDiagnosticsSetters.Bid1 = visual.AddDiagnosticsDouble(num, 1, format);
		algoTwoLegStandardDiagnosticsSetters.Bid2 = visual.AddDiagnosticsDouble(num, 2, format);
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Ask");
		algoTwoLegStandardDiagnosticsSetters.Ask1 = visual.AddDiagnosticsDouble(num, 1, format);
		algoTwoLegStandardDiagnosticsSetters.Ask2 = visual.AddDiagnosticsDouble(num, 2, format);
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Shifted Bid");
		algoTwoLegStandardDiagnosticsSetters.ShiftedBid1 = visual.AddDiagnosticsDouble(num, 1, format);
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Shifted Ask");
		algoTwoLegStandardDiagnosticsSetters.ShiftedAsk1 = visual.AddDiagnosticsDouble(num, 1, format);
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Spread(pt)");
		algoTwoLegStandardDiagnosticsSetters.SpreadPt1 = visual.AddDiagnosticsInt(num, 1);
		algoTwoLegStandardDiagnosticsSetters.SpreadPt2 = visual.AddDiagnosticsInt(num, 2);
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Time");
		algoTwoLegStandardDiagnosticsSetters.Time1 = visual.AddDiagnosticsDateTime(num, 1, "HH:mm:ss.fff");
		algoTwoLegStandardDiagnosticsSetters.Time2 = visual.AddDiagnosticsDateTime(num, 2, "HH:mm:ss.fff");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("GapBuy(pt)");
		algoTwoLegStandardDiagnosticsSetters.GapBuyPt = visual.AddDiagnosticsDouble(num, 1, "F1");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("GapSell(pt)");
		algoTwoLegStandardDiagnosticsSetters.GapSellPt = visual.AddDiagnosticsDouble(num, 1, "F1");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue(" ");
		num++;
		for (int i = 0; i < slotsCount; i++)
		{
			visual.AddDiagnosticsString(num, 1 + i).SetValue($"Slot{i + 1}");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Order Profit(pt)");
		for (int j = 0; j < slotsCount; j++)
		{
			algoTwoLegStandardDiagnosticsSetters.OrderProfitPt[j] = visual.AddDiagnosticsInt(num, 1 + j);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Buy Profit(pt)");
		for (int k = 0; k < slotsCount; k++)
		{
			algoTwoLegStandardDiagnosticsSetters.BuyProfitPt[k] = visual.AddDiagnosticsInt(num, 1 + k);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Sell Profit(pt)");
		for (int l = 0; l < slotsCount; l++)
		{
			algoTwoLegStandardDiagnosticsSetters.SellProfitPt[l] = visual.AddDiagnosticsInt(num, 1 + l);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Order Profit($)");
		for (int m = 0; m < slotsCount; m++)
		{
			algoTwoLegStandardDiagnosticsSetters.OrderProfitMoney[m] = visual.AddDiagnosticsDouble(num, 1 + m, "F2");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Buy Profit($)");
		for (int n = 0; n < slotsCount; n++)
		{
			algoTwoLegStandardDiagnosticsSetters.BuyProfitMoney[n] = visual.AddDiagnosticsDouble(num, 1 + n, "F2");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Sell Profit($)");
		for (int num2 = 0; num2 < slotsCount; num2++)
		{
			algoTwoLegStandardDiagnosticsSetters.SellProfitMoney[num2] = visual.AddDiagnosticsDouble(num, 1 + num2, "F2");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Order Profit(norm pt)");
		for (int num3 = 0; num3 < slotsCount; num3++)
		{
			algoTwoLegStandardDiagnosticsSetters.OrderProfitNormalizedPt[num3] = visual.AddDiagnosticsDouble(num, 1 + num3, "F1");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Buy Profit(norm pt)");
		for (int num4 = 0; num4 < slotsCount; num4++)
		{
			algoTwoLegStandardDiagnosticsSetters.BuyProfitNormalizedPt[num4] = visual.AddDiagnosticsDouble(num, 1 + num4, "F1");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Sell Profit(norm pt)");
		for (int num5 = 0; num5 < slotsCount; num5++)
		{
			algoTwoLegStandardDiagnosticsSetters.SellProfitNormalizedPt[num5] = visual.AddDiagnosticsDouble(num, 1 + num5, "F1");
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Buy Open Price");
		for (int num6 = 0; num6 < slotsCount; num6++)
		{
			algoTwoLegStandardDiagnosticsSetters.BuyOpenPrice[num6] = visual.AddDiagnosticsDouble(num, 1 + num6, format);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Sell Open Price");
		for (int num7 = 0; num7 < slotsCount; num7++)
		{
			algoTwoLegStandardDiagnosticsSetters.SellOpenPrice[num7] = visual.AddDiagnosticsDouble(num, 1 + num7, format);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Mode");
		for (int num8 = 0; num8 < slotsCount; num8++)
		{
			algoTwoLegStandardDiagnosticsSetters.Mode[num8] = visual.AddDiagnosticsEnum<TwoLegStandardMode>(num, 1 + num8);
		}
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue(" ");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Total Open Profit($)");
		algoTwoLegStandardDiagnosticsSetters.TotalOpenProfitMoney = visual.AddDiagnosticsDouble(num, 1, "F2");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Total Open Profit(norm pt)");
		algoTwoLegStandardDiagnosticsSetters.TotalOpenProfitNormalizedPt = visual.AddDiagnosticsDouble(num, 1, "F1");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue(" ");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("LongBasket(pt)");
		algoTwoLegStandardDiagnosticsSetters.LongBasketPt = visual.AddDiagnosticsDouble(num, 1, "F2");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("ShortBasket(pt)");
		algoTwoLegStandardDiagnosticsSetters.ShortBasketPt = visual.AddDiagnosticsDouble(num, 1, "F2");
		num++;
		visual.AddDiagnosticsString(num, 0).SetValue("Session Profit(pt)");
		algoTwoLegStandardDiagnosticsSetters.SessionProfitPt = visual.AddDiagnosticsInt(num, 1);
		return algoTwoLegStandardDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime;
	}
}
