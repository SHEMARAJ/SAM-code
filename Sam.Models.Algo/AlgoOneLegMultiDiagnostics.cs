using System;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegMulti;
using Westernpips.WPF.Charts.Markets;
using Sam.Controls;
using Yummy.Utils;

namespace Sam.Models.Algo;

public class AlgoOneLegMultiDiagnostics : AlgoOneLegMultiDiagnosticsBase, ITradeVisualizerDiagnosticsData
{
	private AlgoOneLegMultiDiagnostics()
	{
	}

	public AlgoOneLegMultiDiagnostics(int fastCount, int slotsCount)
	{
		FastBid = new double[fastCount];
		FastAsk = new double[fastCount];
		FastSpreadPt = new int[fastCount];
		FastSpreadAvPt = new int[fastCount];
		ShiftedFastBid = new double[fastCount];
		ShiftedFastAsk = new double[fastCount];
		FastSpreadPt = new int[fastCount];
		FastTime = new DateTime[fastCount];
		FastPingMs = new string[fastCount];
		GapBuyPt = new int[fastCount];
		GapSellPt = new int[fastCount];
		OrderVolume = new double[slotsCount];
		OrderProfitPt = new int[slotsCount];
	}

	public AlgoOneLegMultiDiagnostics Clone()
	{
		AlgoOneLegMultiDiagnostics algoOneLegMultiDiagnostics = new AlgoOneLegMultiDiagnostics(FastBid.Length, OrderVolume.Length);
		AlgoOneLegMultiDiagnosticsBase.Clone(this, algoOneLegMultiDiagnostics);
		return algoOneLegMultiDiagnostics;
	}

	public bool CopyTo(ITradeVisualizerDiagnosticsData destination)
	{
		if (destination is AlgoOneLegMultiDiagnostics destination2)
		{
			AlgoOneLegMultiDiagnosticsBase.Clone(this, destination2);
			return true;
		}
		return false;
	}

	public void Push(VEncoder vencoder)
	{
		vencoder.Add(1004);
		vencoder.Add((int)Type);
		vencoder.Add(ConnectorNo);
		vencoder.Add(CurrentTime.Ticks);
		vencoder.Add(QueueSize);
		vencoder.Add(TicksDelayMs);
		vencoder.Add(SlowBid);
		vencoder.Add(SlowAsk);
		vencoder.Add(SlowTime.Ticks);
		vencoder.Add(SlowSpreadPt);
		vencoder.Add(SlowSpreadAvPt);
		vencoder.Add(SignalBid);
		vencoder.Add(SignalAsk);
		vencoder.Add(SignalTime.Ticks);
		vencoder.Add(SignalSpreadPt);
		vencoder.Add(SignalSpreadAvPt);
		vencoder.Add(SessionProfitPt);
		vencoder.Add(InitialBalancePt);
		vencoder.Add(CurrentEquityPt);
		vencoder.Add(MaximumDrawdownPt);
		vencoder.Add(DrawdownThresholdPt);
		vencoder.Add(LiveEquity);
		vencoder.Add(NextVolume);
		for (int i = 0; i < FastAsk.Length; i++)
		{
			vencoder.Add(FastBid[i]);
			vencoder.Add(FastAsk[i]);
			vencoder.Add(FastTime[i].Ticks);
			vencoder.Add(FastPingMs[i]);
			vencoder.Add(FastSpreadPt[i]);
			vencoder.Add(FastSpreadAvPt[i]);
			vencoder.Add(ShiftedFastBid[i]);
			vencoder.Add(ShiftedFastAsk[i]);
			vencoder.Add(GapBuyPt[i]);
			vencoder.Add(GapSellPt[i]);
		}
		for (int j = 0; j < OrderProfitPt.Length; j++)
		{
			vencoder.Add(OrderProfitPt[j]);
			vencoder.Add(OrderVolume[j]);
		}
	}

