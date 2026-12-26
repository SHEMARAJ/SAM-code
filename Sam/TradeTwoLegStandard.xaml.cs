using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Westernpips.Shared;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Models;
using Sam.Models.Algo;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Tabs.TradeTabs.TradeProcessor;
using Yummy.Utils;

namespace Sam;

public partial class TradeTwoLegStandard : UserControl, ITradeTabInterface, ITradeVisualizerListener, ITradeProcessorListener, IComponentConnector
{
	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private AlgoTwoLegStandardModel algo;

	private AlgoControlModel control;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private AlgoTwoLegStandardDiagnosticsSetters diagnosticsSetters;

	private AlgoTwoLegStandardChartSetters liveChartSetters;

	private ITradeTabEventsReceiver eventsReceiver;

	private readonly List<IConnector> connectors = new List<IConnector>();

	private readonly List<IConnector> connectorEventSources = new List<IConnector>();

	private readonly List<string> symbols = new List<string>();

	private readonly ThreadSafeQueue<AlgoEvent> eventsQueue = new ThreadSafeQueue<AlgoEvent>();

	private readonly ObjectPool<AlgoTickEvent> ticksPool = new ObjectPool<AlgoTickEvent>(20480, threadSafe: true, () => new AlgoTickEvent());

	private int openSlippageLong;

	private int openSlippageShort;

	public TradeTwoLegStandard(Guid connectorId)
	{
		_connectorId = connectorId;
		InitializeComponent();
	}

	private void BuClone_Click(object sender, RoutedEventArgs e)
	{
		eventsReceiver.OnTradeTabEvent(new TradeTabCloneEvent(model));
	}

