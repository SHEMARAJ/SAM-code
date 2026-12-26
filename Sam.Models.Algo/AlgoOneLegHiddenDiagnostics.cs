using System;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegHidden;
using Westernpips.WPF.Charts.Markets;
using Sam.Controls;
using Yummy.Utils;

namespace Sam.Models.Algo;

public class AlgoOneLegHiddenDiagnostics : AlgoOneLegHiddenDiagnosticsBase, ITradeVisualizerDiagnosticsData
{
	private AlgoOneLegHiddenDiagnostics()
	{
	}

	public AlgoOneLegHiddenDiagnostics(bool separateSignalProviders, int slotsCount)
	{
		SignalBid = new double[separateSignalProviders ? 2 : 0];
		SignalAsk = new double[separateSignalProviders ? 2 : 0];
		SignalSpreadPt = new int[separateSignalProviders ? 2 : 0];
		SignalSpreadAvPt = new int[separateSignalProviders ? 2 : 0];
		SignalTime = new DateTime[separateSignalProviders ? 2 : 0];
		SlowBid = new double[2];
		SlowAsk = new double[2];
		SlowSpreadPt = new int[2];
		SlowSpreadAvPt = new int[2];
		SlowTime = new DateTime[2];
		ShiftedFastAsk = new double[2];
		ShiftedFastBid = new double[2];
		GapBuyPt = new int[2];
		GapSellPt = new int[2];
		SlotOrderVolume = new double[slotsCount];
		SlotSessionBalancePt = new int[slotsCount];
		SlotCombinationsBalancePt = new int[slotsCount];
		SlotFloatingProfitPt = new int[slotsCount];
		SlotHiddenProfitPt = new int[slotsCount];
	}

	public AlgoOneLegHiddenDiagnostics Clone()
	{
		AlgoOneLegHiddenDiagnostics algoOneLegHiddenDiagnostics = new AlgoOneLegHiddenDiagnostics(SignalBid.Length != 0, SlotOrderVolume.Length);
		AlgoOneLegHiddenDiagnosticsBase.Clone(this, algoOneLegHiddenDiagnostics);
		return algoOneLegHiddenDiagnostics;
	}