	public bool Pop(VDecoder decoder)
	{
		int num = decoder.ReadInt();
		if (num >= 1000 && num <= 1004)
		{
			Type = (DiagnosticsType)decoder.ReadInt();
			ConnectorNo = decoder.ReadInt();
			CurrentTime = new DateTime(decoder.ReadInt64());
			if (num >= 1001)
			{
				QueueSize = decoder.ReadInt();
				TicksDelayMs = decoder.ReadDouble();
			}
			SlowBid = decoder.ReadDouble();
			SlowAsk = decoder.ReadDouble();
			SlowTime = new DateTime(decoder.ReadInt64());
			SlowSpreadPt = decoder.ReadInt();
			if (num >= 1002)
			{
				SlowSpreadAvPt = decoder.ReadInt();
			}
			if (num >= 1004)
			{
				SignalBid = decoder.ReadDouble();
				SignalAsk = decoder.ReadDouble();
				SignalTime = new DateTime(decoder.ReadInt64());
				SignalSpreadPt = decoder.ReadInt();
				SignalSpreadAvPt = decoder.ReadInt();
			}
			SessionProfitPt = decoder.ReadInt();
			if (num >= 1002)
			{
				InitialBalancePt = decoder.ReadInt();
				CurrentEquityPt = decoder.ReadInt();
				MaximumDrawdownPt = decoder.ReadInt();
				DrawdownThresholdPt = decoder.ReadInt();
				if (num >= 1003)
				{
					LiveEquity = decoder.ReadDouble();
					NextVolume = decoder.ReadDouble();
				}
			}
			for (int i = 0; i < FastAsk.Length; i++)
			{
				FastBid[i] = decoder.ReadDouble();
				FastAsk[i] = decoder.ReadDouble();
				FastTime[i] = new DateTime(decoder.ReadInt64());
				FastPingMs[i] = decoder.ReadString();
				FastSpreadPt[i] = decoder.ReadInt();
				if (num >= 1002)
				{
					FastSpreadAvPt[i] = decoder.ReadInt();
				}
				ShiftedFastBid[i] = decoder.ReadDouble();
				ShiftedFastAsk[i] = decoder.ReadDouble();
				GapBuyPt[i] = decoder.ReadInt();
				GapSellPt[i] = decoder.ReadInt();
				_ = 1002;
			}
			for (int j = 0; j < OrderProfitPt.Length; j++)
			{
				OrderProfitPt[j] = decoder.ReadInt();
				OrderVolume[j] = decoder.ReadDouble();
			}
			return true;
		}
		return false;
	}

	public static void ConfigureDebug(AlgoOneLegMultiDiagnosticsSetters setters, TradeVisualizer visual)
	{
		visual.AddDebugColumn("Current Time", setters, "CurrentTime");
		visual.AddDebugColumn("Type", setters, "Type");
		visual.AddDebugColumn("ConnectorNo", setters, "ConnectorNo");
		visual.AddDebugColumn("QueueSize", setters, "QueueSize");
		visual.AddDebugColumn("TicksDelayMs", setters, "TicksDelayMs");
		visual.AddDebugColumn("Slow Bid", setters, "SlowBid");
		visual.AddDebugColumn("Slow Ask", setters, "SlowAsk");
		visual.AddDebugColumn("Slow Spread(pt)", setters, "SlowSpreadPt");
		visual.AddDebugColumn("Slow Time", setters, "SlowTime");
		for (int i = 0; i < setters.FastAsk.Length; i++)
		{
			visual.AddDebugColumn($"Fast{i + 1} Bid", setters, "FastBid", i);
			visual.AddDebugColumn($"Fast{i + 1} Ask", setters, "FastAsk", i);
			visual.AddDebugColumn($"ShiftedFast{i + 1} Bid", setters, "ShiftedFastBid", i);
			visual.AddDebugColumn($"ShiftedFast{i + 1} Ask", setters, "ShiftedFastAsk", i);
			visual.AddDebugColumn($"Fast{i + 1} Spread(pt)", setters, "FastSpreadPt", i);
			visual.AddDebugColumn($"Fast{i + 1} Time", setters, "FastTime", i);
			visual.AddDebugColumn($"Fast{i + 1} Ping(ms)", setters, "FastPingMs", i);
			visual.AddDebugColumn($"GapBuy{i + 1}(pt)", setters, "GapBuyPt", i);
			visual.AddDebugColumn($"GapSell{i + 1}(pt)", setters, "GapSellPt", i);
		}
		for (int j = 0; j < setters.OrderProfitPt.Length; j++)
		{
			visual.AddDebugColumn($"Order{j + 1} Volume", setters, "OrderVolume", j);
			visual.AddDebugColumn($"Order{j + 1} Profit(pt)", setters, "OrderProfitPt", j);
		}
		visual.AddDebugColumn("Session Profit(pt)", setters, "SessionProfitPt");
	}