	[SupportedOSPlatform("windows")]
	public void InitializeTab(ITradeTabEventsReceiver eventsReceiver)
	{
		this.eventsReceiver = eventsReceiver;
		model = DataContext as TabModel;
		algo = model.AlgoTwoLegStandard;
		control = model.AlgoControl;
		if (model.TabMode.IsAnalysis())
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
			{
				Start();
			}), Array.Empty<object>());
		}
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
	}

	[SupportedOSPlatform("windows")]
	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		Start();
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		if (stopOrders.Running)
		{
			stopOrders.CloseRequested = true;
		}
		Stop(wait: true);
	}

	[SupportedOSPlatform("windows")]
	public void Start()
	{
		if (model.Started || stopOrders.Running || model.Providers.Count < 2)
		{
			return;
		}
		model.Started = true;
		model.FeederOk = false;
		algo.Started = true;
		Dictionary<int, ProviderModel> dictionary = new Dictionary<int, ProviderModel>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int i = 0; i < model.Providers.Count; i++)
		{
			dictionary[i] = model.Providers[i];
			dictionary2[i] = ((i == 1) ? algo.Digits2 : algo.Digits);
		}
		visual.Start(model, this, control, dictionary, dictionary2);
		diagnosticsSetters = AlgoTwoLegStandardDiagnostics.Configure(algo.Digits, algo.SlotsCount, visual);
		liveChartSetters = null;
		if (control.ViewChart)
		{
			bool useShiftedPrice = algo.UseAutoShift || algo.ManualShiftBidPt != 0 || algo.ManualShiftAskPt != 0;
			liveChartSetters = AlgoTwoLegStandardDiagnostics.ConfigureCharts(algo.Digits, model.Providers, visual, useShiftedPrice);
		}
		if (control.ViewDebug)
		{
			AlgoTwoLegStandardDiagnostics.ConfigureDebug(diagnosticsSetters, visual);
		}
		eventsQueue.Clear();
		threadStop.Reset();
		threadStopped.Reset();
		State.TabsConfig.Save();
		if (!model.TabMode.IsAnalysis())
		{
			if (!model.TabMode.IsBacktest())
			{
				stopOrders.Begin();
			}
			new Thread(ThreadProc).Start();
		}
		else
		{
			visual.PlayTrace(model.TracePath);
		}
	}

	void ITradeVisualizerListener.OnStop()
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			Stop(wait: false);
		}), Array.Empty<object>());
	}

	void ITradeVisualizerListener.ShowDiagnostics(ITradeVisualizerDiagnosticsData data)
	{
		diagnosticsSetters.SetValues(data);
	}

	[SupportedOSPlatform("windows")]
	void ITradeVisualizerListener.ShowChart(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] liveOrders, TradeSignal[] tradeSignals, TradeOpportunityInformation[] opportunities)
	{
		liveChartSetters?.Add(data, liveOrders, tradeSignals);
	}

	public ITradeVisualizerDebugData[] GetDebug(List<ITradeVisualizerDiagnosticsData> data)
	{
		if (data != null && data.Count > 0)
		{
			ITradeVisualizerDebugData[] array = new ITradeVisualizerDebugData[data.Count];
			for (int i = 0; i < data.Count; i++)
			{
				AlgoTwoLegStandardDiagnosticsSetters algoTwoLegStandardDiagnosticsSetters = diagnosticsSetters.Clone();
				algoTwoLegStandardDiagnosticsSetters.SetValues(data[i]);
				array[i] = algoTwoLegStandardDiagnosticsSetters;
			}
			return array;
		}
		return Array.Empty<ITradeVisualizerDebugData>();
	}

	public void Stop(bool wait)
	{
		if (!model.Started)
		{
			return;
		}
		if (!model.TabMode.IsAnalysis())
		{
			threadStop.Set();
			if (wait)
			{
				stopOrders.WaitForStop(threadStopped);
			}
		}
		visual.Stop(wait);
		model.Started = false;
		algo.Started = false;
		model.FeederOk = false;
		State.TabsConfig.Save();
	}

	public void SaveTraceInfo(string pathname)
	{
		model.SaveForBacktest(pathname);
	}

	public byte[] PrepareDiagnosticsToTrace(ITradeVisualizerDiagnosticsData data)
	{
		if (data is AlgoTwoLegStandardDiagnostics algoTwoLegStandardDiagnostics)
		{
			VEncoder vEncoder = new VEncoder();
			algoTwoLegStandardDiagnostics.Push(vEncoder);
			return vEncoder.ToArray();
		}
		return null;
	}

	public ITradeVisualizerDiagnosticsData GetDiagnosticsFromTrace(byte[] chunk)
	{
		AlgoTwoLegStandardDiagnostics algoTwoLegStandardDiagnostics = new AlgoTwoLegStandardDiagnostics(algo.SlotsCount);
		VDecoder decoder = new VDecoder(chunk);
		if (algoTwoLegStandardDiagnostics.Pop(decoder))
		{
			return algoTwoLegStandardDiagnostics;
		}
		return null;
	}

	void ITradeProcessorListener.CommandCompleted(TradeProcessor trade, TradeCommand command)
	{
		if (!model.TabMode.IsBacktest())
		{
			eventsQueue.Enqueue(new AlgoCommandCompletedEvent());
		}
		if (command is TradeCommandOpen tradeCommandOpen)
		{
			if (tradeCommandOpen.ResultOrder != null)
			{
				if (tradeCommandOpen.CommandSide == OrderSide.Buy)
				{
					openSlippageLong = tradeCommandOpen.ResultOrder.OpenSlippagePt;
				}
				else
				{
					openSlippageShort = tradeCommandOpen.ResultOrder.OpenSlippagePt;
				}
				visual.LogInfo($"[{tradeCommandOpen.SlotNo}:{trade.ConnectorName}]. OPEN {tradeCommandOpen.CommandSide} {trade.Symbol} OK. Price {trade.FormatPrice(tradeCommandOpen.ResultOrder.OpenPrice)}. Slippage={tradeCommandOpen.ResultOrder.OpenSlippagePt} pt. Execution={tradeCommandOpen.ResultOrder.OpenExecutionTimeMs} ms.{((tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs} ms." : "")}", command.Time);
			}
			else if (!string.IsNullOrEmpty(tradeCommandOpen.ResultError))
			{
				visual.LogError($"[{tradeCommandOpen.SlotNo}:{trade.ConnectorName}]. OPEN {tradeCommandOpen.CommandSide} {trade.Symbol} FAILED. Error={tradeCommandOpen.ResultError}.", command.Time);
			}
		}
		else if (command is TradeCommandClose tradeCommandClose)
		{
			if (tradeCommandClose.ResultOrder != null)
			{
				visual.Order(tradeCommandClose.ResultOrder);
				visual.LogInfo($"[{tradeCommandClose.ResultOrder.SlotNo}:{trade.ConnectorName}]. CLOSE {tradeCommandClose.CommandOrder.Side} {trade.Symbol} OK. Price {trade.FormatPrice(tradeCommandClose.ResultOrder.ClosePrice)}. Slippage={tradeCommandClose.ResultOrder.CloseSlippagePt} pt. Execution={tradeCommandClose.ResultOrder.CloseExecutionTimeMs} ms.{((tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs} ms." : "")}", command.Time);
			}
			else if (!string.IsNullOrEmpty(tradeCommandClose.ResultError))
			{
				visual.LogError($"[{tradeCommandClose.CommandOrder.SlotNo}:{trade.ConnectorName}]. CLOSE {tradeCommandClose.CommandOrder.Side} {trade.Symbol} FAILED. Error={tradeCommandClose.ResultError}.", command.Time);
			}
		}
	}

	private bool ContainsConnector(IConnector connector)
	{
		for (int i = 0; i < connectorEventSources.Count; i++)
		{
			if (connectorEventSources[i] == connector)
			{
				return true;
			}
		}
		return false;
	}

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			atc.SignalsControl.Start();
			connectors.Clear();
			connectorEventSources.Clear();
			symbols.Clear();
			if (!model.TabMode.IsBacktest())
			{
				using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
				foreach (ProviderModel provider in model.Providers)
				{
					provider.Parent = model;
					IConnector connector = connectorStartScope.Open(provider, _connectorId, visual.LogMessage);
					if (connector == null)
					{
						visual.LogError("Connector not found or not started", DateTime.UtcNow);
						((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
						{
							model.Started = false;
							model.FeederOk = false;
							State.TabsConfig.Save();
						}));
						return;
					}
					if (!ContainsConnector(connector))
					{
						connector.Tick += Connector_Tick;
						connector.LoggedIn += Connector_LoggedIn;
						connectorStartScope.RememberEvents(connector, Connector_Tick, Connector_LoggedIn);
						connectorEventSources.Add(connector);
					}
					connectors.Add(connector);
					symbols.Add(provider.Symbol);
				}
				connectorStartScope.Commit();
				visual.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
				while (!threadStop.WaitOne(100))
				{
					bool flag = true;
					foreach (IConnector connector2 in connectors)
					{
						if (!connector2.IsLoggedIn())
						{
							flag = false;
						}
					}
					if (flag)
					{
						visual.LogInfo(model.Title + " logged in.", DateTime.UtcNow);
						break;
					}
				}
				if (!threadStop.WaitOne(0))
				{
					OnConnectorsLogin();
				}
			}
			else
			{
				int num = 2;
				List<string> list = new List<string>(num);
				CollectionsMarshal.SetCount(list, num);
				Span<string> span = CollectionsMarshal.AsSpan(list);
				span[0] = model.Providers[0].TicksPath;
				span[1] = model.Providers[1].TicksPath;
				num = 2;
				List<int> list2 = new List<int>(num);
				CollectionsMarshal.SetCount(list2, num);
				Span<int> span2 = CollectionsMarshal.AsSpan(list2);
				span2[0] = 0;
				span2[1] = 1;
				List<AlgoEvent> list3 = TradeVisualizer.PlayTicks(list, list2, model.AlgoControl);
				eventsQueue.Enqueue(list3.ToArray());
			}
			double point = Math.Pow(10.0, -algo.Digits);
			_ = 1.0 / point;
			TradeProcessorSlot[][] array = new TradeProcessorSlot[model.Providers.Count][];
			TradeProcessor[] trade = new TradeProcessor[model.Providers.Count];
			for (int num2 = 0; num2 < trade.Length; num2++)
			{
				int num3 = ((num2 == 1) ? algo.Digits2 : algo.Digits);
				double point2 = Math.Pow(10.0, -num3);
				trade[num2] = new TradeProcessor(this, model.Guid, algo.SlotsCount, num2, model.TabMode.IsBacktest() ? null : connectors[num2], model.Providers[num2], num3, point2, 0, model.TabMode.IsBacktest());
			}
			if (trade.Length != 0)
			{
				trade[0].ContractSize = algo.ContractSize1;
			}
			if (trade.Length > 1)
			{
				trade[1].ContractSize = algo.ContractSize2;
			}
			bool flag2 = false;
			AlgoTwoLegStandardDiagnostics data = new AlgoTwoLegStandardDiagnostics(algo.SlotsCount);
			ICloudTwoLegStandardStrategy cloudTwoLegStandardStrategy = new FactoryClient("Private7.2LegStandard", model).CreateStrategy((ICloudStrategyFactory x) => x.CreateTwoLegStandard(model), visual.LogError);
			DateTime utcNow = DateTime.UtcNow;
			List<TradeOrderInformation> list4 = new List<TradeOrderInformation>();
			List<TradeOrderInformation> list5 = new List<TradeOrderInformation>();
			DateTime dateTime = DateTime.MinValue;
			DateTime[] slotCycleClosedTime = new DateTime[algo.SlotsCount];
			while (!threadStop.WaitOne(0))
			{
				AlgoEvent[] array2 = eventsQueue.Dequeue(250);
				eventsQueue.Processed(array2.Length);
				if (cloudTwoLegStandardStrategy == null)
				{
					continue;
				}
				if (array2.Length == 0)
				{
					if ((DateTime.UtcNow - utcNow).TotalSeconds >= 1.0)
					{
						if (!model.TabMode.IsBacktest())
						{
							array2 = new AlgoEvent[1]
							{
								new AlgoHeartBeatEvent()
							};
						}
						utcNow = DateTime.UtcNow;
					}
				}
				else
				{
					utcNow = DateTime.UtcNow;
				}
				if (!model.TabMode.IsBacktest())
				{
					data.QueueSize = array2.Length;
				}
				AlgoEvent[] array3 = array2;
				foreach (AlgoEvent algoEvent in array3)
				{
					AlgoTickEvent algoTickEvent = null;
					data.CurrentTime = DateTime.UtcNow;
					model.DashCurrentTime = data.CurrentTime;
					model.DashSchedulerAction = model.CurrentSchedulerAction;
					double? num4 = null;
					if (connectors.Count >= 2)
					{
						if (connectors[0].Equity.HasValue)
						{
							num4 = (double)connectors[0].Equity.Value;
						}
						if (connectors[1].Equity.HasValue)
						{
							num4 = (num4.HasValue ? (num4 + (double)connectors[1].Equity.Value) : new double?((double)connectors[1].Equity.Value));
						}
					}
					model.DashLiveEquity = num4;
					if (algoEvent is AlgoTickEvent algoTickEvent2)
					{
						if (!algoTickEvent2.Valid())
						{
							continue;
						}
						if (algoTickEvent2 is AlgoBacktestTickEvent algoBacktestTickEvent)
						{
							data.CurrentTime = algoBacktestTickEvent.Time;
							model.DashCurrentTime = data.CurrentTime;
							data.TicksDelayMs = algoBacktestTickEvent.TicksDelayMs;
							data.QueueSize = algoBacktestTickEvent.QueueSize;
						}
						else
						{
							data.TicksDelayMs = (DateTime.UtcNow - algoTickEvent2.CreationTime).TotalMilliseconds;
						}
						visual.Tick(algoTickEvent2.ConnectorNo, algoTickEvent2.Bid, algoTickEvent2.Ask, 0.0, 0.0, data.CurrentTime, data.TicksDelayMs, data.QueueSize);
						data.Type = DiagnosticsType.Tick;
						data.ConnectorNo = algoTickEvent2.ConnectorNo;
						if (algoTickEvent2.ConnectorNo == 0)
						{
							double num5 = algoTickEvent2.Bid * cloudTwoLegStandardStrategy.PriceMultipliers[0];
							double num6 = algoTickEvent2.Ask * cloudTwoLegStandardStrategy.PriceMultipliers[0];
							if (num5 != data.Bid1 || num6 != data.Ask1)
							{
								data.Bid1 = num5;
								data.Ask1 = num6;
								data.Time1 = data.CurrentTime;
								algoTickEvent = algoTickEvent2;
								trade[0].Tick(algoTickEvent2.Bid, algoTickEvent2.Ask, data.CurrentTime);
								trade[1].TickOnAnother(data.CurrentTime);
							}
						}
						else
						{
							double num7 = algoTickEvent2.Bid * cloudTwoLegStandardStrategy.PriceMultipliers[1];
							double num8 = algoTickEvent2.Ask * cloudTwoLegStandardStrategy.PriceMultipliers[1];
							if (num7 != data.Bid2 || num8 != data.Ask2)
							{
								data.Bid2 = num7;
								data.Ask2 = num8;
								data.Time2 = data.CurrentTime;
								algoTickEvent = algoTickEvent2;
								trade[1].Tick(algoTickEvent2.Bid, algoTickEvent2.Ask, data.CurrentTime);
								trade[0].TickOnAnother(data.CurrentTime);
							}
						}
						if (!flag2 && algoTickEvent != null)
						{
							flag2 = data.Bid1 > 0.0 && data.Ask1 > 0.0 && data.Bid2 > 0.0 && data.Ask2 > 0.0;
							if (flag2)
							{
								cloudTwoLegStandardStrategy.QuotesCalculated(data);
							}
						}
						if (flag2)
						{
							double totalSeconds = (data.CurrentTime - data.Time1).TotalSeconds;
							double totalSeconds2 = (data.CurrentTime - data.Time2).TotalSeconds;
							bool flag3 = totalSeconds <= 15.0;
							bool flag4 = totalSeconds2 <= 15.0;
							bool flag5 = flag3 & flag4;
							if (flag5 != model.FeederOk)
							{
								model.FeederOk = flag5;
							}
							if (!flag5)
							{
								algoTickEvent = null;
								if ((DateTime.UtcNow - dateTime).TotalSeconds >= 15.0)
								{
									dateTime = DateTime.UtcNow;
									if (model.TabMode.IsStandard())
									{
										OnConnectorsLogin();
									}
								}
							}
						}
						if (algoTickEvent == null)
						{
							continue;
						}
					}
					else if (algoEvent is AlgoCommandCompletedEvent)
					{
						data.Type = DiagnosticsType.CommandCompleted;
						data.ConnectorNo = 0;
					}
					else if (algoEvent is AlgoHeartBeatEvent)
					{
						data.Type = DiagnosticsType.Heartbeat;
						data.ConnectorNo = 0;
						trade[0].Heartbeat(data.CurrentTime);
						trade[1].Heartbeat(data.CurrentTime);
					}
					if (!flag2)
					{
						continue;
					}
					if (algoTickEvent != null)
					{
						cloudTwoLegStandardStrategy.NewTick(algoTickEvent.ConnectorNo, data);
					}
					bool flag6 = false;
					for (int num9 = 0; num9 < trade.Length; num9++)
					{
						array[num9] = trade[num9].GetSlots();
						if (array[num9] == null)
						{
							flag6 = true;
						}
					}
					if (!flag6 && algoTickEvent != null)
					{
						data.SessionProfitPt = 0;
						for (int num10 = 0; num10 < trade.Length; num10++)
						{
							data.SessionProfitPt += (int)Math.Round(trade[num10].SessionProfitPt, 0);
						}
						model.DashSessionProfitPt = data.SessionProfitPt;
						int num11 = -1;
						data.TotalOpenProfitMoney = 0.0;
						data.TotalOpenProfitNormalizedPt = 0.0;
						for (int num12 = 0; num12 < algo.SlotsCount; num12++)
						{
							data.OrderProfitPt[num12] = 0;
							data.BuyProfitPt[num12] = 0;
							data.SellProfitPt[num12] = 0;
							data.OrderProfitMoney[num12] = 0.0;
							data.BuyProfitMoney[num12] = 0.0;
							data.SellProfitMoney[num12] = 0.0;
							data.OrderProfitNormalizedPt[num12] = 0.0;
							data.BuyProfitNormalizedPt[num12] = 0.0;
							data.SellProfitNormalizedPt[num12] = 0.0;
							data.BuyOpenPrice[num12] = 0.0;
							data.SellOpenPrice[num12] = 0.0;
							double num13 = GetNormalizedPointMoney(num12);
							int num14 = 0;
							int num15 = 0;
							for (int num16 = 0; num16 < trade.Length; num16++)
							{
								foreach (TradeOrderInformation value in array[num16][num12].Orders.Values)
								{
									if (value.Side == OrderSide.Buy)
									{
										num14++;
										data.BuyProfitPt[num12] += value.ProfitPt;
										data.BuyProfitMoney[num12] += value.ProfitMoney;
										data.BuyProfitNormalizedPt[num12] += value.ProfitMoney / num13;
										data.BuyOpenPrice[num12] = value.OpenPrice;
									}
									else
									{
										num15++;
										data.SellProfitPt[num12] += value.ProfitPt;
										data.SellProfitMoney[num12] += value.ProfitMoney;
										data.SellProfitNormalizedPt[num12] += value.ProfitMoney / num13;
										data.SellOpenPrice[num12] = value.OpenPrice;
									}
									data.OrderProfitPt[num12] += value.ProfitPt;
									data.OrderProfitMoney[num12] += value.ProfitMoney;
									data.OrderProfitNormalizedPt[num12] += value.ProfitMoney / num13;
									data.TotalOpenProfitMoney += value.ProfitMoney;
									data.TotalOpenProfitNormalizedPt += value.ProfitMoney / num13;
								}
							}
							if (num14 > 0 && num14 == num15)
							{
								num11 = num12;
							}
						}
						bool flag7 = algo.SlotsCount > 1 && num11 >= 0 && algo.TakeProfitMoney > 0.0 && data.TotalOpenProfitMoney >= algo.TakeProfitMoney;
						data.TotalOpenProfitMoney = 0.0;
						data.TotalOpenProfitNormalizedPt = 0.0;
						for (int num17 = 0; num17 < algo.SlotsCount; num17++)
						{
							DateTime dateTime2 = DateTime.MinValue;
							list4.Clear();
							list5.Clear();
							data.OrderProfitPt[num17] = 0;
							data.BuyProfitPt[num17] = 0;
							data.SellProfitPt[num17] = 0;
							data.OrderProfitMoney[num17] = 0.0;
							data.BuyProfitMoney[num17] = 0.0;
							data.SellProfitMoney[num17] = 0.0;
							data.OrderProfitNormalizedPt[num17] = 0.0;
							data.BuyProfitNormalizedPt[num17] = 0.0;
							data.SellProfitNormalizedPt[num17] = 0.0;
							data.BuyOpenPrice[num17] = 0.0;
							data.SellOpenPrice[num17] = 0.0;
							double num18 = GetNormalizedPointMoney(num17);
							bool longCombination = false;
							for (int num19 = 0; num19 < trade.Length; num19++)
							{
								foreach (TradeOrderInformation value2 in array[num19][num17].Orders.Values)
								{
									if (value2.OpenTime > dateTime2)
									{
										dateTime2 = value2.OpenTime;
									}
									if (value2.Side == OrderSide.Buy)
									{
										list4.Add(value2);
										data.BuyProfitPt[num17] += value2.ProfitPt;
										data.BuyProfitMoney[num17] += value2.ProfitMoney;
										data.BuyProfitNormalizedPt[num17] += value2.ProfitMoney / num18;
										data.BuyOpenPrice[num17] = value2.OpenPrice;
										if (num19 == 0)
										{
											longCombination = true;
										}
									}
									else
									{
										list5.Add(value2);
										data.SellProfitPt[num17] += value2.ProfitPt;
										data.SellProfitMoney[num17] += value2.ProfitMoney;
										data.SellProfitNormalizedPt[num17] += value2.ProfitMoney / num18;
										data.SellOpenPrice[num17] = value2.OpenPrice;
									}
									data.OrderProfitPt[num17] += value2.ProfitPt;
									data.OrderProfitMoney[num17] += value2.ProfitMoney;
									data.OrderProfitNormalizedPt[num17] += value2.ProfitMoney / num18;
									data.TotalOpenProfitMoney += value2.ProfitMoney;
									data.TotalOpenProfitNormalizedPt += value2.ProfitMoney / num18;
								}
							}
							if (data.Mode[num17] == TwoLegStandardMode.Initial)
							{
								if (list4.Count == 0 && list5.Count == 0)
								{
									data.Mode[num17] = TwoLegStandardMode.WaitingSignal;
								}
								else if (list4.Count == list5.Count)
								{
									data.Mode[num17] = TwoLegStandardMode.Locked;
								}
								else
								{
									data.Mode[num17] = TwoLegStandardMode.ClosingLock;
								}
							}
							if (data.Mode[num17] == TwoLegStandardMode.WaitingSignal)
							{
								if (CanOpenSlot(num17))
								{
									bool allowLong = model.AllowOpenLong && model.SchedulerAllowToOpenNewPositions();
									bool allowShort = model.AllowOpenShort && model.SchedulerAllowToOpenNewPositions();
									int tradeDirection = cloudTwoLegStandardStrategy.GetTradeDirection(data, allowLong, allowShort);
									if (tradeDirection == 0)
									{
										tradeDirection = atc.SignalsControl.GetTradeDirection();
									}
									if (tradeDirection > 0)
									{
										model.DashSignals++;
										data.Mode[num17] = TwoLegStandardMode.OpeningBuyLock;
										OpenBuyLock(num17, buy: true, sell: true);
									}
									else if (tradeDirection < 0)
									{
										model.DashSignals++;
										data.Mode[num17] = TwoLegStandardMode.OpeningSellLock;
										OpenSellLock(num17, buy: true, sell: true);
									}
								}
							}
							else
							{
								if (data.Mode[num17] == TwoLegStandardMode.OpeningBuyLock)
								{
									if (list4.Count == 1 && list5.Count == 1)
									{
										data.Mode[num17] = TwoLegStandardMode.Locked;
									}
									else if (list4.Count > 1 || list5.Count > 1)
									{
										data.Mode[num17] = TwoLegStandardMode.ClosingLock;
									}
								}
								if (data.Mode[num17] == TwoLegStandardMode.OpeningSellLock)
								{
									if (list4.Count == 1 && list5.Count == 1)
									{
										data.Mode[num17] = TwoLegStandardMode.Locked;
									}
									else if (list4.Count > 1 || list5.Count > 1)
									{
										data.Mode[num17] = TwoLegStandardMode.ClosingLock;
									}
								}
							}
							if (data.Mode[num17] == TwoLegStandardMode.Locked)
							{
								if (list4.Count == 0 || list5.Count == 0)
								{
									data.Mode[num17] = TwoLegStandardMode.ClosingLock;
								}
								else if (list4.Count == list5.Count)
								{
									if (algo.SameMarginAccount)
									{
										TradeOrderInformation tradeOrderInformation = null;
										foreach (TradeOrderInformation item in list4)
										{
											int connectorNo = item.ConnectorNo;
											TradeCommandClose tradeCommandClose = trade[connectorNo].VirtualCloseOrder(item, OrderReason.OpportunityClose, (decimal)item.OpenPrice, data.CurrentTime);
											visual.LogInfo($"[{num17}:{trade[connectorNo].ConnectorName}]. VIRTUAL CLOSE BUY {trade[connectorNo].Symbol} at {trade[connectorNo].FormatPrice(tradeCommandClose.CommandPrice)}", data.CurrentTime);
											tradeOrderInformation = item;
										}
										if (tradeOrderInformation != null)
										{
											foreach (TradeOrderInformation item2 in list5)
											{
												int connectorNo2 = item2.ConnectorNo;
												TradeCommandClose tradeCommandClose2 = trade[connectorNo2].VirtualCloseOrder(item2, OrderReason.OpportunityClose, (decimal)tradeOrderInformation.OpenPrice, data.CurrentTime);
												visual.LogInfo($"[{num17}:{trade[connectorNo2].ConnectorName}]. VIRTUAL CLOSE SELL {trade[connectorNo2].Symbol} at {trade[connectorNo2].FormatPrice(tradeCommandClose2.CommandPrice)}", data.CurrentTime);
											}
										}
									}
									else if (flag7 || (algo.SlotsCount <= 1 && cloudTwoLegStandardStrategy.CheckCloseConditions(num17, data, dateTime2, openSlippageLong + openSlippageShort, longCombination)) || atc.SignalsControl.GetCloseSignal() || model.CurrentSchedulerAction == TradeSchedulerAction.CloseAll)
									{
										data.Mode[num17] = TwoLegStandardMode.ClosingLock;
									}
								}
								else
								{
									data.Mode[num17] = TwoLegStandardMode.ClosingLock;
								}
							}
							if (data.Mode[num17] != TwoLegStandardMode.ClosingLock)
							{
								continue;
							}
							foreach (TradeOrderInformation item3 in list4)
							{
								int connectorNo3 = item3.ConnectorNo;
								int gapPt = ((connectorNo3 == 0) ? ((int)Math.Round(data.GapSellPt, 0)) : (-(int)Math.Round(data.GapBuyPt, 0)));
								TradeCommandClose tradeCommandClose3 = trade[connectorNo3].CloseOrder(new TradeCommandCloseRequest
								{
									Order = item3,
									Reason = OrderReason.OpportunityClose,
									Fill = model.Providers[connectorNo3].Fill,
									CurrentTime = data.CurrentTime,
									ForceMarketOrder = true,
									QuoteId = null,
									GapPt = gapPt
								});
								visual.LogInfo($"[{num17}:{trade[connectorNo3].ConnectorName}]. CLOSE BUY {trade[connectorNo3].Symbol} at {trade[connectorNo3].FormatPrice(tradeCommandClose3.CommandPrice)}", data.CurrentTime);
								visual.TradeSignal(new TradeSignal
								{
									ConnectorNo = connectorNo3,
									Price = tradeCommandClose3.CommandPrice,
									Time = data.CurrentTime,
									Side = OrderSide.Sell
								});
							}
							foreach (TradeOrderInformation item4 in list5)
							{
								int connectorNo4 = item4.ConnectorNo;
								int gapPt2 = ((connectorNo4 == 0) ? ((int)Math.Round(data.GapBuyPt, 0)) : (-(int)Math.Round(data.GapSellPt, 0)));
								TradeCommandClose tradeCommandClose4 = trade[connectorNo4].CloseOrder(new TradeCommandCloseRequest
								{
									Order = item4,
									Reason = OrderReason.OpportunityClose,
									Fill = model.Providers[connectorNo4].Fill,
									CurrentTime = data.CurrentTime,
									ForceMarketOrder = true,
									QuoteId = null,
									GapPt = gapPt2
								});
								visual.LogInfo($"[{num17}:{trade[connectorNo4].ConnectorName}]. CLOSE SELL {trade[connectorNo4].Symbol} at {trade[connectorNo4].FormatPrice(tradeCommandClose4.CommandPrice)}", data.CurrentTime);
								visual.TradeSignal(new TradeSignal
								{
									ConnectorNo = connectorNo4,
									Price = tradeCommandClose4.CommandPrice,
									Time = data.CurrentTime,
									Side = OrderSide.Buy
								});
							}
							if (list4.Count == 0 && list5.Count == 0)
							{
								slotCycleClosedTime[num17] = data.CurrentTime;
								data.Mode[num17] = TwoLegStandardMode.WaitingSignal;
							}
						}
					}
					visual.Diagnostics(data.Clone());
				}
				if (model.TabMode.IsBacktest())
				{
					break;
				}
			}
			TradeProcessor.StopAll(trade, stopOrders, visual.LogError, visual.LogInfo);
			if (!model.TabMode.IsBacktest())
			{
				foreach (IConnector connectorEventSource in connectorEventSources)
				{
					try
					{
						connectorEventSource.Tick -= Connector_Tick;
						connectorEventSource.LoggedIn -= Connector_LoggedIn;
					}
					catch
					{
					}
				}
				for (int num20 = 0; num20 < connectors.Count; num20++)
				{
					ConnectorsFactory.Current.Release(connectors[num20], model.Providers[num20].CacheKey, visual.LogMessage);
				}
				connectorEventSources.Clear();
			}
			else
			{
				visual.GenerateStopEvent();
			}
			bool CanOpenSlot(int slotNo)
			{
				if (!algo.UseMartingale || slotNo == 0 || algo.SlotsCount <= 1)
				{
					if (algo.TradeIntervalMs > 0 && slotCycleClosedTime[slotNo] != default(DateTime) && (data.CurrentTime - slotCycleClosedTime[slotNo]).TotalMilliseconds < (double)algo.TradeIntervalMs)
					{
						return false;
					}
					return true;
				}
				return data.OrderProfitPt[slotNo - 1] < -algo.DrowdawnPt;
			}
			double GetNormalizedPointMoney(int slotNo)
			{
				double num21 = Math.Round(algo.Volume1 * GetSlotVolumeMultiplier(slotNo), 5);
				double num22 = point * num21 * algo.ContractSize1;
				if (!(num22 > 0.0))
				{
					return 1.0;
				}
				return num22;
			}
			void OpenBuyLock(int slotNo, bool buy, bool sell)
			{
				double num21 = GetSlotVolumeMultiplier(slotNo);
				double num22 = Math.Round(algo.Volume1 * num21, 5);
				double num23 = Math.Round(algo.Volume2 * num21, 5);
				if (buy)
				{
					TradeCommandOpen tradeCommandOpen = trade[0].OpenOrder(new TradeCommandOpenRequest
					{
						SlotNo = slotNo,
						Reason = OrderReason.OpportunityOpen,
						Fill = model.Providers[0].Fill,
						Side = OrderSide.Buy,
						Volume = num22,
						CurrentTime = data.CurrentTime,
						ForceMarketOrder = true,
						QuoteId = null
					});
					if (!string.IsNullOrEmpty(tradeCommandOpen.ResultError))
					{
						visual.LogError($"OPEN FAILED [{tradeCommandOpen.SlotNo}]. Error={tradeCommandOpen.ResultError}.", tradeCommandOpen.Time);
						return;
					}
					visual.LogInfo($"[{slotNo}:{trade[0].ConnectorName}]. BUY {trade[0].Symbol} {num22:G5} at {trade[0].FormatPrice(tradeCommandOpen.CommandPrice)} Gap={data.GapBuyPt} pt.", data.CurrentTime);
					visual.TradeSignal(new TradeSignal
					{
						ConnectorNo = 1,
						Price = tradeCommandOpen.CommandPrice,
						Time = data.CurrentTime,
						Side = OrderSide.Buy
					});
				}
				if (sell)
				{
					TradeCommandOpen tradeCommandOpen2 = trade[1].OpenOrder(new TradeCommandOpenRequest
					{
						SlotNo = slotNo,
						Reason = OrderReason.OpportunityOpen,
						Fill = model.Providers[1].Fill,
						Side = OrderSide.Sell,
						Volume = num23,
						CurrentTime = data.CurrentTime,
						ForceMarketOrder = true,
						QuoteId = null
					});
					visual.LogInfo($"[{slotNo}:{trade[1].ConnectorName}]. SELL {trade[1].Symbol} {num23:G5} at {trade[1].FormatPrice(tradeCommandOpen2.CommandPrice)} Gap={data.GapBuyPt} pt.", data.CurrentTime);
					visual.TradeSignal(new TradeSignal
					{
						ConnectorNo = 2,
						Price = tradeCommandOpen2.CommandPrice,
						Time = data.CurrentTime,
						Side = OrderSide.Sell
					});
				}
			}
			void OpenSellLock(int slotNo, bool buy, bool sell)
			{
				double num21 = GetSlotVolumeMultiplier(slotNo);
				double num22 = Math.Round(algo.Volume1 * num21, 5);
				double num23 = Math.Round(algo.Volume2 * num21, 5);
				if (sell)
				{
					TradeCommandOpen tradeCommandOpen = trade[0].OpenOrder(new TradeCommandOpenRequest
					{
						SlotNo = slotNo,
						Reason = OrderReason.OpportunityOpen,
						Fill = model.Providers[0].Fill,
						Side = OrderSide.Sell,
						Volume = num22,
						CurrentTime = data.CurrentTime,
						ForceMarketOrder = true,
						QuoteId = null
					});
					if (!string.IsNullOrEmpty(tradeCommandOpen.ResultError))
					{
						visual.LogError($"OPEN FAILED [{tradeCommandOpen.SlotNo}]. Error={tradeCommandOpen.ResultError}.", tradeCommandOpen.Time);
						return;
					}
					visual.LogInfo($"[{slotNo}:{trade[0].ConnectorName}]. SELL {trade[0].Symbol} {num22:G5} at {trade[0].FormatPrice(tradeCommandOpen.CommandPrice)} Gap={data.GapSellPt} pt.", data.CurrentTime);
					visual.TradeSignal(new TradeSignal
					{
						ConnectorNo = 1,
						Price = tradeCommandOpen.CommandPrice,
						Time = data.CurrentTime,
						Side = OrderSide.Sell
					});
				}
				if (buy)
				{
					TradeCommandOpen tradeCommandOpen2 = trade[1].OpenOrder(new TradeCommandOpenRequest
					{
						SlotNo = slotNo,
						Reason = OrderReason.OpportunityOpen,
						Fill = model.Providers[1].Fill,
						Side = OrderSide.Buy,
						Volume = num23,
						CurrentTime = data.CurrentTime,
						ForceMarketOrder = true,
						QuoteId = null
					});
					visual.LogInfo($"[{slotNo}:{trade[1].ConnectorName}]. BUY {trade[1].Symbol} {num23:G5} at {trade[1].FormatPrice(tradeCommandOpen2.CommandPrice)} Gap={data.GapSellPt} pt.", data.CurrentTime);
					visual.TradeSignal(new TradeSignal
					{
						ConnectorNo = 2,
						Price = tradeCommandOpen2.CommandPrice,
						Time = data.CurrentTime,
						Side = OrderSide.Buy
					});
				}
			}
		}
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			threadStopped.Set();
			stopOrders.Running = false;
		}
		double GetSlotVolumeMultiplier(int slotNo)
		{
			if (!algo.UseMartingale || algo.SlotsCount <= 1)
			{
				return 1.0;
			}
			double num21 = algo.MartingaleMultiplier;
			if (num21 <= 0.0)
			{
				num21 = 1.0;
			}
			return Math.Pow(num21, slotNo);
		}
	}

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private void LogMessage(object sender, LogEventArgs e)
	{
		if (e.EventType == LogEventType.Info)
		{
			visual.LogInfo(e.Message, e.TimeUtc);
		}
		else if (e.EventType == LogEventType.Warning)
		{
			visual.LogWarning(e.Message, e.TimeUtc);
		}
		else
		{
			visual.LogError(e.Message, e.TimeUtc);
		}
	}

	private void OnConnectorsLogin()
	{
		for (int i = 0; i < connectors.Count; i++)
		{
			connectors[i].Subscribe(symbols[i], model.Providers[i].GetSymbolId());
		}
	}

	private void Connector_LoggedIn(object sender, EventArgs e)
	{
		OnConnectorsLogin();
	}

	private void Connector_Tick(object sender, TickEventArgs e)
	{
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector))
		{
			return;
		}
		for (int i = 0; i < connectors.Count; i++)
		{
			if (symbols[i] == e.Symbol && connectors[i] == connector)
			{
				int digits = ((i == 1) ? algo.Digits2 : algo.Digits);
				double bid = Math.Round((double)e.Bid, digits);
				double ask = Math.Round((double)e.Ask, digits);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i, bid, ask);
				eventsQueue.Enqueue(algoTickEvent);
			}
		}
	}

	private void BuLoad_Click(object sender, RoutedEventArgs e)
	{
		PresetModel.LoadDialog(model);
	}

	private void BuSave_Click(object sender, RoutedEventArgs e)
	{
		PresetModel.SaveDialog(model);
	}

	private void BuAddProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.Providers, "provider", 2, showInternalProviders: false, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: true, marketOrdersOnly: true);
	}
}
