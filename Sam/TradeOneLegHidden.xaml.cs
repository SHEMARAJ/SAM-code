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
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegHidden;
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

public partial class TradeOneLegHidden : UserControl, ITradeTabInterface, ITradeVisualizerListener, ITradeProcessorListener, IComponentConnector
{
	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private AlgoOneLegHiddenModel algo;

	private AlgoControlModel control;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private AlgoOneLegHiddenDiagnosticsSetters diagnosticsSetters;

	private AlgoOneLegHiddenChartSetters liveChartSetters;

	private ITradeTabEventsReceiver eventsReceiver;

	private int[] slotSlippagesPt;

	private readonly List<IConnector> slowConnectors = new List<IConnector>();

	private readonly List<IConnector> signalConnectors = new List<IConnector>();

	private readonly List<string> slowSymbols = new List<string>();

	private readonly List<string> signalSymbols = new List<string>();

	private IConnector fastConnector;

	private readonly ThreadSafeQueue<AlgoEvent> eventsQueue = new ThreadSafeQueue<AlgoEvent>();

	private readonly ObjectPool<AlgoTickEvent> ticksPool = new ObjectPool<AlgoTickEvent>(20480, threadSafe: true, () => new AlgoTickEvent());

	public TradeOneLegHidden(Guid connectorId)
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
		algo = model.AlgoOneLegHidden;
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
		Stop(wait: false);
	}

	[SupportedOSPlatform("windows")]
	public void Start()
	{
		if (model.Started || stopOrders.Running)
		{
			return;
		}
		if (model.SlowProviders.Count < 2)
		{
			visual.LogWarning("You must select minimum 2 slow providers", DateTime.Now);
			return;
		}
		if (model.FastProviders.Count < 1)
		{
			visual.LogWarning("You must select minimum 1 fast provider", DateTime.Now);
			return;
		}
		if (model.Providers.Count > 0 && model.Providers.Count < 2)
		{
			visual.LogWarning("You must select minimum 2 signal providers? when if you are using it.", DateTime.Now);
			return;
		}
		model.Started = true;
		model.FeederOk = true;
		Dictionary<int, ProviderModel> dictionary = new Dictionary<int, ProviderModel>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		dictionary[0] = model.FastProviders[0];
		dictionary[1] = model.SlowProviders[0];
		dictionary[2] = model.SlowProviders[1];
		int num = (dictionary2[2] = algo.Digits);
		int value = (dictionary2[1] = num);
		dictionary2[0] = value;
		if (model.Providers.Count > 0)
		{
			dictionary[10] = model.Providers[0];
			dictionary[11] = model.Providers[1];
			dictionary2[10] = algo.Digits;
			dictionary2[11] = algo.Digits;
		}
		visual.Start(model, this, control, dictionary, dictionary2);
		diagnosticsSetters = AlgoOneLegHiddenDiagnostics.Configure(algo.Digits, model.Providers.Count > 0, algo.SlotsCount, visual);
		liveChartSetters = null;
		if (control.ViewChart)
		{
			liveChartSetters = AlgoOneLegHiddenDiagnostics.ConfigureCharts(algo.Digits, model.FastProviders, model.Providers, model.SlowProviders, visual);
		}
		if (control.ViewDebug)
		{
			AlgoOneLegHiddenDiagnostics.ConfigureDebug(diagnosticsSetters, visual);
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
				AlgoOneLegHiddenDiagnosticsSetters algoOneLegHiddenDiagnosticsSetters = diagnosticsSetters.Clone();
				algoOneLegHiddenDiagnosticsSetters.SetValues(data[i]);
				array[i] = algoOneLegHiddenDiagnosticsSetters;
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
		model.FeederOk = false;
		State.TabsConfig.Save();
	}

	public void SaveTraceInfo(string pathname)
	{
		model.SaveForBacktest(pathname);
	}

	public byte[] PrepareDiagnosticsToTrace(ITradeVisualizerDiagnosticsData data)
	{
		if (data is AlgoOneLegHiddenDiagnostics algoOneLegHiddenDiagnostics)
		{
			VEncoder vEncoder = new VEncoder();
			algoOneLegHiddenDiagnostics.Push(vEncoder);
			return vEncoder.ToArray();
		}
		return null;
	}

	public ITradeVisualizerDiagnosticsData GetDiagnosticsFromTrace(byte[] chunk)
	{
		AlgoOneLegHiddenDiagnostics algoOneLegHiddenDiagnostics = new AlgoOneLegHiddenDiagnostics(model.Providers.Count > 0, algo.SlotsCount);
		VDecoder decoder = new VDecoder(chunk);
		if (algoOneLegHiddenDiagnostics.Pop(decoder))
		{
			return algoOneLegHiddenDiagnostics;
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
				slotSlippagesPt[tradeCommandOpen.ResultOrder.SlotNo] = tradeCommandOpen.ResultOrder.OpenSlippagePt;
				visual.LogInfo($"OPEN OK [{tradeCommandOpen.SlotNo}]. Price {trade.FormatPrice(tradeCommandOpen.ResultOrder.OpenPrice)}. Slippage={tradeCommandOpen.ResultOrder.OpenSlippagePt} pt. Execution={tradeCommandOpen.ResultOrder.OpenExecutionTimeMs} ms.{((tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs} ms." : "")}", command.Time);
			}
			else if (!string.IsNullOrEmpty(tradeCommandOpen.ResultError))
			{
				visual.LogError($"OPEN FAILED [{tradeCommandOpen.SlotNo}]. Error={tradeCommandOpen.ResultError}.", command.Time);
			}
		}
		else if (command is TradeCommandClose { SilentSkip: false } tradeCommandClose)
		{
			if (tradeCommandClose.ResultOrder != null)
			{
				slotSlippagesPt[tradeCommandClose.ResultOrder.SlotNo] = tradeCommandClose.ResultOrder.CloseSlippagePt;
				visual.Order(tradeCommandClose.ResultOrder);
				visual.LogInfo($"CLOSE OK [{tradeCommandClose.ResultOrder.SlotNo}]. Price {trade.FormatPrice(tradeCommandClose.ResultOrder.ClosePrice)}. Slippage={tradeCommandClose.ResultOrder.CloseSlippagePt} pt. Execution={tradeCommandClose.ResultOrder.CloseExecutionTimeMs} ms.{((tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs} ms." : "")}", command.Time);
			}
			else if (!string.IsNullOrEmpty(tradeCommandClose.ResultError))
			{
				visual.LogError($"CLOSE FAILED [{tradeCommandClose.CommandOrder.SlotNo}]. Error={tradeCommandClose.ResultError}.", command.Time);
			}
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

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			slotSlippagesPt = new int[model.AlgoOneLegHidden.SlotsCount];
			atc.SignalsControl.Start();
			slowConnectors.Clear();
			slowSymbols.Clear();
			signalConnectors.Clear();
			signalSymbols.Clear();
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
					connector.Tick += SignalConnector_Tick;
					connector.LoggedIn += SignalConnector_LoggedIn;
					connectorStartScope.RememberEvents(connector, SignalConnector_Tick, SignalConnector_LoggedIn);
					signalConnectors.Add(connector);
					signalSymbols.Add(provider.Symbol);
				}
				foreach (ProviderModel slowProvider in model.SlowProviders)
				{
					slowProvider.Parent = model;
					IConnector connector2 = connectorStartScope.Open(slowProvider, _connectorId, visual.LogMessage);
					if (connector2 == null)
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
					connector2.Tick += SlowConnector_Tick;
					connector2.LoggedIn += SlowConnector_LoggedIn;
					connectorStartScope.RememberEvents(connector2, SlowConnector_Tick, SlowConnector_LoggedIn);
					slowConnectors.Add(connector2);
					slowSymbols.Add(slowProvider.Symbol);
				}
				model.FastProviders[0].Parent = model;
				fastConnector = connectorStartScope.Open(model.FastProviders[0], _connectorId, visual.LogMessage);
				if (fastConnector == null)
				{
					visual.LogError("Fast connector not found or not started", DateTime.UtcNow);
					((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
					{
						model.Started = false;
						model.FeederOk = false;
						State.TabsConfig.Save();
					}));
					return;
				}
				fastConnector.Tick += FastConnector_Tick;
				fastConnector.LoggedIn += FastConnector_LoggedIn;
				connectorStartScope.RememberEvents(fastConnector, FastConnector_Tick, FastConnector_LoggedIn);
				connectorStartScope.Commit();
				visual.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
				while (!threadStop.WaitOne(100))
				{
					bool flag = true;
					foreach (IConnector signalConnector in signalConnectors)
					{
						if (!signalConnector.IsLoggedIn())
						{
							flag = false;
						}
					}
					foreach (IConnector slowConnector in slowConnectors)
					{
						if (!slowConnector.IsLoggedIn())
						{
							flag = false;
						}
					}
					if (!fastConnector.IsLoggedIn())
					{
						flag = false;
					}
					if (flag)
					{
						visual.LogInfo(model.Title + " logged in.", DateTime.UtcNow);
						break;
					}
				}
				if (!threadStop.WaitOne(0))
				{
					OnFastConnectorLogin();
					OnSlowConnectorsLogin();
					OnSignalConnectorsLogin();
				}
			}
			else
			{
				int num = 1;
				List<string> list = new List<string>(num);
				CollectionsMarshal.SetCount(list, num);
				CollectionsMarshal.AsSpan(list)[0] = model.FastProviders[0].TicksPath;
				List<string> list2 = list;
				num = 1;
				List<int> list3 = new List<int>(num);
				CollectionsMarshal.SetCount(list3, num);
				CollectionsMarshal.AsSpan(list3)[0] = 0;
				List<int> list4 = list3;
				for (int num2 = 0; num2 < model.SlowProviders.Count; num2++)
				{
					list2.Add(model.SlowProviders[num2].TicksPath);
					list4.Add(num2 + 1);
				}
				if (model.Providers.Count > 0)
				{
					for (int num3 = 0; num3 < model.Providers.Count; num3++)
					{
						list2.Add(model.Providers[num3].TicksPath);
						list4.Add(num3 + 10);
					}
				}
				List<AlgoEvent> list5 = TradeVisualizer.PlayTicks(list2, list4, model.AlgoControl);
				eventsQueue.Enqueue(list5.ToArray());
			}
			bool flag2 = false;
			TradeProcessorSlot[][] array = new TradeProcessorSlot[model.SlowProviders.Count][];
			TradeProcessor[] array2 = new TradeProcessor[model.SlowProviders.Count];
			for (int num4 = 0; num4 < array2.Length; num4++)
			{
				array2[num4] = new TradeProcessor(this, model.Guid, algo.SlotsCount, num4 + 1, model.TabMode.IsBacktest() ? null : slowConnectors[num4], model.SlowProviders[num4], algo.Digits, algo.Point_, 0, model.TabMode.IsBacktest());
			}
			AlgoOneLegHiddenDiagnostics algoOneLegHiddenDiagnostics = new AlgoOneLegHiddenDiagnostics(model.Providers.Count > 0, algo.SlotsCount);
			ICloudOneLegHiddenStrategy cloudOneLegHiddenStrategy = null;
			cloudOneLegHiddenStrategy = new FactoryClient("Private7.1LegHidden", model).CreateStrategy((ICloudStrategyFactory x) => x.CreateOneLegHidden(model.Providers.Count > 0, model), visual.LogError);
			int num5 = 0;
			int num6 = 0;
			DateTime utcNow = DateTime.UtcNow;
			int[] array3 = new int[algo.SlotsCount];
			bool flag3 = false;
			DateTime dateTime = DateTime.MinValue;
			bool flag4 = true;
			bool flag5 = true;
			SessionController sessionController = new SessionController(model.AlgoOneLegHidden.SessionControl);
			while (!threadStop.WaitOne(0))
			{
				AlgoEvent[] array4 = eventsQueue.Dequeue(250);
				eventsQueue.Processed(array4.Length);
				if (cloudOneLegHiddenStrategy == null)
				{
					continue;
				}
				if (array4.Length == 0)
				{
					if ((DateTime.UtcNow - utcNow).TotalSeconds >= 1.0)
					{
						if (!model.TabMode.IsBacktest())
						{
							array4 = new AlgoEvent[1]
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
					algoOneLegHiddenDiagnostics.QueueSize = array4.Length;
				}
				AlgoEvent[] array5 = array4;
				foreach (AlgoEvent algoEvent in array5)
				{
					AlgoTickEvent algoTickEvent = null;
					algoOneLegHiddenDiagnostics.CurrentTime = DateTime.UtcNow;
					model.DashCurrentTime = algoOneLegHiddenDiagnostics.CurrentTime;
					model.DashSchedulerAction = model.CurrentSchedulerAction;
					double? num7 = null;
					if (slowConnectors.Count >= 2)
					{
						if (slowConnectors[0].Equity.HasValue)
						{
							num7 = (double)slowConnectors[0].Equity.Value;
						}
						if (slowConnectors[1].Equity.HasValue)
						{
							num7 = (num7.HasValue ? (num7 + (double)slowConnectors[1].Equity.Value) : new double?((double)slowConnectors[1].Equity.Value));
						}
					}
					model.DashLiveEquity = num7;
					if (algoEvent is AlgoTickEvent algoTickEvent2)
					{
						if (!algoTickEvent2.Valid())
						{
							continue;
						}
						if (algoTickEvent2 is AlgoBacktestTickEvent algoBacktestTickEvent)
						{
							algoOneLegHiddenDiagnostics.CurrentTime = algoBacktestTickEvent.Time;
							model.DashCurrentTime = algoOneLegHiddenDiagnostics.CurrentTime;
							algoOneLegHiddenDiagnostics.TicksDelayMs = algoBacktestTickEvent.TicksDelayMs;
							algoOneLegHiddenDiagnostics.QueueSize = algoBacktestTickEvent.QueueSize;
						}
						else
						{
							algoOneLegHiddenDiagnostics.TicksDelayMs = (DateTime.UtcNow - algoTickEvent2.CreationTime).TotalMilliseconds;
						}
						visual.Tick(algoTickEvent2.ConnectorNo, algoTickEvent2.Bid, algoTickEvent2.Ask, 0.0, 0.0, algoOneLegHiddenDiagnostics.CurrentTime, algoOneLegHiddenDiagnostics.TicksDelayMs, algoOneLegHiddenDiagnostics.QueueSize);
						algoOneLegHiddenDiagnostics.Type = DiagnosticsType.Tick;
						algoOneLegHiddenDiagnostics.ConnectorNo = algoTickEvent2.ConnectorNo;
						if (algoTickEvent2.ConnectorNo == 0)
						{
							if (algoTickEvent2.Bid != algoOneLegHiddenDiagnostics.FastBid || algoTickEvent2.Ask != algoOneLegHiddenDiagnostics.FastAsk)
							{
								algoOneLegHiddenDiagnostics.FastBid = algoTickEvent2.Bid;
								algoOneLegHiddenDiagnostics.FastAsk = algoTickEvent2.Ask;
								algoOneLegHiddenDiagnostics.FastTime = algoOneLegHiddenDiagnostics.CurrentTime;
								algoOneLegHiddenDiagnostics.FastPingMs = fastConnector?.PingMs;
								algoTickEvent = algoTickEvent2;
								array2[0].TickOnAnother(algoOneLegHiddenDiagnostics.CurrentTime);
								array2[1].TickOnAnother(algoOneLegHiddenDiagnostics.CurrentTime);
							}
						}
						else if (algoTickEvent2.ConnectorNo <= 2)
						{
							if (algoTickEvent2.Bid != algoOneLegHiddenDiagnostics.SlowBid[algoTickEvent2.ConnectorNo - 1] || algoTickEvent2.Ask != algoOneLegHiddenDiagnostics.SlowAsk[algoTickEvent2.ConnectorNo - 1])
							{
								algoOneLegHiddenDiagnostics.SlowBid[algoTickEvent2.ConnectorNo - 1] = algoTickEvent2.Bid;
								algoOneLegHiddenDiagnostics.SlowAsk[algoTickEvent2.ConnectorNo - 1] = algoTickEvent2.Ask;
								algoOneLegHiddenDiagnostics.SlowTime[algoTickEvent2.ConnectorNo - 1] = algoOneLegHiddenDiagnostics.CurrentTime;
								array2[algoTickEvent2.ConnectorNo - 1].Tick(algoTickEvent2.Bid, algoTickEvent2.Ask, algoOneLegHiddenDiagnostics.CurrentTime);
								array2[(algoTickEvent2.ConnectorNo - 1) ^ 1].TickOnAnother(algoOneLegHiddenDiagnostics.CurrentTime);
								algoTickEvent = algoTickEvent2;
							}
						}
						else if (algoTickEvent2.Bid != algoOneLegHiddenDiagnostics.SignalBid[algoTickEvent2.ConnectorNo - 10] || algoTickEvent2.Ask != algoOneLegHiddenDiagnostics.SignalAsk[algoTickEvent2.ConnectorNo - 10])
						{
							algoOneLegHiddenDiagnostics.SignalBid[algoTickEvent2.ConnectorNo - 10] = algoTickEvent2.Bid;
							algoOneLegHiddenDiagnostics.SignalAsk[algoTickEvent2.ConnectorNo - 10] = algoTickEvent2.Ask;
							algoOneLegHiddenDiagnostics.SignalTime[algoTickEvent2.ConnectorNo - 10] = algoOneLegHiddenDiagnostics.CurrentTime;
							array2[0].TickOnAnother(algoOneLegHiddenDiagnostics.CurrentTime);
							array2[1].TickOnAnother(algoOneLegHiddenDiagnostics.CurrentTime);
							algoTickEvent = algoTickEvent2;
						}
						if (!flag2 && algoTickEvent != null)
						{
							flag2 = algoOneLegHiddenDiagnostics.FastBid > 0.0 && algoOneLegHiddenDiagnostics.FastAsk > 0.0;
							for (int num8 = 0; num8 < algoOneLegHiddenDiagnostics.SlowBid.Length; num8++)
							{
								if (algoOneLegHiddenDiagnostics.SlowBid[num8] == 0.0)
								{
									flag2 = false;
								}
								if (algoOneLegHiddenDiagnostics.SlowAsk[num8] == 0.0)
								{
									flag2 = false;
								}
							}
							if (algoOneLegHiddenDiagnostics.SignalBid.Length != 0)
							{
								for (int num9 = 0; num9 < algoOneLegHiddenDiagnostics.SignalBid.Length; num9++)
								{
									if (algoOneLegHiddenDiagnostics.SignalBid[num9] == 0.0)
									{
										flag2 = false;
									}
									if (algoOneLegHiddenDiagnostics.SignalAsk[num9] == 0.0)
									{
										flag2 = false;
									}
								}
							}
						}
						if (flag2)
						{
							double totalSeconds = (algoOneLegHiddenDiagnostics.CurrentTime - algoOneLegHiddenDiagnostics.SlowTime[0]).TotalSeconds;
							double totalSeconds2 = (algoOneLegHiddenDiagnostics.CurrentTime - algoOneLegHiddenDiagnostics.SlowTime[1]).TotalSeconds;
							bool flag6 = totalSeconds <= 15.0;
							bool flag7 = totalSeconds2 <= 15.0;
							bool flag8 = flag6 & flag7;
							if (flag8 != model.FeederOk)
							{
								model.FeederOk = flag8;
								if (!flag8)
								{
									algoTickEvent = null;
									if ((DateTime.UtcNow - dateTime).TotalSeconds >= 15.0)
									{
										dateTime = DateTime.UtcNow;
										if (model.TabMode.IsStandard())
										{
											OnSlowConnectorsLogin();
										}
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
						algoOneLegHiddenDiagnostics.Type = DiagnosticsType.CommandCompleted;
						algoOneLegHiddenDiagnostics.ConnectorNo = 0;
					}
					else if (algoEvent is AlgoHeartBeatEvent)
					{
						algoOneLegHiddenDiagnostics.Type = DiagnosticsType.Heartbeat;
						algoOneLegHiddenDiagnostics.ConnectorNo = 0;
					}
					if (!flag2)
					{
						continue;
					}
					if (algoTickEvent != null)
					{
						cloudOneLegHiddenStrategy.NewTick(algoTickEvent.ConnectorNo, algoOneLegHiddenDiagnostics);
						if (algoTickEvent.ConnectorNo == 0)
						{
							if (!flag4 && (algoOneLegHiddenDiagnostics.GapBuyPt[0] <= 0 || algoOneLegHiddenDiagnostics.GapBuyPt[1] <= 0))
							{
								flag4 = true;
							}
							if (!flag5 && (algoOneLegHiddenDiagnostics.GapSellPt[0] >= 0 || algoOneLegHiddenDiagnostics.GapSellPt[1] >= 0))
							{
								flag5 = true;
							}
						}
					}
					bool flag9 = false;
					for (int num10 = 0; num10 < array2.Length; num10++)
					{
						array[num10] = array2[num10].GetSlots();
						if (array[num10] == null)
						{
							flag9 = true;
						}
					}
					if (!flag9)
					{
						if (sessionController.State == SessionState.Emergency)
						{
							array2[0].EmergencyClose();
							array2[1].EmergencyClose();
						}
						sessionController.Begin();
						if (sessionController.CanCheckEmergency(algoOneLegHiddenDiagnostics.CurrentTime))
						{
							sessionController.ProcessEmergency(array2[0].SlotsOrdersCount, array2[0].LiveOrdersCount);
							sessionController.ProcessEmergency(array2[1].SlotsOrdersCount, array2[1].LiveOrdersCount);
						}
						bool flag10 = false;
						for (int num11 = 0; num11 < algo.SlotsCount; num11++)
						{
							TradeOrderInformation tradeOrderInformation = null;
							TradeOrderInformation tradeOrderInformation2 = null;
							TradeOrderInformation tradeOrderInformation3 = null;
							int num12 = 0;
							double num13 = 0.0;
							for (int num14 = 0; num14 < array2.Length; num14++)
							{
								foreach (TradeOrderInformation value in array[num14][num11].Orders.Values)
								{
									tradeOrderInformation3 = value;
									if (tradeOrderInformation3.Side == OrderSide.Buy)
									{
										tradeOrderInformation = tradeOrderInformation3;
										num12 += tradeOrderInformation.ProfitPt;
										num13 += tradeOrderInformation.Volume;
									}
									else
									{
										tradeOrderInformation2 = tradeOrderInformation3;
										num12 += tradeOrderInformation2.ProfitPt;
										num13 -= tradeOrderInformation2.Volume;
									}
								}
							}
							algoOneLegHiddenDiagnostics.SlotSessionBalancePt[num11] = (int)Math.Round(array2[0].SlotSessionBalancePt[num11] + array2[1].SlotSessionBalancePt[num11], 0);
							algoOneLegHiddenDiagnostics.SlotOrderVolume[num11] = num13;
							algoOneLegHiddenDiagnostics.SlotFloatingProfitPt[num11] = num12;
							algoOneLegHiddenDiagnostics.SlotCombinationsBalancePt[num11] = array3[num11];
							algoOneLegHiddenDiagnostics.SlotHiddenProfitPt[num11] = algoOneLegHiddenDiagnostics.SlotSessionBalancePt[num11] + algoOneLegHiddenDiagnostics.SlotFloatingProfitPt[num11] - algoOneLegHiddenDiagnostics.SlotCombinationsBalancePt[num11];
							if ((tradeOrderInformation == null && tradeOrderInformation2 == null) || (tradeOrderInformation != null && tradeOrderInformation2 != null))
							{
								if (flag3)
								{
									array3[num11] += algoOneLegHiddenDiagnostics.SlotHiddenProfitPt[num11];
									algoOneLegHiddenDiagnostics.SlotHiddenProfitPt[num11] = 0;
									algoOneLegHiddenDiagnostics.SlotCombinationsBalancePt[num11] = array3[num11];
									flag3 = false;
								}
								int num15 = 0;
								if (!flag10 && algoTickEvent != null && algoTickEvent.ConnectorNo == 0 && sessionController.CanOpenOpportunities)
								{
									int indexToFindLongSignal = 0;
									int indexToFindShortSignal = 0;
									if (tradeOrderInformation != null && tradeOrderInformation2 != null)
									{
										indexToFindLongSignal = tradeOrderInformation2.ConnectorNo - 1;
										indexToFindShortSignal = tradeOrderInformation.ConnectorNo - 1;
									}
									bool allowLong = model.AllowOpenLong && (flag4 || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
									bool allowShort = model.AllowOpenShort && (flag5 || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
									num15 = cloudOneLegHiddenStrategy.GetTradeDirection(num11, indexToFindLongSignal, indexToFindShortSignal, tradeOrderInformation?.OpenTime, tradeOrderInformation2?.OpenTime, algoOneLegHiddenDiagnostics, allowLong, allowShort);
								}
								if (num15 == 0)
								{
									num15 = atc.SignalsControl.GetTradeDirection();
								}
								if (num15 > 0)
								{
									model.DashSignals++;
									if (tradeOrderInformation == null && tradeOrderInformation2 == null)
									{
										flag10 = true;
										TradeCommandOpen tradeCommandOpen = array2[0].OpenOrder(new TradeCommandOpenRequest
										{
											SlotNo = num11,
											Reason = OrderReason.OpportunityOpen,
											Fill = model.SlowProviders[0].Fill,
											Side = OrderSide.Buy,
											FastPrice = algoOneLegHiddenDiagnostics.FastAsk,
											Volume = algo.Volume1,
											CurrentTime = algoOneLegHiddenDiagnostics.CurrentTime,
											ForceMarketOrder = false,
											QuoteId = null
										});
										visual.LogInfo($"BUY {array2[0].Symbol} {algo.Volume1:G8} at {array2[0].FormatPrice(tradeCommandOpen.CommandPrice)} Gap={algoOneLegHiddenDiagnostics.GapBuyPt[0]} pt.", algoOneLegHiddenDiagnostics.CurrentTime);
										visual.TradeSignal(new TradeSignal
										{
											ConnectorNo = 1,
											Price = tradeCommandOpen.CommandPrice,
											Time = algoOneLegHiddenDiagnostics.CurrentTime,
											Side = OrderSide.Buy
										});
										num6 = 1;
										num5 = 2;
									}
									else
									{
										flag10 = true;
										TradeCommandClose tradeCommandClose = array2[tradeOrderInformation2.ConnectorNo - 1].CloseOrder(new TradeCommandCloseRequest
										{
											Order = tradeOrderInformation2,
											FastPrice = algoOneLegHiddenDiagnostics.FastAsk,
											Reason = OrderReason.OpportunityOpen,
											Fill = model.SlowProviders[tradeOrderInformation2.ConnectorNo - 1].Fill,
											CurrentTime = algoOneLegHiddenDiagnostics.CurrentTime,
											ForceMarketOrder = false,
											QuoteId = null,
											GapPt = (int)Math.Round((double)algoOneLegHiddenDiagnostics.GapBuyPt[tradeOrderInformation2.ConnectorNo - 1], 0)
										});
										visual.LogInfo("CLOSE SELL FOR OPEN BUY " + array2[tradeOrderInformation2.ConnectorNo - 1].Symbol + " at " + array2[tradeOrderInformation2.ConnectorNo - 1].FormatPrice(tradeCommandClose.CommandPrice), algoOneLegHiddenDiagnostics.CurrentTime);
										visual.TradeSignal(new TradeSignal
										{
											ConnectorNo = tradeOrderInformation2.ConnectorNo,
											Price = tradeCommandClose.CommandPrice,
											Time = algoOneLegHiddenDiagnostics.CurrentTime,
											Side = OrderSide.Buy
										});
										num6 = tradeOrderInformation2.ConnectorNo;
										num5 = ((tradeOrderInformation2.ConnectorNo != 1) ? 1 : 2);
										if (!algo.UseMixer)
										{
											num5 = num6;
										}
									}
								}
								else if (num15 < 0)
								{
									model.DashSignals++;
									if (tradeOrderInformation == null && tradeOrderInformation2 == null)
									{
										flag10 = true;
										TradeCommandOpen tradeCommandOpen2 = array2[0].OpenOrder(new TradeCommandOpenRequest
										{
											SlotNo = num11,
											Reason = OrderReason.OpportunityOpen,
											Fill = model.SlowProviders[0].Fill,
											Side = OrderSide.Sell,
											FastPrice = algoOneLegHiddenDiagnostics.FastBid,
											Volume = algo.Volume1,
											CurrentTime = algoOneLegHiddenDiagnostics.CurrentTime,
											ForceMarketOrder = false,
											QuoteId = null
										});
										visual.LogInfo($"SELL {array2[0].Symbol} {algo.Volume1:G8} at {array2[0].FormatPrice(tradeCommandOpen2.CommandPrice)} Gap={algoOneLegHiddenDiagnostics.GapSellPt[0]} pt.", algoOneLegHiddenDiagnostics.CurrentTime);
										visual.TradeSignal(new TradeSignal
										{
											ConnectorNo = 1,
											Price = tradeCommandOpen2.CommandPrice,
											Time = algoOneLegHiddenDiagnostics.CurrentTime,
											Side = OrderSide.Sell
										});
										num6 = 1;
										num5 = 2;
									}
									else
									{
										flag10 = true;
										TradeCommandClose tradeCommandClose2 = array2[tradeOrderInformation.ConnectorNo - 1].CloseOrder(new TradeCommandCloseRequest
										{
											Order = tradeOrderInformation,
											FastPrice = algoOneLegHiddenDiagnostics.FastBid,
											Reason = OrderReason.OpportunityOpen,
											Fill = model.SlowProviders[tradeOrderInformation.ConnectorNo - 1].Fill,
											CurrentTime = algoOneLegHiddenDiagnostics.CurrentTime,
											ForceMarketOrder = false,
											QuoteId = null,
											GapPt = (int)Math.Round((double)algoOneLegHiddenDiagnostics.GapSellPt[tradeOrderInformation.ConnectorNo - 1], 0)
										});
										visual.LogInfo("CLOSE BUY FOR OPEN SELL " + array2[tradeOrderInformation.ConnectorNo - 1].Symbol + " at " + array2[tradeOrderInformation.ConnectorNo - 1].FormatPrice(tradeCommandClose2.CommandPrice), algoOneLegHiddenDiagnostics.CurrentTime);
										visual.TradeSignal(new TradeSignal
										{
											ConnectorNo = tradeOrderInformation.ConnectorNo,
											Price = tradeCommandClose2.CommandPrice,
											Time = algoOneLegHiddenDiagnostics.CurrentTime,
											Side = OrderSide.Sell
										});
										num6 = tradeOrderInformation.ConnectorNo;
										num5 = ((tradeOrderInformation.ConnectorNo != 1) ? 1 : 2);
										if (!algo.UseMixer)
										{
											num5 = num6;
										}
									}
								}
								if (flag10)
								{
									cloudOneLegHiddenStrategy.EntryConfirmed(algoOneLegHiddenDiagnostics);
								}
								continue;
							}
							if (tradeOrderInformation3.Side == OrderSide.Buy)
							{
								flag4 = false;
							}
							if (tradeOrderInformation3.Side == OrderSide.Sell)
							{
								flag5 = false;
							}
							bool flag11 = false;
							if (algoTickEvent != null && cloudOneLegHiddenStrategy.CheckCloseConditions(num11, algoOneLegHiddenDiagnostics, num6, tradeOrderInformation3.Side == OrderSide.Buy, slotSlippagesPt[num11]))
							{
								flag11 = true;
							}
							if (!flag11)
							{
								flag11 = atc.SignalsControl.GetCloseSignal();
							}
							if (!flag11)
							{
								flag11 = model.CurrentSchedulerAction == TradeSchedulerAction.CloseAll;
							}
							if (flag11)
							{
								double volume = algo.Volume1;
								if (num5 == 0)
								{
									num5 = 1;
								}
								if (num5 == 2)
								{
									volume = algo.Volume2;
								}
								TradeCommandOpen tradeCommandOpen3 = array2[num5 - 1].OpenOrder(new TradeCommandOpenRequest
								{
									SlotNo = num11,
									Reason = OrderReason.OpportunityClose,
									Fill = model.SlowProviders[num5 - 1].Fill,
									Side = ((tradeOrderInformation3.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy),
									FastPrice = ((tradeOrderInformation3.Side == OrderSide.Buy) ? algoOneLegHiddenDiagnostics.FastBid : algoOneLegHiddenDiagnostics.FastAsk),
									Volume = volume,
									CurrentTime = algoOneLegHiddenDiagnostics.CurrentTime,
									ForceMarketOrder = false,
									QuoteId = null
								});
								visual.LogInfo($"OPEN {((tradeOrderInformation3.Side == OrderSide.Buy) ? "SELL FOR CLOSE" : "BUY FOR CLOSE")} {array2[num5 - 1].Symbol} at {array2[num5 - 1].FormatPrice(tradeCommandOpen3.CommandPrice)} by {cloudOneLegHiddenStrategy.CloseReason}", algoOneLegHiddenDiagnostics.CurrentTime);
								visual.TradeSignal(new TradeSignal
								{
									ConnectorNo = num5,
									Price = tradeCommandOpen3.CommandPrice,
									Time = algoOneLegHiddenDiagnostics.CurrentTime,
									Side = ((tradeOrderInformation3.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy)
								});
								flag3 = true;
								cloudOneLegHiddenStrategy.ExitConfirmed(algoOneLegHiddenDiagnostics);
							}
						}
						algoOneLegHiddenDiagnostics.SessionProfitPt = 0;
						for (int num16 = 0; num16 < algo.SlotsCount; num16++)
						{
							algoOneLegHiddenDiagnostics.SessionProfitPt += algoOneLegHiddenDiagnostics.SlotSessionBalancePt[num16] + algoOneLegHiddenDiagnostics.SlotFloatingProfitPt[num16];
						}
						sessionController.ProcessDrawdown(sessionController.InitialBalancePt + (double)algoOneLegHiddenDiagnostics.SessionProfitPt);
						algoOneLegHiddenDiagnostics.InitialBalancePt = (int)sessionController.InitialBalancePt;
						algoOneLegHiddenDiagnostics.CurrentEquityPt = algoOneLegHiddenDiagnostics.InitialBalancePt + algoOneLegHiddenDiagnostics.SessionProfitPt;
						algoOneLegHiddenDiagnostics.MaximumDrawdownPt = (int)sessionController.MaximumDrawdownPt;
						algoOneLegHiddenDiagnostics.DrawdownThresholdPt = (int)sessionController.DrawdownEquityThresholdPt;
						if (sessionController.StateChanged)
						{
							if (sessionController.State == SessionState.DrawdownReached)
							{
								visual.LogError("Drawdown reached", algoOneLegHiddenDiagnostics.CurrentTime);
							}
							if (sessionController.State == SessionState.Emergency)
							{
								visual.LogError("Emergency", algoOneLegHiddenDiagnostics.CurrentTime);
							}
						}
						model.DashSessionProfitPt = algoOneLegHiddenDiagnostics.SessionProfitPt;
					}
					visual.Diagnostics(algoOneLegHiddenDiagnostics.Clone());
				}
				if (model.TabMode.IsBacktest())
				{
					break;
				}
			}
			TradeProcessor.StopAll(array2, stopOrders, visual.LogError, visual.LogInfo);
			if (!model.TabMode.IsBacktest())
			{
				fastConnector.Tick -= FastConnector_Tick;
				fastConnector.LoggedIn -= FastConnector_LoggedIn;
				ConnectorsFactory.Current.Release(fastConnector, model.FastProviders[0].CacheKey, visual.LogMessage);
				for (int num17 = 0; num17 < slowConnectors.Count; num17++)
				{
					IConnector connector3 = slowConnectors[num17];
					connector3.Tick -= SlowConnector_Tick;
					connector3.LoggedIn -= SlowConnector_LoggedIn;
					ConnectorsFactory.Current.Release(connector3, model.SlowProviders[num17].CacheKey, visual.LogMessage);
				}
				for (int num18 = 0; num18 < signalConnectors.Count; num18++)
				{
					IConnector connector4 = signalConnectors[num18];
					connector4.Tick -= SignalConnector_Tick;
					connector4.LoggedIn -= SignalConnector_LoggedIn;
					ConnectorsFactory.Current.Release(connector4, model.Providers[num18].CacheKey, visual.LogMessage);
				}
			}
			else
			{
				visual.GenerateStopEvent();
			}
		}
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			threadStopped.Set();
			stopOrders.Running = false;
		}
	}

	private void OnFastConnectorLogin()
	{
		fastConnector.Subscribe(model.FastProviders[0].Symbol, model.FastProviders[0].GetSymbolId());
	}

	private void FastConnector_LoggedIn(object sender, EventArgs e)
	{
		OnFastConnectorLogin();
	}

	private void OnSlowConnectorsLogin()
	{
		for (int i = 0; i < slowConnectors.Count; i++)
		{
			slowConnectors[i].Subscribe(slowSymbols[i], model.SlowProviders[i].GetSymbolId());
		}
	}

	private void SlowConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSlowConnectorsLogin();
	}

	private void OnSignalConnectorsLogin()
	{
		for (int i = 0; i < signalConnectors.Count; i++)
		{
			signalConnectors[i].Subscribe(signalSymbols[i], model.Providers[i].GetSymbolId());
		}
	}

	private void SignalConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSignalConnectorsLogin();
	}

	private void FastConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Bid > 0m && e.Ask > 0m && e.Symbol == model.FastProviders[0].Symbol)
		{
			double bid = Math.Round((double)e.Bid, algo.Digits);
			double ask = Math.Round((double)e.Ask, algo.Digits);
			AlgoTickEvent algoTickEvent = ticksPool.Get();
			algoTickEvent.Initialize(0, bid, ask);
			eventsQueue.Enqueue(algoTickEvent);
		}
	}

	private void SignalConnector_Tick(object sender, TickEventArgs e)
	{
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector))
		{
			return;
		}
		for (int i = 0; i < signalConnectors.Count; i++)
		{
			if (signalSymbols[i] == e.Symbol && signalConnectors[i] == connector)
			{
				double bid = Math.Round((double)e.Bid, algo.Digits);
				double ask = Math.Round((double)e.Ask, algo.Digits);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i + 10, bid, ask);
				eventsQueue.Enqueue(algoTickEvent);
			}
		}
	}

	private void SlowConnector_Tick(object sender, TickEventArgs e)
	{
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector))
		{
			return;
		}
		for (int i = 0; i < slowConnectors.Count; i++)
		{
			if (slowSymbols[i] == e.Symbol && slowConnectors[i] == connector)
			{
				double bid = Math.Round((double)e.Bid, algo.Digits);
				double ask = Math.Round((double)e.Ask, algo.Digits);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i + 1, bid, ask);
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

	private void BuAddFastProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.FastProviders, "fast", 1, showInternalProviders: true, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddSignalProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.Providers, "signal", 2, showInternalProviders: true, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddSlowProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.SlowProviders, "slow", 2, showInternalProviders: false, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: true);
	}
}