	[SupportedOSPlatform("windows")]
	public static AlgoOneLegMultiChartSetters ConfigureCharts(int digits, ObservableCollection<ProviderModel> fastProviders, ObservableCollection<ProviderModel> signalProviders, ObservableCollection<ProviderModel> slowProviders, TradeVisualizer visual)
	{
		AlgoOneLegMultiChartSetters algoOneLegMultiChartSetters = new AlgoOneLegMultiChartSetters
		{
			FastPriceChart = visual.CreateChartPane("Fast Price", digits, 0.1),
			SignalPriceChart = ((signalProviders.Count > 0) ? visual.CreateChartPane("Signal Price", digits, 0.2) : null),
			SlowPriceChart = visual.CreateChartPane("Slow Price", digits, 0.5),
			GapChart = visual.CreateChartPane("Gap", 0, 0.5),
			FastSpreadChart = visual.CreateChartPane("Fast Spreads", 0, 0.25),
			SlowSpreadChart = visual.CreateChartPane("Slow Spreads", 0, 0.25),
			ProfitChart = visual.CreateChartPane("Profit(pt)", 0, 0.5),
			TicksDelayChart = visual.CreateChartPane("TicksDelay(ms)", 3, 0.0),
			QueueSizeChart = visual.CreateChartPane("QueueSize", 0, 0.0)
		};
		algoOneLegMultiChartSetters.SlowBidFlow = algoOneLegMultiChartSetters.SlowPriceChart.AddDoubleTimeFlow("SlowBid", TimeFrame.Tick, slowProviders[0].BidColor, slowProviders[0].BidWidth, fill: false);
		algoOneLegMultiChartSetters.SlowAskFlow = algoOneLegMultiChartSetters.SlowPriceChart.AddDoubleTimeFlow("SlowAsk", TimeFrame.Tick, slowProviders[0].AskColor, slowProviders[0].AskWidth, fill: false);
		algoOneLegMultiChartSetters.SlowSpreadFlow = algoOneLegMultiChartSetters.SlowSpreadChart.AddDoubleTimeFlow("SlowSpread", TimeFrame.Tick, Colors.Black, 1, fill: false);
		algoOneLegMultiChartSetters.SlowSpreadAvFlow = algoOneLegMultiChartSetters.SlowSpreadChart.AddDoubleTimeFlow("SlowSpreadAv", TimeFrame.Tick, Colors.Blue, 2, fill: false);
		algoOneLegMultiChartSetters.FastBidFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.FastAskFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.FastSpreadFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.FastSpreadAvFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.ShiftedFastBidFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.ShiftedFastAskFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.GapBuyFlows = new int[fastProviders.Count];
		algoOneLegMultiChartSetters.GapSellFlows = new int[fastProviders.Count];
		if (signalProviders.Count > 0)
		{
			algoOneLegMultiChartSetters.SignalBidFlow = algoOneLegMultiChartSetters.SignalPriceChart.AddDoubleTimeFlow("SignalBid", TimeFrame.Tick, signalProviders[0].BidColor, 1, fill: false);
			algoOneLegMultiChartSetters.SignalAskFlow = algoOneLegMultiChartSetters.SignalPriceChart.AddDoubleTimeFlow("SignalAsk", TimeFrame.Tick, signalProviders[0].AskColor, 1, fill: false);
		}
		for (int i = 0; i < fastProviders.Count; i++)
		{
			algoOneLegMultiChartSetters.FastBidFlows[i] = algoOneLegMultiChartSetters.FastPriceChart.AddDoubleTimeFlow($"FastBid{i + 1}", TimeFrame.Tick, fastProviders[i].BidColor, fastProviders[i].BidWidth, fill: false);
			algoOneLegMultiChartSetters.FastAskFlows[i] = algoOneLegMultiChartSetters.FastPriceChart.AddDoubleTimeFlow($"FastAsk{i + 1}", TimeFrame.Tick, fastProviders[i].AskColor, fastProviders[i].AskWidth, fill: false);
			algoOneLegMultiChartSetters.FastSpreadFlows[i] = algoOneLegMultiChartSetters.FastSpreadChart.AddDoubleTimeFlow($"FastSpread{i + 1}", TimeFrame.Tick, Colors.Black, 1, fill: false);
			algoOneLegMultiChartSetters.FastSpreadAvFlows[i] = algoOneLegMultiChartSetters.FastSpreadChart.AddDoubleTimeFlow($"FastSpreadAv{i + 1}", TimeFrame.Tick, Colors.Blue, 2, fill: false);
			if (signalProviders.Count > 0)
			{
				algoOneLegMultiChartSetters.ShiftedFastBidFlows[i] = algoOneLegMultiChartSetters.SignalPriceChart.AddDoubleTimeFlow($"ShiftedFastBid{i + 1}", TimeFrame.Tick, fastProviders[i].BidColor, fastProviders[i].BidWidth, fill: false);
				algoOneLegMultiChartSetters.ShiftedFastAskFlows[i] = algoOneLegMultiChartSetters.SignalPriceChart.AddDoubleTimeFlow($"ShiftedFastAsk{i + 1}", TimeFrame.Tick, fastProviders[i].AskColor, fastProviders[i].AskWidth, fill: false);
			}
			else
			{
				algoOneLegMultiChartSetters.ShiftedFastBidFlows[i] = algoOneLegMultiChartSetters.SlowPriceChart.AddDoubleTimeFlow($"ShiftedFastBid{i + 1}", TimeFrame.Tick, fastProviders[i].BidColor, fastProviders[i].BidWidth, fill: false);
				algoOneLegMultiChartSetters.ShiftedFastAskFlows[i] = algoOneLegMultiChartSetters.SlowPriceChart.AddDoubleTimeFlow($"ShiftedFastAsk{i + 1}", TimeFrame.Tick, fastProviders[i].AskColor, fastProviders[i].AskWidth, fill: false);
			}
			algoOneLegMultiChartSetters.GapBuyFlows[i] = algoOneLegMultiChartSetters.GapChart.AddDoubleTimeFlow($"GapBuy{i + 1}", TimeFrame.Tick, Colors.Blue, 1, fill: false);
			algoOneLegMultiChartSetters.GapSellFlows[i] = algoOneLegMultiChartSetters.GapChart.AddDoubleTimeFlow($"GapSell{i + 1}", TimeFrame.Tick, Colors.Red, 1, fill: false);
		}
		algoOneLegMultiChartSetters.TicksDelayFlow = algoOneLegMultiChartSetters.TicksDelayChart.AddDoubleTimeFlow("TicksDelay(ms)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoOneLegMultiChartSetters.QueueSizeFlow = algoOneLegMultiChartSetters.QueueSizeChart.AddDoubleTimeFlow("QueueSize", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoOneLegMultiChartSetters.ProfitFlow = algoOneLegMultiChartSetters.ProfitChart.AddDoubleTimeFlow("Profit(pt)", TimeFrame.Tick, Colors.Blue, 2, fill: false);
		algoOneLegMultiChartSetters.EquityFlow = algoOneLegMultiChartSetters.ProfitChart.AddDoubleTimeFlow("Equity(pt)", TimeFrame.Tick, Colors.Green, 1, fill: false);
		algoOneLegMultiChartSetters.PositionsFlow = algoOneLegMultiChartSetters.SlowPriceChart.AddPositionFlow("Orders", algoOneLegMultiChartSetters.SlowBidFlow);
		algoOneLegMultiChartSetters.SignalsFlow = algoOneLegMultiChartSetters.SlowPriceChart.AddCircleFlow("Signal", algoOneLegMultiChartSetters.SlowBidFlow);
		return algoOneLegMultiChartSetters;
	}

	public static AlgoOneLegMultiDiagnosticsSetters Configure(int digits, int fastCount, bool separateSignalProviders, int slotsCount, TradeVisualizer visual)
	{
		int num = (separateSignalProviders ? 1 : 0);
		int num2 = 0;
		string format = $"F{digits}";
		AlgoOneLegMultiDiagnosticsSetters algoOneLegMultiDiagnosticsSetters = new AlgoOneLegMultiDiagnosticsSetters(fastCount, slotsCount)
		{
			Type = new DiagnosticsStringValue(0, 0),
			ConnectorNo = new DiagnosticsIntValue(0, 0, null),
			CurrentTime = visual.AddDiagnosticsDateTime(num2, 0, "HH:mm:ss.fff"),
			QueueSize = new DiagnosticsIntValue(0, 0, null),
			TicksDelayMs = new DiagnosticsDoubleValue(0, 0, "F3")
		};
		visual.AddDiagnosticsString(num2, 1).SetValue("Slow");
		for (int i = 0; i < fastCount; i++)
		{
			visual.AddDiagnosticsString(num2, 2 + i).SetValue($"Fast{i + 1}");
		}
		if (num > 0)
		{
			visual.AddDiagnosticsString(num2, 2 + fastCount).SetValue("Signal");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Bid");
		algoOneLegMultiDiagnosticsSetters.SlowBid = visual.AddDiagnosticsDouble(num2, 1, format);
		for (int j = 0; j < fastCount; j++)
		{
			algoOneLegMultiDiagnosticsSetters.FastBid[j] = visual.AddDiagnosticsDouble(num2, 2 + j, format);
		}
		if (num > 0)
		{
			algoOneLegMultiDiagnosticsSetters.SignalBid = visual.AddDiagnosticsDouble(num2, 2 + fastCount, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Ask");
		algoOneLegMultiDiagnosticsSetters.SlowAsk = visual.AddDiagnosticsDouble(num2, 1, format);
		for (int k = 0; k < fastCount; k++)
		{
			algoOneLegMultiDiagnosticsSetters.FastAsk[k] = visual.AddDiagnosticsDouble(num2, 2 + k, format);
		}
		if (num > 0)
		{
			algoOneLegMultiDiagnosticsSetters.SignalAsk = visual.AddDiagnosticsDouble(num2, 2 + fastCount, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Shifted Bid");
		for (int l = 0; l < fastCount; l++)
		{
			algoOneLegMultiDiagnosticsSetters.ShiftedFastBid[l] = visual.AddDiagnosticsDouble(num2, 2 + l, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Shifted Ask");
		for (int m = 0; m < fastCount; m++)
		{
			algoOneLegMultiDiagnosticsSetters.ShiftedFastAsk[m] = visual.AddDiagnosticsDouble(num2, 2 + m, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Spread(pt)");
		algoOneLegMultiDiagnosticsSetters.SlowSpreadPt = visual.AddDiagnosticsInt(num2, 1);
		for (int n = 0; n < fastCount; n++)
		{
			algoOneLegMultiDiagnosticsSetters.FastSpreadPt[n] = visual.AddDiagnosticsInt(num2, 2 + n);
		}
		if (num > 0)
		{
			algoOneLegMultiDiagnosticsSetters.SignalSpreadPt = visual.AddDiagnosticsInt(num2, 2 + fastCount);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("AvSpread(pt)");
		algoOneLegMultiDiagnosticsSetters.SlowSpreadAvPt = visual.AddDiagnosticsInt(num2, 1);
		for (int num3 = 0; num3 < fastCount; num3++)
		{
			algoOneLegMultiDiagnosticsSetters.FastSpreadAvPt[num3] = visual.AddDiagnosticsInt(num2, 2 + num3);
		}
		if (num > 0)
		{
			algoOneLegMultiDiagnosticsSetters.SignalSpreadAvPt = visual.AddDiagnosticsInt(num2, 2 + fastCount);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Time");
		algoOneLegMultiDiagnosticsSetters.SlowTime = visual.AddDiagnosticsDateTime(num2, 1, "HH:mm:ss.fff");
		for (int num4 = 0; num4 < fastCount; num4++)
		{
			algoOneLegMultiDiagnosticsSetters.FastTime[num4] = visual.AddDiagnosticsDateTime(num2, 2 + num4, "HH:mm:ss.fff");
		}
		if (num > 0)
		{
			algoOneLegMultiDiagnosticsSetters.SignalTime = visual.AddDiagnosticsDateTime(num2, 2 + fastCount, "HH:mm:ss.fff");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Ping(ms)");
		for (int num5 = 0; num5 < fastCount; num5++)
		{
			algoOneLegMultiDiagnosticsSetters.FastPingMs[num5] = visual.AddDiagnosticsString(num2, 2 + num5);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Gap Buy(pt)");
		for (int num6 = 0; num6 < fastCount; num6++)
		{
			algoOneLegMultiDiagnosticsSetters.GapBuyPt[num6] = visual.AddDiagnosticsInt(num2, 2 + num6);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Gap Sell(pt)");
		for (int num7 = 0; num7 < fastCount; num7++)
		{
			algoOneLegMultiDiagnosticsSetters.GapSellPt[num7] = visual.AddDiagnosticsInt(num2, 2 + num7);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue(" ");
		num2++;
		for (int num8 = 0; num8 < slotsCount; num8++)
		{
			visual.AddDiagnosticsString(num2, 2 + num8).SetValue($"Slot{num8 + 1}");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Order Volume");
		for (int num9 = 0; num9 < slotsCount; num9++)
		{
			algoOneLegMultiDiagnosticsSetters.OrderVolume[num9] = visual.AddDiagnosticsDouble(num2, 2 + num9, "G8");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Order Profit(pt)");
		for (int num10 = 0; num10 < slotsCount; num10++)
		{
			algoOneLegMultiDiagnosticsSetters.OrderProfitPt[num10] = visual.AddDiagnosticsInt(num2, 2 + num10);
		}
		int num11 = 3 + fastCount + num;
		num2 = 0;
		visual.AddDiagnosticsString(num2, num11 - 1).SetValue(" ");
		visual.AddDiagnosticsString(num2, num11).SetValue("Date");
		algoOneLegMultiDiagnosticsSetters.CurrentDate = visual.AddDiagnosticsDateTime(num2, num11 + 1, "yyyy.MM.dd");
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("Session Profit(pt)");
		algoOneLegMultiDiagnosticsSetters.SessionProfitPt = visual.AddDiagnosticsInt(num2, num11 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("Initial Balance(pt)");
		algoOneLegMultiDiagnosticsSetters.InitialBalancePt = visual.AddDiagnosticsInt(num2, num11 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("Current Equity(pt)");
		algoOneLegMultiDiagnosticsSetters.CurrentEquityPt = visual.AddDiagnosticsInt(num2, num11 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("Equity Drawdown Threshold(pt)");
		algoOneLegMultiDiagnosticsSetters.DrawdownThresholdPt = visual.AddDiagnosticsInt(num2, num11 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("Maximum Drawdown(pt)");
		algoOneLegMultiDiagnosticsSetters.MaximumDrawdownPt = visual.AddDiagnosticsInt(num2, num11 + 1);
		num2++;
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("LiveEquity");
		algoOneLegMultiDiagnosticsSetters.LiveEquity = visual.AddDiagnosticsDouble(num2, num11 + 1, "F2");
		num2++;
		visual.AddDiagnosticsString(num2, num11).SetValue("NextVolume");
		algoOneLegMultiDiagnosticsSetters.NextVolume = visual.AddDiagnosticsDouble(num2, num11 + 1, "G8");
		return algoOneLegMultiDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime;
	}
}