	public bool CopyTo(ITradeVisualizerDiagnosticsData destination)
	{
		if (destination is AlgoOneLegHiddenDiagnostics destination2)
		{
			AlgoOneLegHiddenDiagnosticsBase.Clone(this, destination2);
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
		vencoder.Add(FastBid);
		vencoder.Add(FastAsk);
		vencoder.Add(FastTime.Ticks);
		vencoder.Add(FastPingMs);
		vencoder.Add(FastSpreadPt);
		vencoder.Add(FastSpreadAvPt);
		vencoder.Add(SessionProfitPt);
		vencoder.Add(InitialBalancePt);
		vencoder.Add(CurrentEquityPt);
		vencoder.Add(MaximumDrawdownPt);
		vencoder.Add(DrawdownThresholdPt);
		vencoder.Add(SignalAsk.Length);
		for (int i = 0; i < SignalAsk.Length; i++)
		{
			vencoder.Add(SignalBid[i]);
			vencoder.Add(SignalAsk[i]);
			vencoder.Add(SignalTime[i].Ticks);
			vencoder.Add(SignalSpreadPt[i]);
			vencoder.Add(SignalSpreadAvPt[i]);
		}
		for (int j = 0; j < 2; j++)
		{
			vencoder.Add(SlowBid[j]);
			vencoder.Add(SlowAsk[j]);
			vencoder.Add(SlowTime[j].Ticks);
			vencoder.Add(SlowSpreadPt[j]);
			vencoder.Add(SlowSpreadAvPt[j]);
			vencoder.Add(ShiftedFastBid[j]);
			vencoder.Add(ShiftedFastAsk[j]);
			vencoder.Add(GapBuyPt[j]);
			vencoder.Add(GapSellPt[j]);
		}
		for (int k = 0; k < SlotSessionBalancePt.Length; k++)
		{
			vencoder.Add(SlotSessionBalancePt[k]);
			vencoder.Add(SlotCombinationsBalancePt[k]);
			vencoder.Add(SlotFloatingProfitPt[k]);
			vencoder.Add(SlotHiddenProfitPt[k]);
			vencoder.Add(SlotOrderVolume[k]);
		}
	}

	public bool Pop(VDecoder decoder)
	{
		int num = decoder.ReadInt();
		if (num >= 1002 && num <= 1004)
		{
			Type = (DiagnosticsType)decoder.ReadInt();
			ConnectorNo = decoder.ReadInt();
			CurrentTime = new DateTime(decoder.ReadInt64());
			QueueSize = decoder.ReadInt();
			TicksDelayMs = decoder.ReadDouble();
			FastBid = decoder.ReadDouble();
			FastAsk = decoder.ReadDouble();
			FastTime = new DateTime(decoder.ReadInt64());
			FastPingMs = decoder.ReadString();
			FastSpreadPt = decoder.ReadInt();
			if (num >= 1003)
			{
				FastSpreadAvPt = decoder.ReadInt();
			}
			SessionProfitPt = decoder.ReadInt();
			if (num >= 1003)
			{
				InitialBalancePt = decoder.ReadInt();
				CurrentEquityPt = decoder.ReadInt();
				MaximumDrawdownPt = decoder.ReadInt();
				DrawdownThresholdPt = decoder.ReadInt();
				if (num >= 1004 && decoder.ReadInt() == 2)
				{
					for (int i = 0; i < 2; i++)
					{
						SignalBid[i] = decoder.ReadDouble();
						SignalAsk[i] = decoder.ReadDouble();
						SignalTime[i] = new DateTime(decoder.ReadInt64());
						SignalSpreadPt[i] = decoder.ReadInt();
						SignalSpreadAvPt[i] = decoder.ReadInt();
					}
				}
			}
			for (int j = 0; j < SlowAsk.Length; j++)
			{
				SlowBid[j] = decoder.ReadDouble();
				SlowAsk[j] = decoder.ReadDouble();
				SlowTime[j] = new DateTime(decoder.ReadInt64());
				SlowSpreadPt[j] = decoder.ReadInt();
				if (num >= 1003)
				{
					SlowSpreadAvPt[j] = decoder.ReadInt();
				}
				ShiftedFastBid[j] = decoder.ReadDouble();
				ShiftedFastAsk[j] = decoder.ReadDouble();
				GapBuyPt[j] = decoder.ReadInt();
				GapSellPt[j] = decoder.ReadInt();
			}
			for (int k = 0; k < SlotSessionBalancePt.Length; k++)
			{
				SlotSessionBalancePt[k] = decoder.ReadInt();
				SlotCombinationsBalancePt[k] = decoder.ReadInt();
				SlotFloatingProfitPt[k] = decoder.ReadInt();
				SlotHiddenProfitPt[k] = decoder.ReadInt();
				SlotOrderVolume[k] = decoder.ReadDouble();
			}
			return true;
		}
		return false;
	}

	public static void ConfigureDebug(AlgoOneLegHiddenDiagnosticsSetters setters, TradeVisualizer visual)
	{
		visual.AddDebugColumn("Current Time", setters, "CurrentTime");
		visual.AddDebugColumn("Type", setters, "Type");
		visual.AddDebugColumn("ConnectorNo", setters, "ConnectorNo");
		visual.AddDebugColumn("QueueSize", setters, "QueueSize");
		visual.AddDebugColumn("TicksDelayMs", setters, "TicksDelayMs");
		visual.AddDebugColumn("Fast Bid", setters, "FastBid");
		visual.AddDebugColumn("Fast Ask", setters, "FastAsk");
		visual.AddDebugColumn("Fast Spread(pt)", setters, "FastSpreadPt");
		visual.AddDebugColumn("Fast Time", setters, "FastTime");
		visual.AddDebugColumn("Fast Ping(ms)", setters, "FastPingMs");
		for (int i = 0; i < setters.SlowAsk.Length; i++)
		{
			visual.AddDebugColumn($"ShiftedFast{i + 1} Bid", setters, "ShiftedFastBid", i);
			visual.AddDebugColumn($"ShiftedFast{i + 1} Ask", setters, "ShiftedFastAsk", i);
			visual.AddDebugColumn($"Slow{i + 1} Bid", setters, "SlowBid", i);
			visual.AddDebugColumn($"Slow{i + 1} Ask", setters, "SlowAsk", i);
			visual.AddDebugColumn($"Slow{i + 1} Spread(pt)", setters, "SlowSpreadPt", i);
			visual.AddDebugColumn($"Slow{i + 1} Time", setters, "SlowTime", i);
			visual.AddDebugColumn($"GapBuy{i + 1}(pt)", setters, "GapBuyPt", i);
			visual.AddDebugColumn($"GapSell{i + 1}(pt)", setters, "GapSellPt", i);
		}
		for (int j = 0; j < setters.SlotSessionBalancePt.Length; j++)
		{
			visual.AddDebugColumn($"Order{j + 1} Volume", setters, "SlotOrderVolume", j);
			visual.AddDebugColumn($"Balance{j + 1}(pt)", setters, "SlotSessionBalancePt", j);
			visual.AddDebugColumn($"ComboBalance{j + 1}(pt)", setters, "SlotCombinationsBalancePt", j);
			visual.AddDebugColumn($"Floating{j + 1}(pt)", setters, "SlotFloatingProfitPt", j);
			visual.AddDebugColumn($"Hidden{j + 1}(pt)", setters, "SlotHiddenProfitPt", j);
		}
		visual.AddDebugColumn("Session Profit(pt)", setters, "SessionProfitPt");
	}

	[SupportedOSPlatform("windows")]
	public static AlgoOneLegHiddenChartSetters ConfigureCharts(int digits, ObservableCollection<ProviderModel> fastProviders, ObservableCollection<ProviderModel> signalProviders, ObservableCollection<ProviderModel> slowProviders, TradeVisualizer visual)
	{
		AlgoOneLegHiddenChartSetters algoOneLegHiddenChartSetters = new AlgoOneLegHiddenChartSetters
		{
			FastPriceChart = visual.CreateChartPane("Fast Price", digits, 0.1)
		};
		if (signalProviders.Count == 2)
		{
			algoOneLegHiddenChartSetters.SignalPriceCharts = new ChartGroup.InternalChart[2];
			for (int i = 0; i < 2; i++)
			{
				algoOneLegHiddenChartSetters.SignalPriceCharts[i] = visual.CreateChartPane($"Signal{i + 1}", digits, 0.2);
			}
		}
		else
		{
			algoOneLegHiddenChartSetters.SignalPriceCharts = Array.Empty<ChartGroup.InternalChart>();
		}
		algoOneLegHiddenChartSetters.SlowPriceCharts = new ChartGroup.InternalChart[2];
		for (int j = 0; j < 2; j++)
		{
			algoOneLegHiddenChartSetters.SlowPriceCharts[j] = visual.CreateChartPane($"Slow{j + 1}", digits, 0.25);
		}
		algoOneLegHiddenChartSetters.GapChart = visual.CreateChartPane("Gap", 0, 0.5);
		algoOneLegHiddenChartSetters.FastSpreadChart = visual.CreateChartPane("FastSpread", 0, 0.25);
		algoOneLegHiddenChartSetters.SlowSpreadChart = visual.CreateChartPane("SlowSpreads", 0, 0.25);
		algoOneLegHiddenChartSetters.ProfitChart = visual.CreateChartPane("Profit(pt)", 0, 0.5);
		algoOneLegHiddenChartSetters.BalanceChart = visual.CreateChartPane("Balance(pt)", 0, 0.25);
		algoOneLegHiddenChartSetters.TicksDelayChart = visual.CreateChartPane("TicksDelay(ms)", 3, 0.0);
		algoOneLegHiddenChartSetters.QueueSizeChart = visual.CreateChartPane("QueueSize", 0, 0.0);
		algoOneLegHiddenChartSetters.FastBidFlow = algoOneLegHiddenChartSetters.FastPriceChart.AddDoubleTimeFlow("FastBid", TimeFrame.Tick, fastProviders[0].BidColor, fastProviders[0].BidWidth, fill: false);
		algoOneLegHiddenChartSetters.FastAskFlow = algoOneLegHiddenChartSetters.FastPriceChart.AddDoubleTimeFlow("FastAsk", TimeFrame.Tick, fastProviders[0].AskColor, fastProviders[0].AskWidth, fill: false);
		algoOneLegHiddenChartSetters.FastSpreadFlow = algoOneLegHiddenChartSetters.FastSpreadChart.AddDoubleTimeFlow("FastSpread", TimeFrame.Tick, Colors.Black, 1, fill: false);
		algoOneLegHiddenChartSetters.FastSpreadAvFlow = algoOneLegHiddenChartSetters.FastSpreadChart.AddDoubleTimeFlow("FastSpreadAv", TimeFrame.Tick, Colors.Blue, 2, fill: false);
		algoOneLegHiddenChartSetters.ShiftedFastBidFlows = new int[2];
		algoOneLegHiddenChartSetters.ShiftedFastAskFlows = new int[2];
		algoOneLegHiddenChartSetters.SlowBidFlows = new int[2];
		algoOneLegHiddenChartSetters.SlowAskFlows = new int[2];
		algoOneLegHiddenChartSetters.SlowSpreadFlows = new int[2];
		algoOneLegHiddenChartSetters.SlowSpreadAvFlows = new int[2];
		algoOneLegHiddenChartSetters.GapBuyFlows = new int[2];
		algoOneLegHiddenChartSetters.GapSellFlows = new int[2];
		if (signalProviders.Count == 2)
		{
			algoOneLegHiddenChartSetters.SignalBidFlows = new int[2];
			algoOneLegHiddenChartSetters.SignalAskFlows = new int[2];
			for (int k = 0; k < 2; k++)
			{
				algoOneLegHiddenChartSetters.SignalBidFlows[k] = algoOneLegHiddenChartSetters.SignalPriceCharts[k].AddDoubleTimeFlow($"SignalBid{k + 1}", TimeFrame.Tick, signalProviders[k].BidColor, 1, fill: false);
				algoOneLegHiddenChartSetters.SignalAskFlows[k] = algoOneLegHiddenChartSetters.SignalPriceCharts[k].AddDoubleTimeFlow($"SignalAsk{k + 1}", TimeFrame.Tick, signalProviders[k].AskColor, 1, fill: false);
			}
		}
		algoOneLegHiddenChartSetters.PositionsFlows = new int[2];
		algoOneLegHiddenChartSetters.SignalsFlows = new int[2];
		for (int l = 0; l < 2; l++)
		{
			if (signalProviders.Count == 2)
			{
				algoOneLegHiddenChartSetters.ShiftedFastAskFlows[l] = algoOneLegHiddenChartSetters.SignalPriceCharts[l].AddDoubleTimeFlow($"ShiftedFastAsk{l + 1}", TimeFrame.Tick, fastProviders[0].AskColor, fastProviders[0].AskWidth, fill: false);
				algoOneLegHiddenChartSetters.ShiftedFastBidFlows[l] = algoOneLegHiddenChartSetters.SignalPriceCharts[l].AddDoubleTimeFlow($"ShiftedFastBid{l + 1}", TimeFrame.Tick, fastProviders[0].BidColor, fastProviders[0].BidWidth, fill: false);
			}
			else
			{
				algoOneLegHiddenChartSetters.ShiftedFastAskFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddDoubleTimeFlow($"ShiftedFastAsk{l + 1}", TimeFrame.Tick, fastProviders[0].AskColor, fastProviders[0].AskWidth, fill: false);
				algoOneLegHiddenChartSetters.ShiftedFastBidFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddDoubleTimeFlow($"ShiftedFastBid{l + 1}", TimeFrame.Tick, fastProviders[0].BidColor, fastProviders[0].BidWidth, fill: false);
			}
			algoOneLegHiddenChartSetters.SlowBidFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddDoubleTimeFlow($"SlowBid{l + 1}", TimeFrame.Tick, slowProviders[l].BidColor, 1, fill: false);
			algoOneLegHiddenChartSetters.SlowAskFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddDoubleTimeFlow($"SlowAsk{l + 1}", TimeFrame.Tick, slowProviders[l].AskColor, 1, fill: false);
			algoOneLegHiddenChartSetters.SlowSpreadFlows[l] = algoOneLegHiddenChartSetters.SlowSpreadChart.AddDoubleTimeFlow($"SlowSpread{l + 1}", TimeFrame.Tick, Colors.Black, 1, fill: false);
			algoOneLegHiddenChartSetters.SlowSpreadAvFlows[l] = algoOneLegHiddenChartSetters.SlowSpreadChart.AddDoubleTimeFlow($"SlowSpreadAv{l + 1}", TimeFrame.Tick, Colors.Blue, 2, fill: false);
			algoOneLegHiddenChartSetters.GapBuyFlows[l] = algoOneLegHiddenChartSetters.GapChart.AddDoubleTimeFlow($"GapBuy{l + 1}", TimeFrame.Tick, slowProviders[l].AskColor, 1, fill: false);
			algoOneLegHiddenChartSetters.GapSellFlows[l] = algoOneLegHiddenChartSetters.GapChart.AddDoubleTimeFlow($"GapSell{l + 1}", TimeFrame.Tick, slowProviders[l].BidColor, 1, fill: false);
			algoOneLegHiddenChartSetters.PositionsFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddPositionFlow("Orders", algoOneLegHiddenChartSetters.SlowBidFlows[l]);
			algoOneLegHiddenChartSetters.SignalsFlows[l] = algoOneLegHiddenChartSetters.SlowPriceCharts[l].AddCircleFlow("Signal", algoOneLegHiddenChartSetters.SlowBidFlows[l]);
		}
		algoOneLegHiddenChartSetters.TicksDelayFlow = algoOneLegHiddenChartSetters.TicksDelayChart.AddDoubleTimeFlow("TicksDelay(ms)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoOneLegHiddenChartSetters.QueueSizeFlow = algoOneLegHiddenChartSetters.QueueSizeChart.AddDoubleTimeFlow("QueueSize", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		algoOneLegHiddenChartSetters.SessionsEquityFlow = algoOneLegHiddenChartSetters.ProfitChart.AddDoubleTimeFlow("Equity(pt)", TimeFrame.Tick, Colors.Green, 2, fill: false);
		algoOneLegHiddenChartSetters.CombinationsBalanceFlow = algoOneLegHiddenChartSetters.ProfitChart.AddDoubleTimeFlow("VirtualBalance(pt)", TimeFrame.Tick, Color.FromArgb(100, byte.MaxValue, 0, 0), 2, fill: false);
		algoOneLegHiddenChartSetters.SessionsBalanceFlow = algoOneLegHiddenChartSetters.BalanceChart.AddDoubleTimeFlow("Balance(pt)", TimeFrame.Tick, Colors.Blue, 1, fill: false);
		return algoOneLegHiddenChartSetters;
	}

	public static AlgoOneLegHiddenDiagnosticsSetters Configure(int digits, bool separateSignalProviders, int slotsCount, TradeVisualizer visual)
	{
		int num = (separateSignalProviders ? 2 : 0);
		int num2 = 0;
		string format = $"F{digits}";
		AlgoOneLegHiddenDiagnosticsSetters algoOneLegHiddenDiagnosticsSetters = new AlgoOneLegHiddenDiagnosticsSetters(separateSignalProviders, slotsCount)
		{
			Type = new DiagnosticsStringValue(0, 0),
			ConnectorNo = new DiagnosticsIntValue(0, 0, null),
			CurrentTime = visual.AddDiagnosticsDateTime(num2, 0, "HH:mm:ss.fff"),
			QueueSize = new DiagnosticsIntValue(0, 0, null),
			TicksDelayMs = new DiagnosticsDoubleValue(0, 0, "F3")
		};
		visual.AddDiagnosticsString(num2, 1).SetValue("Fast");
		for (int i = 0; i < 2; i++)
		{
			visual.AddDiagnosticsString(num2, 2 + i).SetValue($"Slow{i + 1}");
		}
		for (int j = 0; j < num; j++)
		{
			visual.AddDiagnosticsString(num2, 4 + j).SetValue($"Signal{j + 1}");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Bid");
		algoOneLegHiddenDiagnosticsSetters.FastBid = visual.AddDiagnosticsDouble(num2, 1, format);
		for (int k = 0; k < 2; k++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlowBid[k] = visual.AddDiagnosticsDouble(num2, 2 + k, format);
		}
		for (int l = 0; l < num; l++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalBid[l] = visual.AddDiagnosticsDouble(num2, 4 + l, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Ask");
		algoOneLegHiddenDiagnosticsSetters.FastAsk = visual.AddDiagnosticsDouble(num2, 1, format);
		for (int m = 0; m < 2; m++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlowAsk[m] = visual.AddDiagnosticsDouble(num2, 2 + m, format);
		}
		for (int n = 0; n < num; n++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalAsk[n] = visual.AddDiagnosticsDouble(num2, 4 + n, format);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Shifted Bid");
		if (num == 2)
		{
			for (int num3 = 0; num3 < 2; num3++)
			{
				algoOneLegHiddenDiagnosticsSetters.ShiftedFastBid[num3] = visual.AddDiagnosticsDouble(num2, 4 + num3, format);
			}
		}
		else
		{
			for (int num4 = 0; num4 < 2; num4++)
			{
				algoOneLegHiddenDiagnosticsSetters.ShiftedFastBid[num4] = visual.AddDiagnosticsDouble(num2, 2 + num4, format);
			}
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Shifted Ask");
		if (num == 2)
		{
			for (int num5 = 0; num5 < 2; num5++)
			{
				algoOneLegHiddenDiagnosticsSetters.ShiftedFastAsk[num5] = visual.AddDiagnosticsDouble(num2, 4 + num5, format);
			}
		}
		else
		{
			for (int num6 = 0; num6 < 2; num6++)
			{
				algoOneLegHiddenDiagnosticsSetters.ShiftedFastAsk[num6] = visual.AddDiagnosticsDouble(num2, 2 + num6, format);
			}
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Spread(pt)");
		algoOneLegHiddenDiagnosticsSetters.FastSpreadPt = visual.AddDiagnosticsInt(num2, 1);
		for (int num7 = 0; num7 < 2; num7++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlowSpreadPt[num7] = visual.AddDiagnosticsInt(num2, 2 + num7);
		}
		for (int num8 = 0; num8 < num; num8++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalSpreadPt[num8] = visual.AddDiagnosticsInt(num2, 4 + num8);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("AvSpread(pt)");
		algoOneLegHiddenDiagnosticsSetters.FastSpreadAvPt = visual.AddDiagnosticsInt(num2, 1);
		for (int num9 = 0; num9 < 2; num9++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlowSpreadAvPt[num9] = visual.AddDiagnosticsInt(num2, 2 + num9);
		}
		for (int num10 = 0; num10 < num; num10++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalSpreadAvPt[num10] = visual.AddDiagnosticsInt(num2, 4 + num10);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Time");
		algoOneLegHiddenDiagnosticsSetters.FastTime = visual.AddDiagnosticsDateTime(num2, 1, "HH:mm:ss.fff");
		for (int num11 = 0; num11 < 2; num11++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlowTime[num11] = visual.AddDiagnosticsDateTime(num2, 2 + num11, "HH:mm:ss.fff");
		}
		for (int num12 = 0; num12 < num; num12++)
		{
			algoOneLegHiddenDiagnosticsSetters.SignalTime[num12] = visual.AddDiagnosticsDateTime(num2, 4 + num12, "HH:mm:ss.fff");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Ping(ms)");
		algoOneLegHiddenDiagnosticsSetters.FastPingMs = visual.AddDiagnosticsString(num2, 1);
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("GapBuy(pt)");
		if (num == 2)
		{
			for (int num13 = 0; num13 < 2; num13++)
			{
				algoOneLegHiddenDiagnosticsSetters.GapBuyPt[num13] = visual.AddDiagnosticsInt(num2, 4 + num13);
			}
		}
		else
		{
			for (int num14 = 0; num14 < 2; num14++)
			{
				algoOneLegHiddenDiagnosticsSetters.GapBuyPt[num14] = visual.AddDiagnosticsInt(num2, 2 + num14);
			}
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("GapSell(pt)");
		if (num == 2)
		{
			for (int num15 = 0; num15 < 2; num15++)
			{
				algoOneLegHiddenDiagnosticsSetters.GapSellPt[num15] = visual.AddDiagnosticsInt(num2, 4 + num15);
			}
		}
		else
		{
			for (int num16 = 0; num16 < 2; num16++)
			{
				algoOneLegHiddenDiagnosticsSetters.GapSellPt[num16] = visual.AddDiagnosticsInt(num2, 2 + num16);
			}
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue(" ");
		num2++;
		for (int num17 = 0; num17 < slotsCount; num17++)
		{
			visual.AddDiagnosticsString(num2, 2 + num17).SetValue($"Slot{num17 + 1}");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Order Volume");
		for (int num18 = 0; num18 < slotsCount; num18++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotOrderVolume[num18] = visual.AddDiagnosticsDouble(num2, 2 + num18, "G8");
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Balance(pt)");
		for (int num19 = 0; num19 < slotsCount; num19++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotSessionBalancePt[num19] = visual.AddDiagnosticsInt(num2, 2 + num19);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("ComboBalance(pt)");
		for (int num20 = 0; num20 < slotsCount; num20++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotCombinationsBalancePt[num20] = visual.AddDiagnosticsInt(num2, 2 + num20);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Floating(pt)");
		for (int num21 = 0; num21 < slotsCount; num21++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotFloatingProfitPt[num21] = visual.AddDiagnosticsInt(num2, 2 + num21);
		}
		num2++;
		visual.AddDiagnosticsString(num2, 0).SetValue("Hidden(pt)");
		for (int num22 = 0; num22 < slotsCount; num22++)
		{
			algoOneLegHiddenDiagnosticsSetters.SlotHiddenProfitPt[num22] = visual.AddDiagnosticsInt(num2, 2 + num22);
		}
		int num23 = 5 + num;
		num2 = 0;
		visual.AddDiagnosticsString(num2, num23 - 1).SetValue(" ");
		visual.AddDiagnosticsString(num2, num23).SetValue("Date");
		algoOneLegHiddenDiagnosticsSetters.CurrentDate = visual.AddDiagnosticsDateTime(num2, num23 + 1, "yyyy.MM.dd");
		num2++;
		visual.AddDiagnosticsString(num2, num23).SetValue("Session Profit(pt)");
		algoOneLegHiddenDiagnosticsSetters.SessionProfitPt = visual.AddDiagnosticsInt(num2, num23 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num23).SetValue("Initial Balance(pt)");
		algoOneLegHiddenDiagnosticsSetters.InitialBalancePt = visual.AddDiagnosticsInt(num2, num23 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num23).SetValue("Current Equity(pt)");
		algoOneLegHiddenDiagnosticsSetters.CurrentEquityPt = visual.AddDiagnosticsInt(num2, num23 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num23).SetValue("Equity Drawdown Threshold(pt)");
		algoOneLegHiddenDiagnosticsSetters.DrawdownThresholdPt = visual.AddDiagnosticsInt(num2, num23 + 1);
		num2++;
		visual.AddDiagnosticsString(num2, num23).SetValue("Maximum Drawdown(pt)");
		algoOneLegHiddenDiagnosticsSetters.MaximumDrawdownPt = visual.AddDiagnosticsInt(num2, num23 + 1);
		return algoOneLegHiddenDiagnosticsSetters;
	}

	public DateTime GetCurrentTime()
	{
		return CurrentTime;
	}
}
