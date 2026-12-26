using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Serilog;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Westernpips.Private7.Cloud.Abstractions.Processors;
using Westernpips.Shared;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Models;
using Sam.Models.Algo;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Tabs.TradeTabs.Controllers;
using Sam.Tabs.TradeTabs.TradeProcessor;
using Yummy.Utils;

namespace Sam;

public partial class TradeLatency : UserControl, ITradeTabInterface, ITradeVisualizerListener, ITradeProcessorListener, IComponentConnector
{
	private Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private TabModel model;

	private AlgoLatencyModel algo;

	private AlgoControlModel control;

	private VEncoder diagnosticsEncoder = new VEncoder();

	private AlgoLatencyDiagnostics data;

	private double? rawFastBid;

	private double? rawFastAsk;

	private ICloudLatencyStrategy strategy;

	private SessionController sessionController;

	private EquityControlController equityController;

	private ExecutionControl executionController;

	private SlippageController slippageController;

	private volatile string executionStopReason;

	private bool controlStopRequested;

	private AbuseControlProcessor abuseControlProcessor;

	private ConnectorsConfig fastsConfig;

	private ConnectorsConfig signalsConfig;

	private ConnectorsConfig slowsConfig;

	private HashSet<string> tpCloseModifiedOrderIds = new HashSet<string>();

	private ITradeVisualizerDiagnosticsSetters diagnosticsSetters;

	private ITradeVisualizerChartSetters liveChartSetters;

	private ITradeTabEventsReceiver eventsReceiver;

	private ITradeProcessorListener listener;

	private List<IConnector> fastConnectors = new List<IConnector>();

	private List<IConnector> signalConnectors = new List<IConnector>();

	private List<IConnector> slowConnectors = new List<IConnector>();

	private List<string> fastSymbols = new List<string>();

	private List<string> signalsSymbols = new List<string>();

	private List<string> slowSymbols = new List<string>();

	private List<int> fastDigits = new List<int>();

	private List<int> signalsDigits = new List<int>();

	private List<int> slowDigits = new List<int>();

	private List<TradeOrderInformation>[] slotExitAllOrderResults = Array.Empty<List<TradeOrderInformation>>();

	private ThreadSafeQueue<AlgoEvent> eventsQueue = new ThreadSafeQueue<AlgoEvent>();

	private ObjectPool<AlgoTickEvent> ticksPool = new ObjectPool<AlgoTickEvent>(20480, threadSafe: true, () => new AlgoTickEvent());

	private bool isSlowProvidersSubscribed;

	private bool tradeStopOrders;

	private bool cheshTradeStopOrders;

	private int sendTotal = 5;

	private double max_trall_profit;

	private double trall_profit;

	private string code = "Private7.Latency";

	private bool[] slotExitAllModeStarted = Array.Empty<bool>();

	private int[] slotBrokerIndexForEntry1 = Array.Empty<int>();

	private int[] slotBrokerIndexWithVirtualPosition = Array.Empty<int>();

	private int[] slotLastRealOperationBrokerIndex = Array.Empty<int>();

	private int[] slotCloseOrderSlippages = Array.Empty<int>();

	private double[] slotVirtualSignalPrice = Array.Empty<double>();

	private string[] slotCloseReason = Array.Empty<string>();

	private int[] slotPendingEntryDirection = Array.Empty<int>();

	private bool[] slotPendingEntryReversed = Array.Empty<bool>();

	private DateTime[] slotPendingEntryTime = Array.Empty<DateTime>();

	private int[] slotPendingEntryConnectorNo = Array.Empty<int>();

	private DateTime[] slotVirtualSignalTime = Array.Empty<DateTime>();

	private AlgoTriggers[] triggers = Array.Empty<AlgoTriggers>();

	private SlotRealOperation[] slotLastRealOperation = Array.Empty<SlotRealOperation>();

	private TradeOpportunityInformation[] slotOpportunities = Array.Empty<TradeOpportunityInformation>();

	private LatencyMode[] slotBeforeConfirmationMode = Array.Empty<LatencyMode>();

	private TradeProcessor[] trade;

	private AlgoEvent[] heartBeatEventArray = new AlgoEvent[1]
	{
		new AlgoHeartBeatEvent()
	};

	private TradeProcessorSlot[][] slots;

	public TradeLatency(Guid connectorId, TabModel model)
	{
		InitializeComponent();
		_connectorId = connectorId;
		this.model = model;
		control = model.AlgoControl;
		algo = model.AlgoLatency;
		fastsConfig = new ConnectorsConfig(1, 10, visible: true, "Fast", 0, showInternalProviders: true);
		signalsConfig = new ConnectorsConfig(0, 2, visible: true, "Signal", 10, showInternalProviders: true);
		slowsConfig = new ConnectorsConfig(1, 2, visible: true, "Slow", 20, showInternalProviders: false);
	}

	public void InitializeTab(ITradeTabEventsReceiver eventsReceiver)
	{
		this.eventsReceiver = eventsReceiver;
		if (model.AlgoLatency != null && model.AlgoLatency.EquityControl != null)
		{
			model.AlgoLatency.EquityControl.SlowCount = model.SlowProviders.Count;
			if (!isSlowProvidersSubscribed)
			{
				isSlowProvidersSubscribed = true;
				model.SlowProviders.CollectionChanged += SlowProviders_CollectionChanged;
			}
		}
		propGroup.Source = GetAlgoPropertyGridModel();
		if (model.TabMode.IsBacktestMulti())
		{
			btMulti.Visibility = Visibility.Visible;
			Grid.SetRow(btMulti, 0);
			Grid.SetRowSpan(btMulti, 1);
			Grid.SetRow(visual, 2);
			Grid.SetRowSpan(visual, 1);
			btMulti.InitializeTab(model);
		}
		gbFastProviders.Visibility = ((!fastsConfig.Visible) ? Visibility.Collapsed : Visibility.Visible);
		gbSignalsProviders.Visibility = ((!signalsConfig.Visible) ? Visibility.Collapsed : Visibility.Visible);
		gbSlowProviders.Visibility = ((!slowsConfig.Visible) ? Visibility.Collapsed : Visibility.Visible);
		gbFastProvidersHeader.Text = fastsConfig.Name;
		gbSignalsProvidersHeader.Text = signalsConfig.Name;
		gbSlowProvidersHeader.Text = slowsConfig.Name;
		if (model.TabMode.IsAnalysis())
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
			{
				Start();
			}), Array.Empty<object>());
		}
	}

	private void SlowProviders_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
	{
		if (model.AlgoLatency != null && model.AlgoLatency.EquityControl != null)
		{
			model.AlgoLatency.EquityControl.SlowCount = model.SlowProviders.Count;
		}
		propGroup.CheckInteractivity();
	}

	public void Start()
	{
		if (model.Started || stopOrders.Running || !CheckRequiredProviders(model.FastProviders, fastsConfig) || !CheckRequiredProviders(model.Providers, signalsConfig) || !CheckRequiredProviders(model.SlowProviders, slowsConfig))
		{
			return;
		}
		model.Started = true;
		model.FeederOk = true;
		if (model.TabMode.IsBacktestMulti() && !btMulti.OnStartThreadPrepare(visual))
		{
			model.Started = false;
			model.FeederOk = false;
			return;
		}
		Dictionary<int, ProviderModel> dictionary = new Dictionary<int, ProviderModel>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int i = 0; i < model.FastProviders.Count; i++)
		{
			dictionary[i + fastsConfig.ConnectorNoOffset] = model.FastProviders[i];
			dictionary2[i + fastsConfig.ConnectorNoOffset] = GetAlgoDigits(i + fastsConfig.ConnectorNoOffset);
		}
		for (int j = 0; j < model.Providers.Count; j++)
		{
			dictionary[j + signalsConfig.ConnectorNoOffset] = model.Providers[j];
			dictionary2[j + signalsConfig.ConnectorNoOffset] = GetAlgoDigits(j + signalsConfig.ConnectorNoOffset);
		}
		for (int k = 0; k < model.SlowProviders.Count; k++)
		{
			dictionary[k + slowsConfig.ConnectorNoOffset] = model.SlowProviders[k];
			dictionary2[k + slowsConfig.ConnectorNoOffset] = GetAlgoDigits(k + slowsConfig.ConnectorNoOffset);
		}
		visual.Start(model, this, control, dictionary, dictionary2);
		diagnosticsSetters = CreateDiagnosticsSetters();
		liveChartSetters = (control.ViewChart ? CreateChartSetters() : null);
		if (control.ViewDebug)
		{
			diagnosticsSetters.ConfigureDebug(visual);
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

	private bool CheckRequiredProviders(ObservableCollection<ProviderModel> providers, ConnectorsConfig config)
	{
		if (!config.Visible)
		{
			return true;
		}
		if (providers.Count < config.MinimumCount)
		{
			return false;
		}
		return true;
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
		if (model.TabMode.IsBacktestMulti())
		{
			btMulti.OnStop(visual);
		}
		model.RestoreScheduler();
	}

	void ITradeVisualizerListener.OnStop()
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			OnStopFromVisualInvoked();
		}), Array.Empty<object>());
	}

	private void OnStopFromVisualInvoked()
	{
		Stop(wait: false);
		if (model.TabMode.IsBacktestMulti() && btMulti.OnStoppedOneBacktest(visual))
		{
			Start();
		}
	}

	void ITradeVisualizerListener.ShowDiagnostics(ITradeVisualizerDiagnosticsData data)
	{
		diagnosticsSetters.SetValues(data);
	}

	void ITradeVisualizerListener.ShowChart(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] liveOrders, TradeSignal[] tradeSignals, TradeOpportunityInformation[] opportunities)
	{
		liveChartSetters?.ShowChart(data, liveOrders, tradeSignals, opportunities);
	}

	public ITradeVisualizerDebugData[] GetDebug(List<ITradeVisualizerDiagnosticsData> data)
	{
		if (data != null && data.Count > 0)
		{
			ITradeVisualizerDebugData[] array = new ITradeVisualizerDebugData[data.Count];
			for (int i = 0; i < data.Count; i++)
			{
				ITradeVisualizerDiagnosticsSetters tradeVisualizerDiagnosticsSetters = diagnosticsSetters.Clone();
				tradeVisualizerDiagnosticsSetters.SetValues(data[i]);
				array[i] = tradeVisualizerDiagnosticsSetters;
			}
			return array;
		}
		return Array.Empty<ITradeVisualizerDebugData>();
	}

	public void SaveTraceInfo(string pathname)
	{
		model.SaveForBacktest(pathname);
	}

	public byte[] PrepareDiagnosticsToTrace(ITradeVisualizerDiagnosticsData data)
	{
		diagnosticsEncoder.Reset();
		data.Push(diagnosticsEncoder);
		return diagnosticsEncoder.ToArray();
	}

	public ITradeVisualizerDiagnosticsData GetDiagnosticsFromTrace(byte[] chunk)
	{
		ITradeVisualizerDiagnosticsData tradeVisualizerDiagnosticsData = CreateDiagnostics();
		VDecoder decoder = new VDecoder(chunk);
		if (tradeVisualizerDiagnosticsData.Pop(decoder))
		{
			return tradeVisualizerDiagnosticsData;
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
				RegisterExecutionResult(tradeCommandOpen.ResultOrder.OpenExecutionTimeMs, tradeCommandOpen.ResultOrder.OpenSlippagePt);
				OrderOpenedCommandCompletedAsync(tradeCommandOpen.ResultOrder);
				visual.LogInfo($"[{tradeCommandOpen.SlotNo}] {tradeCommandOpen.ResultOrder.Side.ToString().ToUpper()} {tradeCommandOpen.ResultOrder.Volume:G8} OK at {trade.FormatPrice(tradeCommandOpen.ResultOrder.OpenPrice)} with slippage {tradeCommandOpen.ResultOrder.OpenSlippagePt} pt. Execution={tradeCommandOpen.ResultOrder.OpenExecutionTimeMs} ms.{((tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandOpen.ResultOrder.OpenPendingExecutionTimeMs} ms." : "")}", tradeCommandOpen.FinishTime);
			}
			else if (!string.IsNullOrEmpty(tradeCommandOpen.ResultError))
			{
				visual.LogError($"[{tradeCommandOpen.SlotNo}] {tradeCommandOpen.CommandSide.ToString().ToUpper()} FAILED {tradeCommandOpen.ResultError}.", tradeCommandOpen.FinishTime);
			}
		}
		else if (command is TradeCommandClose { SilentSkip: false } tradeCommandClose)
		{
			if (tradeCommandClose.ResultOrder != null)
			{
				RegisterExecutionResult(tradeCommandClose.ResultOrder.CloseExecutionTimeMs, tradeCommandClose.ResultOrder.CloseSlippagePt);
				OrderClosedCommandCompletedAsync(tradeCommandClose.ResultOrder);
				visual.Order(tradeCommandClose.ResultOrder);
				visual.LogInfo($"[{tradeCommandClose.ResultOrder.SlotNo}] CLOSE OK at {trade.FormatPrice(tradeCommandClose.ResultOrder.ClosePrice)} with slippage {tradeCommandClose.ResultOrder.CloseSlippagePt} pt. Execution={tradeCommandClose.ResultOrder.CloseExecutionTimeMs} ms.{((tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs} ms." : "")}", tradeCommandClose.FinishTime);
			}
			else if (!string.IsNullOrEmpty(tradeCommandClose.ResultError))
			{
				visual.LogError($"[{tradeCommandClose.CommandOrder.SlotNo}] CLOSE FAILED {tradeCommandClose.ResultError}.", tradeCommandClose.FinishTime);
			}
		}
	}

	private void RegisterExecutionResult(int executionTimeMs, int slippagePt)
	{
		lock (executionController)
		{
			if (executionStopReason == null)
			{
				executionController.RegisterExecutionTime(executionTimeMs);
				bool flag = slippageController.Process(slippagePt);
				if (!executionController.CanOpen())
				{
					executionStopReason = "ExecutionControl";
				}
				else if (flag)
				{
					executionStopReason = "SlippageControl";
				}
			}
		}
	}

	void ITradeProcessorListener.RequestStop()
	{
		threadStop.Set();
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			Stop(wait: false);
		}), Array.Empty<object>());
	}

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			try
			{
				atc.SignalsControl.Start();
				fastConnectors.Clear();
				slowConnectors.Clear();
				slowSymbols.Clear();
				fastSymbols.Clear();
				signalConnectors.Clear();
				signalsSymbols.Clear();
				fastDigits.Clear();
				slowDigits.Clear();
				signalsDigits.Clear();
				if (!model.TabMode.IsBacktest())
				{
					using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
					int connectorNoOffset = fastsConfig.ConnectorNoOffset;
					foreach (ProviderModel fastProvider in model.FastProviders)
					{
						fastProvider.Parent = model;
						IConnector connector = connectorStartScope.Open(fastProvider, _connectorId, visual.LogMessage);
						if (connector == null)
						{
							((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
							{
								visual.Stop(wait: true);
								model.Started = false;
								model.FeederOk = false;
								State.TabsConfig.Save();
							}));
							return;
						}
						connector.Tick += FastConnector_Tick;
						connector.LoggedIn += FastConnector_LoggedIn;
						connectorStartScope.RememberEvents(connector, FastConnector_Tick, FastConnector_LoggedIn);
						fastConnectors.Add(connector);
						fastSymbols.Add(fastProvider.Symbol);
						fastDigits.Add(GetAlgoDigits(connectorNoOffset++));
					}
					int connectorNoOffset2 = signalsConfig.ConnectorNoOffset;
					foreach (ProviderModel provider in model.Providers)
					{
						provider.Parent = model;
						IConnector connector2 = connectorStartScope.Open(provider, _connectorId, visual.LogMessage);
						if (connector2 == null)
						{
							((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
							{
								visual.Stop(wait: true);
								model.Started = false;
								model.FeederOk = false;
								State.TabsConfig.Save();
							}));
							return;
						}
						connector2.Tick += SignalConnector_Tick;
						connector2.LoggedIn += ProviderConnector_LoggedIn;
						connectorStartScope.RememberEvents(connector2, SignalConnector_Tick, ProviderConnector_LoggedIn);
						signalConnectors.Add(connector2);
						signalsSymbols.Add(provider.Symbol);
						signalsDigits.Add(GetAlgoDigits(connectorNoOffset2++));
					}
					int connectorNoOffset3 = slowsConfig.ConnectorNoOffset;
					foreach (ProviderModel slowProvider in model.SlowProviders)
					{
						slowProvider.Parent = model;
						IConnector connector3 = connectorStartScope.Open(slowProvider, _connectorId, visual.LogMessage);
						if (connector3 == null)
						{
							((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
							{
								visual.Stop(wait: true);
								model.Started = false;
								model.FeederOk = false;
								State.TabsConfig.Save();
							}));
							return;
						}
						connector3.Tick += SlowConnector_Tick;
						connector3.LoggedIn += SlowConnector_LoggedIn;
						connectorStartScope.RememberEvents(connector3, SlowConnector_Tick, SlowConnector_LoggedIn);
						slowConnectors.Add(connector3);
						slowSymbols.Add(slowProvider.Symbol);
						slowDigits.Add(GetAlgoDigits(connectorNoOffset3++));
					}
					connectorStartScope.Commit();
					visual.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
					while (!threadStop.WaitOne(100))
					{
						bool flag = true;
						foreach (IConnector fastConnector in fastConnectors)
						{
							if (!fastConnector.IsLoggedIn())
							{
								flag = false;
							}
						}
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
						if (flag)
						{
							visual.LogInfo(model.Title + " logged in.", DateTime.UtcNow);
							break;
						}
					}
					if (!threadStop.WaitOne(0))
					{
						OnFastConnectorsLogin(null);
						OnProviderConnectorsLogin(null);
						OnSlowConnectorsLogin(null);
					}
					visual.LogInfo("Realtime data pools preparing...", DateTime.UtcNow);
				}
				else
				{
					visual.LogInfo("Backtest data caching...", DateTime.UtcNow);
					List<string> list = new List<string>();
					List<int> list2 = new List<int>();
					for (int num = 0; num < model.FastProviders.Count; num++)
					{
						list.Add(model.FastProviders[num].TicksPath);
						list2.Add(num + fastsConfig.ConnectorNoOffset);
					}
					for (int num2 = 0; num2 < model.Providers.Count; num2++)
					{
						list.Add(model.Providers[num2].TicksPath);
						list2.Add(num2 + signalsConfig.ConnectorNoOffset);
					}
					for (int num3 = 0; num3 < model.SlowProviders.Count; num3++)
					{
						list.Add(model.SlowProviders[num3].TicksPath);
						list2.Add(num3 + slowsConfig.ConnectorNoOffset);
					}
					List<AlgoEvent> list3 = TradeVisualizer.PlayTicks(list, list2, control);
					eventsQueue.Enqueue(list3.ToArray());
					visual.LogInfo("Backtest data pools preparing...", DateTime.UtcNow);
				}
				ObjectPool<ITradeVisualizerDiagnosticsData> objectPool = visual.InitializeDiagnosticsPool(model, eventsQueue, CreateDiagnostics);
				visual.LogInfo("Preparing strategy...", DateTime.UtcNow);
				ICloudStrategyFactory cloudStrategyFactory = null;
				bool flag2 = false;
				cloudStrategyFactory = new FactoryClient(code, model).CreateStrategyFactory(null);
				if (cloudStrategyFactory != null)
				{
					flag2 = StrategyStart(cloudStrategyFactory, this, fastConnectors, signalConnectors, slowConnectors);
				}
				if (!flag2)
				{
					visual.LogError("Strategy initialization error.", DateTime.UtcNow);
					if (model.TabMode.IsBacktestMulti())
					{
						model.DashSessionProfitPt = double.NaN;
						model.DashMaximumDrawdownPt = double.NaN;
					}
				}
				else
				{
					visual.LogInfo("Strategy started", DateTime.UtcNow);
				}
				DateTime utcNow = DateTime.UtcNow;
				bool backTestExitAll = false;
				bool flag3 = true;
				bool flag4 = model.TabMode.IsBacktest();
				while (!threadStop.WaitOne(0))
				{
					AlgoEvent[] array = eventsQueue.Dequeue(100);
					eventsQueue.Processed(array.Length);
					if (!flag2)
					{
						continue;
					}
					if (array.Length == 0)
					{
						if ((DateTime.UtcNow - utcNow).TotalSeconds >= 1.0)
						{
							if (!flag4)
							{
								array = heartBeatEventArray;
							}
							utcNow = DateTime.UtcNow;
						}
					}
					else
					{
						utcNow = DateTime.UtcNow;
					}
					if (!flag4)
					{
						data.QueueSize = array.Length;
					}
					AlgoEvent[] array2 = array;
					foreach (AlgoEvent algoEvent in array2)
					{
						AlgoTickEvent algoTickEvent = null;
						data.CurrentTime = DateTime.UtcNow;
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
								if (flag3)
								{
									flag3 = false;
									model.BacktestCloneScheduler(data.CurrentTime);
								}
								else
								{
									model.BacktestSchedulerTick(data.CurrentTime);
								}
							}
							else
							{
								data.TicksDelayMs = (DateTime.UtcNow - algoTickEvent2.CreationTime).TotalMilliseconds;
							}
							visual.Tick(algoTickEvent2.ConnectorNo, algoTickEvent2.Bid, algoTickEvent2.Ask, 0.0, 0.0, data.CurrentTime, data.TicksDelayMs, data.QueueSize);
							data.Type = DiagnosticsType.Tick;
							data.ConnectorNo = algoTickEvent2.ConnectorNo;
							algoTickEvent = StrategyTick(algoTickEvent2, backTestExitAll);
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
						}
						else if (algoEvent is AlgoBacktestExitAllEvent)
						{
							backTestExitAll = true;
							continue;
						}
						ITradeVisualizerDiagnosticsData tradeVisualizerDiagnosticsData = StrategyEvent(algoEvent, backTestExitAll, algoTickEvent);
						if (tradeVisualizerDiagnosticsData != null)
						{
							ITradeVisualizerDiagnosticsData tradeVisualizerDiagnosticsData2 = objectPool.Get();
							tradeVisualizerDiagnosticsData.CopyTo(tradeVisualizerDiagnosticsData2);
							visual.Diagnostics(tradeVisualizerDiagnosticsData2);
						}
					}
					if (flag4)
					{
						break;
					}
				}
				if (flag2)
				{
					try
					{
						StrategyStop();
					}
					catch
					{
					}
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.Message);
				visual.LogError("Strategy error: " + ex.Message, DateTime.UtcNow);
			}
			try
			{
				if (!model.TabMode.IsBacktest())
				{
					for (int num5 = 0; num5 < fastConnectors.Count; num5++)
					{
						IConnector connector4 = fastConnectors[num5];
						try
						{
							connector4.Tick -= FastConnector_Tick;
							connector4.LoggedIn -= FastConnector_LoggedIn;
							ConnectorsFactory.Current.Release(connector4, model.FastProviders[num5].CacheKey, visual.LogMessage);
						}
						catch
						{
						}
					}
					for (int num6 = 0; num6 < signalConnectors.Count; num6++)
					{
						IConnector connector5 = signalConnectors[num6];
						try
						{
							connector5.Tick -= SignalConnector_Tick;
							connector5.LoggedIn -= ProviderConnector_LoggedIn;
							ConnectorsFactory.Current.Release(connector5, model.Providers[num6].CacheKey, visual.LogMessage);
						}
						catch
						{
						}
					}
					for (int num7 = 0; num7 < slowConnectors.Count; num7++)
					{
						IConnector connector6 = slowConnectors[num7];
						try
						{
							connector6.Tick -= SlowConnector_Tick;
							connector6.LoggedIn -= SlowConnector_LoggedIn;
							ConnectorsFactory.Current.Release(connector6, model.SlowProviders[num7].CacheKey, visual.LogMessage);
						}
						catch
						{
						}
					}
				}
				else
				{
					visual.GenerateStopEvent();
				}
			}
			catch (Exception ex2)
			{
				Log.Error(ex2, ex2.Message);
			}
			finally
			{
				ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			}
		}
		catch (Exception ex3)
		{
			Log.Error(ex3, ex3.Message);
		}
		finally
		{
			threadStopped.Set();
			stopOrders.Running = false;
		}
	}

	public void TrallingOrders(double sessionprofit)
	{
		_ = 0.0;
		trall_profit = sessionprofit;
		max_trall_profit = Math.Max(trall_profit, max_trall_profit);
		double num = algo.StopPipsOrders;
		if (num != 0.0)
		{
			_ = algo.Point_;
			double num2 = num;
			tradeStopOrders = trall_profit < max_trall_profit - num2;
		}
	}

	public object GetAlgoPropertyGridModel()
	{
		return algo;
	}

	public int GetAlgoDigits(int connectorNo)
	{
		return algo.Digits;
	}

	public ITradeVisualizerDiagnosticsData CreateDiagnostics()
	{
		return new AlgoLatencyDiagnostics(algo.SlotsCount, model.FastProviders.Count, model.Providers.Count, model.SlowProviders.Count);
	}

	public ITradeVisualizerDiagnosticsSetters CreateDiagnosticsSetters()
	{
		return AlgoLatencyDiagnostics.Configure(algo.Digits, algo.SlotsCount, model.FastProviders.Count, model.Providers.Count, model.SlowProviders.Count, visual, algo.Options);
	}

	[SupportedOSPlatform("windows")]
	public ITradeVisualizerChartSetters CreateChartSetters()
	{
		return AlgoLatencyDiagnostics.ConfigureCharts(algo.Digits, model.FastProviders, model.Providers, model.SlowProviders, visual, algo.Options);
	}

	public void OrderOpenedCommandCompletedAsync(TradeOrderInformation openedOrder)
	{
		if (openedOrder == null || !model.Close.RealTp)
		{
			return;
		}
		try
		{
			int num = openedOrder.ConnectorNo - 20;
			if (num < 0)
			{
				num = 0;
			}
			decimal num2 = (decimal)algo.Point_;
			decimal num3 = ((algo.FixTP > 0.0) ? ((decimal)algo.FixTP) : ((decimal)((algo.UseDifferentSettings && num == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit)));
			if (num3 > 0m)
			{
				decimal d = (decimal)openedOrder.OpenPrice + (decimal)((openedOrder.Side == OrderSide.Buy) ? 1 : (-1)) * num3 * num2;
				int digits = algo.Digits;
				decimal num4 = Math.Round(d, digits);
				OrderModifyResult orderModifyResult = slowConnectors[num]?.Modify(new OrderModifyRequest
				{
					Fill = model.SlowProviders[num].Fill,
					CancelToken = new ManualResetEvent(initialState: false),
					Symbol = model.SlowProviders[num].Symbol,
					OrderId = openedOrder.Id,
					Side = openedOrder.Side,
					SlPrice = 0m,
					TpPrice = num4,
					Magic = model.SlowProviders[num].Magic,
					PlacedType = (int)model.SlowProviders[num].PlacedType,
					Comment = model.SlowProviders[num].Comment
				});
				if (orderModifyResult != null && !string.IsNullOrEmpty(orderModifyResult.Error))
				{
					visual.LogWarning($"[{openedOrder.SlotNo}] RealTP modify (opened) failed: {orderModifyResult.Error} (tp={num4})", DateTime.UtcNow);
				}
				else
				{
					visual.LogInfo($"[{openedOrder.SlotNo}] RealTP set (opened) to {trade[num].FormatPrice((double)num4)}", DateTime.UtcNow);
				}
			}
		}
		catch (Exception ex)
		{
			visual.LogWarning($"[{openedOrder.SlotNo}] RealTP modify exception on open: {ex.Message}", DateTime.UtcNow);
		}
	}

	public void OrderClosedCommandCompletedAsync(TradeOrderInformation closedOrder)
	{
		if (slotExitAllModeStarted[closedOrder.SlotNo])
		{
			slotExitAllOrderResults[closedOrder.SlotNo].Add(closedOrder);
		}
		slotCloseOrderSlippages[closedOrder.SlotNo] = closedOrder.CloseSlippagePt;
		tpCloseModifiedOrderIds.Remove(closedOrder.Id);
	}

	public bool StrategyStart(ICloudStrategyFactory cloudStrategyFactory, ITradeProcessorListener listener, List<IConnector> fastConnectors, List<IConnector> providerConnectors, List<IConnector> slowConnectors)
	{
		max_trall_profit = 0.0;
		trall_profit = 0.0;
		tradeStopOrders = false;
		cheshTradeStopOrders = false;
		data = new AlgoLatencyDiagnostics(algo.SlotsCount, model.FastProviders.Count, model.Providers.Count, model.SlowProviders.Count);
		rawFastBid = null;
		rawFastAsk = null;
		strategy = cloudStrategyFactory?.CreateLatencyStrategy(model.FastProviders.Count, model.Providers.Count, model.SlowProviders.Count, model);
		for (int i = 0; i < fastConnectors.Count; i++)
		{
			data.FastLeverage[i] = fastConnectors[i].Leverage;
		}
		for (int j = 0; j < providerConnectors.Count; j++)
		{
			data.SignalLeverage[j] = providerConnectors[j].Leverage;
		}
		for (int k = 0; k < slowConnectors.Count; k++)
		{
			data.SlowLeverage[k] = slowConnectors[k].Leverage;
		}
		executionController = new ExecutionControl(algo.ExecutionControl, _connectorId);
		slippageController = new SlippageController(algo.SlippageControl);
		executionStopReason = null;
		controlStopRequested = false;
		trade = new TradeProcessor[model.SlowProviders.Count];
		for (int l = 0; l < trade.Length; l++)
		{
			trade[l] = new TradeProcessor(listener, model.Guid, algo.SlotsCount, l + slowsConfig.ConnectorNoOffset, model.TabMode.IsBacktest() ? null : slowConnectors[l], model.SlowProviders[l], algo.Digits, algo.Point_, 0, model.TabMode.IsBacktest());
		}
		sessionController = new SessionController(algo.SessionControl);
		this.listener = listener;
		equityController = new EquityControlController(algo.EquityControl);
		abuseControlProcessor = new AbuseControlProcessor(algo.AbuseControl);
		slots = new TradeProcessorSlot[model.SlowProviders.Count][];
		triggers = new AlgoTriggers[algo.SlotsCount];
		slotBrokerIndexForEntry1 = new int[algo.SlotsCount];
		slotBrokerIndexWithVirtualPosition = new int[algo.SlotsCount];
		slotVirtualSignalPrice = new double[algo.SlotsCount];
		slotVirtualSignalTime = new DateTime[algo.SlotsCount];
		slotOpportunities = new TradeOpportunityInformation[algo.SlotsCount];
		slotLastRealOperationBrokerIndex = new int[algo.SlotsCount];
		slotLastRealOperation = new SlotRealOperation[algo.SlotsCount];
		slotBeforeConfirmationMode = new LatencyMode[algo.SlotsCount];
		slotCloseReason = new string[algo.SlotsCount];
		slotExitAllOrderResults = new List<TradeOrderInformation>[algo.SlotsCount];
		slotExitAllModeStarted = new bool[algo.SlotsCount];
		slotCloseOrderSlippages = new int[algo.SlotsCount];
		slotPendingEntryDirection = new int[algo.SlotsCount];
		slotPendingEntryReversed = new bool[algo.SlotsCount];
		slotPendingEntryTime = new DateTime[algo.SlotsCount];
		slotPendingEntryConnectorNo = new int[algo.SlotsCount];
		for (int m = 0; m < data.SlotMode.Length; m++)
		{
			data.SlotMode[m] = LatencyMode.ExitAll;
			if (trade.Length >= 2 && algo.Type == LatencyType.Hidden)
			{
				if (algo.HiddenToxicControl.CycleEntry == HiddenCycleEntry.AtSecondBroker)
				{
					slotBrokerIndexForEntry1[m] = 1;
					data.SlotSignalBroker[m] = LatencySignalBroker.B2;
				}
				else
				{
					data.SlotSignalBroker[m] = ((algo.HiddenToxicControl.CycleEntry == HiddenCycleEntry.Any) ? LatencySignalBroker.Any : LatencySignalBroker.B1);
				}
			}
			data.SlotNextVolume1[m] = VolumeCalculator.RoundVolume(algo.Volume1.Volume, algo.Volume1.MinVolume, algo.Volume1.MaxVolume, algo.Volume1.VolumeStep);
			if (trade.Length >= 2)
			{
				data.SlotNextVolume2[m] = VolumeCalculator.RoundVolume(data.SlotNextVolume1[m] * algo.Volume2.Multiplier, algo.Volume2.MinVolume, algo.Volume2.MaxVolume, algo.Volume2.VolumeStep);
			}
			triggers[m] = new AlgoTriggers();
			slotExitAllOrderResults[m] = new List<TradeOrderInformation>();
		}
		return strategy != null;
	}

	public void StrategyStop()
	{
		max_trall_profit = 0.0;
		trall_profit = 0.0;
		tradeStopOrders = false;
		cheshTradeStopOrders = false;
		TradeProcessor.StopAll(trade, stopOrders, visual.LogError, visual.LogInfo);
	}

	public AlgoTickEvent StrategyTick(AlgoTickEvent tick, bool backTestExitAll)
	{
		if (strategy == null)
		{
			return tick;
		}
		if (data == null)
		{
			return tick;
		}
		try
		{
			if (tick.ConnectorNo == fastsConfig.ConnectorNoOffset)
			{
				rawFastBid = tick.Bid;
				rawFastAsk = tick.Ask;
			}
			if (tick.ConnectorNo < 10 && algo.FastSpreadReductionPercent > 0.0)
			{
				double num = (tick.Ask - tick.Bid) * algo.FastSpreadReductionPercent / 200.0;
				tick.Bid = Math.Round(tick.Bid + num, algo.Digits);
				tick.Ask = Math.Round(tick.Ask - num, algo.Digits);
			}
			AlgoTickEvent algoTickEvent = strategy.NewTick(tick, data, backTestExitAll);
			if (algoTickEvent != null)
			{
				if (algoTickEvent.ConnectorNo < 10)
				{
					for (int i = 0; i < trade.Length; i++)
					{
						trade[i].TickOnAnother(data.CurrentTime);
					}
				}
				else if (algoTickEvent.ConnectorNo >= 20)
				{
					trade[algoTickEvent.ConnectorNo - 20].Tick(tick.Bid, tick.Ask, data.CurrentTime);
					if (trade.Length >= 2)
					{
						trade[(algoTickEvent.ConnectorNo - 20) ^ 1].TickOnAnother(data.CurrentTime);
					}
				}
				else
				{
					for (int j = 0; j < trade.Length; j++)
					{
						trade[j].TickOnAnother(data.CurrentTime);
					}
				}
			}
			return algoTickEvent;
		}
		catch (Exception ex)
		{
			Thread.Sleep(50);
			if (sendTotal > 0)
			{
				try
				{
					TcpClient tcpClient = new TcpClient(Global.ServerWesternPips, 8888);
					NetworkStream stream = tcpClient.GetStream();
					string s = DateTime.Now.ToString() + " " + ex.ToString();
					byte[] bytes = Encoding.ASCII.GetBytes(s);
					stream.Write(bytes, 0, bytes.Length);
					tcpClient.Close();
				}
				catch
				{
				}
			}
		}
		return tick;
	}

	private void CloseAllBeforeControlStop()
	{
		if (controlStopRequested)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < trade.Length; i++)
		{
			TradeOrderInformation[] array = slots[i].SelectMany((TradeProcessorSlot slot) => slot.Orders.Values).ToArray();
			num += array.Length;
			TradeOrderInformation[] array2 = array;
			foreach (TradeOrderInformation tradeOrderInformation in array2)
			{
				trade[i].CloseOrder(new TradeCommandCloseRequest
				{
					Order = tradeOrderInformation,
					FastPrice = ((tradeOrderInformation.Side == OrderSide.Buy) ? rawFastBid : rawFastAsk),
					Reason = OrderReason.OpportunityClose,
					Fill = model.SlowProviders[i].Fill,
					CurrentTime = data.CurrentTime,
					ForceMarketOrder = true,
					QuoteId = null
				});
			}
		}
		if (num != 0)
		{
			return;
		}
		for (int num3 = 0; num3 < trade.Length; num3++)
		{
			num += trade[num3].EmergencyClose();
		}
		if (num == 0)
		{
			controlStopRequested = true;
			if (!model.TabMode.IsBacktest())
			{
				listener.RequestStop();
			}
			else
			{
				visual.GenerateStopEvent();
			}
		}
	}

	public ITradeVisualizerDiagnosticsData StrategyEvent(AlgoEvent algoEvent, bool backTestExitAll, AlgoTickEvent newTick)
	{
		if (slowConnectors.Count >= 1 && slowConnectors[0].Equity.HasValue)
		{
			data.LiveEquity1 = (double)slowConnectors[0].Equity.Value;
		}
		if (slowConnectors.Count >= 2 && slowConnectors[1].Equity.HasValue)
		{
			data.LiveEquity2 = (double)slowConnectors[1].Equity.Value;
		}
		model.DashCurrentTime = data.CurrentTime;
		model.DashSchedulerAction = model.CurrentSchedulerAction;
		model.DashLiveEquity = data.LiveEquity1 + data.LiveEquity2;
		if (sessionController.State != SessionState.Emergency && sessionController.State != SessionState.EquityStop)
		{
			decimal?[] array = new decimal?[slowConnectors.Count];
			for (int i = 0; i < slowConnectors.Count; i++)
			{
				array[i] = slowConnectors[i].Equity;
			}
			EquityControlAction equityControlAction = equityController.Process(array);
			if (equityControlAction != EquityControlAction.None)
			{
				visual.LogInfo($"[EquityControl] {equityControlAction} triggered. Session stop requested.", data.CurrentTime);
				sessionController.SwitchToEquityStop();
			}
		}
		for (int j = 0; j < fastConnectors.Count; j++)
		{
			data.FastPingMs[j] = fastConnectors[j].PingMs;
		}
		for (int k = 0; k < signalConnectors.Count; k++)
		{
			data.SignalPingMs[k] = signalConnectors[k].PingMs;
		}
		for (int l = 0; l < slowConnectors.Count; l++)
		{
			data.SlowPingMs[l] = slowConnectors[l].PingMs;
		}
		bool flag = false;
		for (int m = 0; m < trade.Length; m++)
		{
			slots[m] = trade[m].GetSlots();
			if (slots[m] == null)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			if (executionStopReason != null && sessionController.State != SessionState.EquityStop)
			{
				visual.LogInfo("[" + executionStopReason + "] Threshold reached. Closing all positions before stop.", data.CurrentTime);
				sessionController.SwitchToEquityStop();
			}
			if (sessionController.State == SessionState.EquityStop)
			{
				CloseAllBeforeControlStop();
				return null;
			}
			if (!strategy.QuotesFilled)
			{
				return null;
			}
			abuseControlProcessor.Tick(data.CurrentTime);
			if (sessionController.State == SessionState.Emergency)
			{
				int num = 0;
				for (int n = 0; n < trade.Length; n++)
				{
					num += trade[n].EmergencyClose();
				}
				if (num != 0)
				{
					return null;
				}
				if (sessionController.SecondsFromLastEmergency() >= 60)
				{
					sessionController.SwitchToTrading();
				}
			}
			sessionController.Begin();
			if (sessionController.CanCheckEmergency(data.CurrentTime) && (model.AllowOpenLong || model.AllowOpenShort))
			{
				sessionController.ProcessEmergency(trade[0].SlotsOrdersCount, trade[0].LiveOrdersCount);
				if (trade.Length >= 2)
				{
					sessionController.ProcessEmergency(trade[1].SlotsOrdersCount, trade[1].LiveOrdersCount);
				}
			}
			bool opened = false;
			int slotNo = 0;
			while (slotNo < algo.SlotsCount)
			{
				TradeOrderInformation tradeOrderInformation = null;
				TradeOrderInformation tradeOrderInformation2 = null;
				TradeOrderInformation tradeOrderInformation3 = null;
				int num2 = 0;
				int num3 = 0;
				data.SlotOrderVolume1[slotNo] = 0.0;
				data.SlotOrderVolume2[slotNo] = 0.0;
				for (int num4 = 0; num4 < trade.Length; num4++)
				{
					foreach (TradeOrderInformation value2 in slots[num4][slotNo].Orders.Values)
					{
						tradeOrderInformation3 = value2;
						num2++;
						if (tradeOrderInformation3.Side == OrderSide.Buy)
						{
							tradeOrderInformation = tradeOrderInformation3;
							num3 += tradeOrderInformation.ProfitPt;
							if (trade.Length >= 2)
							{
								if (num4 == 0)
								{
									data.SlotOrderVolume1[slotNo] = tradeOrderInformation.Volume;
								}
								else
								{
									data.SlotOrderVolume2[slotNo] = tradeOrderInformation.Volume;
								}
							}
							else if (num2 == 1)
							{
								data.SlotOrderVolume1[slotNo] = tradeOrderInformation.Volume;
							}
							else
							{
								data.SlotOrderVolume2[slotNo] = tradeOrderInformation.Volume;
							}
							continue;
						}
						tradeOrderInformation2 = tradeOrderInformation3;
						num3 += tradeOrderInformation2.ProfitPt;
						if (trade.Length >= 2)
						{
							if (num4 == 0)
							{
								data.SlotOrderVolume1[slotNo] = 0.0 - tradeOrderInformation2.Volume;
							}
							else
							{
								data.SlotOrderVolume2[slotNo] = 0.0 - tradeOrderInformation2.Volume;
							}
						}
						else if (num2 == 1)
						{
							data.SlotOrderVolume1[slotNo] = 0.0 - tradeOrderInformation2.Volume;
						}
						else
						{
							data.SlotOrderVolume2[slotNo] = 0.0 - tradeOrderInformation2.Volume;
						}
					}
				}
				double value = trade.Sum((TradeProcessor x) => x.SlotSessionBalancePt[slotNo]);
				data.SlotSessionBalancePt[slotNo] = (int)Math.Round(value, 0);
				data.SlotFloatingProfitPt[slotNo] = num3;
				data.SlotHiddenProfitPt[slotNo] = data.SlotSessionBalancePt[slotNo] + data.SlotFloatingProfitPt[slotNo] - data.SlotOpportunityInitialBalancePt[slotNo];
				data.SlotHiddenProfitNormalized[slotNo] = 0.0;
				if (data.SlotMode[slotNo] != LatencyMode.ExitAll && model.CurrentSchedulerAction == TradeSchedulerAction.CloseAll)
				{
					data.SlotMode[slotNo] = LatencyMode.ExitAll;
					slotCloseReason[slotNo] = "Scheduler";
				}
				if (data.SlotMode[slotNo] != LatencyMode.ExitAll && (atc.SignalsControl.GetCloseSignal() | backTestExitAll))
				{
					data.SlotMode[slotNo] = LatencyMode.ExitAll;
					slotCloseReason[slotNo] = "Manual";
				}
				if (data.SlotMode[slotNo] == LatencyMode.ExitAll && slotPendingEntryDirection[slotNo] != 0)
				{
					slotPendingEntryDirection[slotNo] = 0;
				}
				if ((data.SlotMode[slotNo] == LatencyMode.Entry1 || data.SlotMode[slotNo] == LatencyMode.Entry2) && newTick != null && newTick.ConnectorNo < 10)
				{
					if (!triggers[slotNo].GapBuyAllowed)
					{
						for (int num5 = 0; num5 < data.OpenGapBuyPt[newTick.ConnectorNo].Length; num5++)
						{
							if (data.OpenGapBuyPt[newTick.ConnectorNo][num5] <= 0.0)
							{
								triggers[slotNo].GapBuyAllowed = true;
								break;
							}
						}
					}
					if (!triggers[slotNo].GapSellAllowed)
					{
						for (int num6 = 0; num6 < data.OpenGapSellPt[newTick.ConnectorNo].Length; num6++)
						{
							if (data.OpenGapSellPt[newTick.ConnectorNo][num6] >= 0.0)
							{
								triggers[slotNo].GapSellAllowed = true;
								break;
							}
						}
					}
				}
				if (data.SlotMode[slotNo] == LatencyMode.Entry1)
				{
					if (slotCloseReason[slotNo] != null)
					{
						slotCloseReason[slotNo] = null;
					}
					if (num2 == 0)
					{
						strategy.SlotWaitingEntry1(slotNo, data);
						ProcessWaitingEntry(slotNo, newTick, ref opened, sessionController, tradeOrderInformation, tradeOrderInformation2, strategy, trade, abuseControlProcessor);
					}
					else
					{
						data.SlotMode[slotNo] = LatencyMode.ExitAll;
						slotCloseReason[slotNo] = "AlgoEmergency";
						slotPendingEntryDirection[slotNo] = 0;
					}
				}
				else if (data.SlotMode[slotNo] == LatencyMode.Entry1CFM)
				{
					if (num2 == 1)
					{
						TryIncreaseTriggerCounters(triggers[slotNo]);
						if (tradeOrderInformation3.Side == OrderSide.Buy)
						{
							triggers[slotNo].GapBuyAllowed = false;
						}
						else if (tradeOrderInformation3.Side == OrderSide.Sell)
						{
							triggers[slotNo].GapSellAllowed = false;
						}
						if (algo.Type == LatencyType.Hidden && trade.Length >= 2 && algo.HiddenToxicControl.CycleEntry == HiddenCycleEntry.Rolling)
						{
							slotBrokerIndexForEntry1[slotNo] ^= 1;
						}
						data.SlotMode[slotNo] = LatencyMode.Exit1;
						int openSlippagePt = TradeProcessor.CalculateOpenSlippage(tradeOrderInformation3.Side, slotVirtualSignalPrice[slotNo], tradeOrderInformation3.OpenPrice, algo.PointInv_);
						int openExecutionTimeMs = (int)(data.CurrentTime - slotVirtualSignalTime[slotNo]).TotalMilliseconds;
						slotOpportunities[slotNo] = new TradeOpportunityInformation();
						slotOpportunities[slotNo].Opened(slotNo, tradeOrderInformation3.Side);
						slotOpportunities[slotNo].AddOpenOrder(tradeOrderInformation3.OpenTime, openExecutionTimeMs, openSlippagePt);
						strategy.EntryConfirmed(slotNo, data, slotBrokerIndexWithVirtualPosition[slotNo], openSlippagePt);
					}
					else
					{
						triggers[slotNo].ResetAllIncreaseCounters();
						data.SlotMode[slotNo] = LatencyMode.Entry1;
					}
				}
				int num8;
				double num9;
				int num10;
				int num12;
				double num13;
				if (data.SlotMode[slotNo] == LatencyMode.Exit1)
				{
					if (num2 == 1)
					{
						ProcessWaitingExit(slotNo, tradeOrderInformation3, newTick, strategy, trade, sessionController, abuseControlProcessor);
					}
					else
					{
						data.SlotMode[slotNo] = LatencyMode.ExitAll;
						slotCloseReason[slotNo] = "AlgoEmergency";
						slotPendingEntryDirection[slotNo] = 0;
					}
				}
				else if (data.SlotMode[slotNo] == LatencyMode.Exit1CFM)
				{
					if (algo.Type == LatencyType.Hidden)
					{
						if (num2 == 2)
						{
							if (algo.Type == LatencyType.Hidden && algo.HiddenToxicControl.KeepHedgeOpenedTimes > 0)
							{
								data.SlotKeepHedgeOpenedCounter[slotNo]++;
							}
							int num7 = slotBrokerIndexWithVirtualPosition[slotNo];
							if (slotLastRealOperation[slotNo] != SlotRealOperation.OpenLong)
							{
								num8 = 0;
								if (num8 == 0)
								{
									num9 = data.SlowBid[num7];
									goto IL_0ca2;
								}
							}
							else
							{
								num8 = 1;
							}
							num9 = data.SlowAsk[num7];
							goto IL_0ca2;
						}
						triggers[slotNo].ResetAllIncreaseCounters();
						data.SlotMode[slotNo] = slotBeforeConfirmationMode[slotNo];
					}
					else
					{
						if (num2 == 0)
						{
							num10 = data.SlotHiddenProfitPt[slotNo];
							data.SlotOpportunityInitialBalancePt[slotNo] += num10;
							data.SlotHiddenProfitPt[slotNo] -= num10;
							TryIncreaseTriggerCounters(triggers[slotNo]);
							data.SlotMode[slotNo] = LatencyMode.Entry1;
							visual.OrderSeparator();
							if (!model.TabMode.IsBacktest())
							{
								visual.LogInfo("", data.CurrentTime);
							}
							int num11 = slotLastRealOperationBrokerIndex[slotNo];
							if (slotLastRealOperation[slotNo] != SlotRealOperation.CloseLong)
							{
								num12 = 1;
								if (num12 != 0)
								{
									num13 = data.SlowAsk[num11];
									goto IL_0f68;
								}
							}
							else
							{
								num12 = 0;
							}
							num13 = data.SlowBid[num11];
							goto IL_0f68;
						}
						triggers[slotNo].ResetAllIncreaseCounters();
						data.SlotMode[slotNo] = LatencyMode.Exit1;
					}
				}
				goto IL_1087;
				IL_14b3:
				double num14;
				double closePrice = num14;
				int num15;
				int closeSlippagePt = TradeProcessor.CalculateCloseSlippage((OrderSide)num15, slotVirtualSignalPrice[slotNo], closePrice, algo.PointInv_);
				int closeExecutionTimeMs = (int)(data.CurrentTime - slotVirtualSignalTime[slotNo]).TotalMilliseconds;
				int num16;
				if (slotOpportunities[slotNo] != null)
				{
					slotOpportunities[slotNo].SetCloseReason(slotCloseReason[slotNo]);
					slotOpportunities[slotNo].AddCloseOrder(data.CurrentTime, closeExecutionTimeMs, closeSlippagePt);
					slotOpportunities[slotNo].AddProfit(num16);
					visual.Opportunity(slotOpportunities[slotNo]);
					slotOpportunities[slotNo] = null;
				}
				strategy.ExitConfirmed(data);
				goto IL_15d2;
				IL_0f68:
				double closePrice2 = num13;
				int closeSlippagePt2 = TradeProcessor.CalculateCloseSlippage((OrderSide)num12, slotVirtualSignalPrice[slotNo], closePrice2, algo.PointInv_);
				int closeExecutionTimeMs2 = (int)(data.CurrentTime - slotVirtualSignalTime[slotNo]).TotalMilliseconds;
				if (slotOpportunities[slotNo] != null)
				{
					slotOpportunities[slotNo].SetCloseReason(slotCloseReason[slotNo]);
					slotOpportunities[slotNo].AddCloseOrder(data.CurrentTime, closeExecutionTimeMs2, closeSlippagePt2);
					slotOpportunities[slotNo].AddProfit(num10);
					visual.Opportunity(slotOpportunities[slotNo]);
					slotOpportunities[slotNo] = null;
				}
				strategy.ExitConfirmed(data);
				goto IL_1087;
				IL_15d2:
				if (data.SlotMode[slotNo] == LatencyMode.ExitAll)
				{
					if (tradeOrderInformation3 != null)
					{
						bool flag2 = slotCloseReason[slotNo] == "AlgoEmergency";
						if (flag2 || abuseControlProcessor.TradingAllowed)
						{
							slotExitAllModeStarted[slotNo] = true;
							if (!flag2 && algo.TakeProfitClose && !tpCloseModifiedOrderIds.Contains(tradeOrderInformation3.Id) && slowConnectors != null && slowConnectors.Count > tradeOrderInformation3.ConnectorNo - 20)
							{
								try
								{
									int num17 = tradeOrderInformation3.ConnectorNo - 20;
									decimal num18 = (decimal)algo.Point_;
									decimal d = ((tradeOrderInformation3.Side == OrderSide.Buy) ? ((decimal)data.SlowBid[num17] + num18) : ((decimal)data.SlowAsk[num17] - num18));
									int digits = algo.Digits;
									decimal num19 = Math.Round(d, digits);
									OrderModifyResult orderModifyResult = slowConnectors[num17]?.Modify(new OrderModifyRequest
									{
										Fill = model.SlowProviders[num17].Fill,
										CancelToken = new ManualResetEvent(initialState: false),
										Symbol = model.SlowProviders[num17].Symbol,
										OrderId = tradeOrderInformation3.Id,
										Side = tradeOrderInformation3.Side,
										SlPrice = 0m,
										TpPrice = num19,
										Magic = model.SlowProviders[num17].Magic,
										PlacedType = (int)model.SlowProviders[num17].PlacedType,
										Comment = model.SlowProviders[num17].Comment
									});
									if (orderModifyResult != null && !string.IsNullOrEmpty(orderModifyResult.Error))
									{
										visual.LogWarning($"[{slotNo}] ExitAll TakeProfitClose modify failed: {orderModifyResult.Error} (tp={trade[num17].FormatPrice((double)num19)})", data.CurrentTime);
									}
									else
									{
										visual.LogInfo($"[{slotNo}] ExitAll TakeProfitClose set TP to {trade[num17].FormatPrice((double)num19)}", data.CurrentTime);
										tpCloseModifiedOrderIds.Add(tradeOrderInformation3.Id);
									}
								}
								catch (Exception ex)
								{
									visual.LogWarning($"[{slotNo}] ExitAll TakeProfitClose exception: {ex.Message}", data.CurrentTime);
								}
							}
							else
							{
								TradeCommandClose tradeCommandClose = trade[tradeOrderInformation3.ConnectorNo - 20].CloseOrder(new TradeCommandCloseRequest
								{
									Order = tradeOrderInformation3,
									FastPrice = ((tradeOrderInformation3.Side == OrderSide.Buy) ? rawFastBid : rawFastAsk),
									Reason = OrderReason.OpportunityClose,
									Fill = model.SlowProviders[tradeOrderInformation3.ConnectorNo - 20].Fill,
									CurrentTime = data.CurrentTime,
									ForceMarketOrder = (flag2 || algo.ForceMarketOrderForExitAll),
									QuoteId = null,
									GapPt = (int)Math.Round((tradeOrderInformation3.Side == OrderSide.Buy) ? data.OpenGapSellPt[0][tradeOrderInformation3.ConnectorNo - 20] : data.OpenGapBuyPt[0][tradeOrderInformation3.ConnectorNo - 20], 0)
								});
								abuseControlProcessor.OrderSent(data.CurrentTime);
								visual.LogInfo($"[{slotNo}] CLOSE {tradeOrderInformation3.Side} {trade[tradeOrderInformation3.ConnectorNo - 20].ProviderModel.Name} {trade[tradeOrderInformation3.ConnectorNo - 20].Symbol} {tradeCommandClose.SentOrderType} {tradeOrderInformation3.Volume:G8} at {trade[tradeOrderInformation3.ConnectorNo - 20].FormatPrice(tradeCommandClose.SentPrice)} [ExitAll].", data.CurrentTime);
								visual.TradeSignal(new TradeSignal
								{
									ConnectorNo = tradeOrderInformation3.ConnectorNo,
									Price = tradeCommandClose.CommandPrice,
									Time = data.CurrentTime,
									Side = ((tradeOrderInformation3.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy)
								});
							}
						}
					}
					else
					{
						data.SlotMode[slotNo] = LatencyMode.Entry1;
						visual.OrderSeparator();
						if (!model.TabMode.IsBacktest())
						{
							visual.LogInfo("", data.CurrentTime);
						}
						triggers[slotNo].ResetAllIncreaseCounters();
						int num20 = data.SlotHiddenProfitPt[slotNo];
						data.SlotOpportunityInitialBalancePt[slotNo] += num20;
						data.SlotHiddenProfitPt[slotNo] -= num20;
						if (slotOpportunities[slotNo] != null)
						{
							slotOpportunities[slotNo].SetCloseReason(slotCloseReason[slotNo]);
							for (int num21 = 0; num21 < slotExitAllOrderResults[slotNo].Count; num21++)
							{
								TradeOrderInformation tradeOrderInformation4 = slotExitAllOrderResults[slotNo][num21];
								slotOpportunities[slotNo].AddCloseOrder(tradeOrderInformation4.CloseTime, tradeOrderInformation4.CloseExecutionTimeMs, tradeOrderInformation4.CloseSlippagePt);
							}
							slotOpportunities[slotNo].AddProfit(num20);
							visual.Opportunity(slotOpportunities[slotNo]);
							slotOpportunities[slotNo] = null;
						}
						slotExitAllModeStarted[slotNo] = false;
						slotExitAllOrderResults[slotNo].Clear();
						data.SlotKeepHedgeOpenedCounter[slotNo] = 0;
						if (backTestExitAll)
						{
							data.SlotMode[slotNo] = LatencyMode.ExitAll;
						}
						strategy.ExitConfirmed(data);
					}
				}
				slotNo++;
				continue;
				IL_0ca2:
				double closePrice3 = num9;
				int num22 = data.SlotHiddenProfitPt[slotNo];
				num22 += data.SlowSpreadPt[slotLastRealOperationBrokerIndex[slotNo]];
				data.SlotOpportunityInitialBalancePt[slotNo] += num22;
				data.SlotHiddenProfitPt[slotNo] -= num22;
				TryIncreaseTriggerCounters(triggers[slotNo]);
				data.SlotMode[slotNo] = LatencyMode.Entry2;
				int closeExecutionTimeMs3 = (int)(data.CurrentTime - slotVirtualSignalTime[slotNo]).TotalMilliseconds;
				int closeSlippagePt3 = TradeProcessor.CalculateCloseSlippage((OrderSide)num8, slotVirtualSignalPrice[slotNo], closePrice3, algo.PointInv_);
				if (slotOpportunities[slotNo] != null)
				{
					slotOpportunities[slotNo].SetCloseReason(slotCloseReason[slotNo]);
					slotOpportunities[slotNo].AddCloseOrder(data.CurrentTime, closeExecutionTimeMs3, closeSlippagePt3);
					slotOpportunities[slotNo].AddProfit(num22);
					visual.Opportunity(slotOpportunities[slotNo]);
					slotOpportunities[slotNo] = null;
				}
				strategy.ExitConfirmed(data);
				goto IL_1087;
				IL_1087:
				if (data.SlotMode[slotNo] == LatencyMode.Entry2)
				{
					if (slotCloseReason[slotNo] != null)
					{
						slotCloseReason[slotNo] = null;
					}
					if (num2 == 2)
					{
						ProcessWaitingEntry(slotNo, newTick, ref opened, sessionController, tradeOrderInformation, tradeOrderInformation2, strategy, trade, abuseControlProcessor);
					}
					else
					{
						data.SlotMode[slotNo] = LatencyMode.ExitAll;
						slotCloseReason[slotNo] = "AlgoEmergency";
						slotPendingEntryDirection[slotNo] = 0;
					}
				}
				else if (data.SlotMode[slotNo] == LatencyMode.Entry2CFM)
				{
					if (num2 == 1)
					{
						TryIncreaseTriggerCounters(triggers[slotNo]);
						if (tradeOrderInformation3.Side == OrderSide.Buy)
						{
							triggers[slotNo].GapBuyAllowed = false;
						}
						else if (tradeOrderInformation3.Side == OrderSide.Sell)
						{
							triggers[slotNo].GapSellAllowed = false;
						}
						data.SlotMode[slotNo] = LatencyMode.Exit2;
						int num23 = slotBrokerIndexWithVirtualPosition[slotNo];
						OrderSide orderSide = ((slotLastRealOperation[slotNo] == SlotRealOperation.CloseLong) ? OrderSide.Sell : OrderSide.Buy);
						double openPrice = ((orderSide == OrderSide.Buy) ? data.SlowAsk[num23] : data.SlowBid[num23]);
						int num24 = slotCloseOrderSlippages[slotNo];
						if (trade.Length >= 2)
						{
							num24 += TradeProcessor.CalculateOpenSlippage(orderSide, slotVirtualSignalPrice[slotNo], openPrice, algo.PointInv_);
						}
						int openExecutionTimeMs2 = (int)(data.CurrentTime - slotVirtualSignalTime[slotNo]).TotalMilliseconds;
						slotOpportunities[slotNo] = new TradeOpportunityInformation();
						slotOpportunities[slotNo].Opened(slotNo, orderSide);
						slotOpportunities[slotNo].AddOpenOrder(data.CurrentTime, openExecutionTimeMs2, num24);
						strategy.EntryConfirmed(slotNo, data, num23, num24);
					}
					else
					{
						triggers[slotNo].ResetAllIncreaseCounters();
						data.SlotMode[slotNo] = LatencyMode.Entry2;
					}
				}
				if (data.SlotMode[slotNo] == LatencyMode.Exit2)
				{
					if (num2 == 1)
					{
						ProcessWaitingExit(slotNo, tradeOrderInformation3, newTick, strategy, trade, sessionController, abuseControlProcessor);
					}
					else
					{
						data.SlotMode[slotNo] = LatencyMode.ExitAll;
						slotCloseReason[slotNo] = "AlgoEmergency";
						slotPendingEntryDirection[slotNo] = 0;
					}
				}
				else if (data.SlotMode[slotNo] == LatencyMode.Exit2CFM)
				{
					if (num2 == 0)
					{
						data.SlotKeepHedgeOpenedCounter[slotNo] = 0;
						num16 = data.SlotHiddenProfitPt[slotNo];
						data.SlotOpportunityInitialBalancePt[slotNo] += num16;
						data.SlotHiddenProfitPt[slotNo] -= num16;
						TryIncreaseTriggerCounters(triggers[slotNo]);
						data.SlotMode[slotNo] = LatencyMode.Entry1;
						visual.OrderSeparator();
						if (!model.TabMode.IsBacktest())
						{
							visual.LogInfo("", data.CurrentTime);
						}
						int num25 = slotBrokerIndexWithVirtualPosition[slotNo];
						if (slotLastRealOperation[slotNo] != SlotRealOperation.CloseLong)
						{
							num15 = 1;
							if (num15 != 0)
							{
								num14 = data.SlowAsk[num25];
								goto IL_14b3;
							}
						}
						else
						{
							num15 = 0;
						}
						num14 = data.SlowBid[num25];
						goto IL_14b3;
					}
					triggers[slotNo].ResetAllIncreaseCounters();
					data.SlotMode[slotNo] = LatencyMode.Exit2;
				}
				goto IL_15d2;
			}
			data.SessionProfitPt = 0;
			for (int num26 = 0; num26 < algo.SlotsCount; num26++)
			{
				data.SessionProfitPt += data.SlotSessionBalancePt[num26] + data.SlotFloatingProfitPt[num26];
			}
			TrallingOrders(data.SessionProfitPt);
			sessionController.ProcessDrawdown(sessionController.InitialBalancePt + (double)data.SessionProfitPt);
			data.InitialBalancePt = (int)sessionController.InitialBalancePt;
			data.CurrentEquityPt = data.InitialBalancePt + data.SessionProfitPt;
			data.MaximumDrawdownPt = (int)sessionController.MaximumDrawdownPt;
			data.DrawdownThresholdPt = (int)sessionController.DrawdownEquityThresholdPt;
			if (sessionController.StateChanged)
			{
				if (sessionController.State == SessionState.DrawdownReached)
				{
					visual.LogError("Drawdown reached", data.CurrentTime);
				}
				if (sessionController.State == SessionState.Emergency)
				{
					visual.LogError("Emergency", data.CurrentTime);
					for (int num27 = 0; num27 < algo.SlotsCount; num27++)
					{
						data.SlotMode[num27] = LatencyMode.ExitAll;
						slotCloseReason[num27] = "Emergency";
						slotOpportunities[num27]?.SetCloseReason(slotCloseReason[num27]);
					}
				}
			}
			model.DashSessionProfitPt = data.SessionProfitPt;
			model.DashMaximumDrawdownPt = data.MaximumDrawdownPt;
		}
		return data;
	}

	private void TryIncreaseTriggerCounters(AlgoTriggers t)
	{
		if (t.IncreaseToxicOnConnectorNo != 0)
		{
			if (t.IncreaseToxicOnConnectorNo == 20)
			{
				data.Toxic1++;
			}
			else
			{
				data.Toxic2++;
			}
			t.IncreaseToxicOnConnectorNo = 0;
		}
		if (t.IncreasePositionsOnConnectorNo != 0)
		{
			if (t.IncreasePositionsOnConnectorNo == 20)
			{
				data.Positions1++;
			}
			else
			{
				data.Positions2++;
			}
			t.IncreasePositionsOnConnectorNo = 0;
		}
		if (t.IncreaseOpportunitiesOnConnectorNo != 0)
		{
			if (t.IncreaseOpportunitiesOnConnectorNo == 20)
			{
				data.Opportunities1++;
			}
			else
			{
				data.Opportunities2++;
			}
			t.IncreaseOpportunitiesOnConnectorNo = 0;
		}
	}

	private void ProcessWaitingEntry(int slotNo, AlgoTickEvent newTick, ref bool opened, SessionController sessionController, TradeOrderInformation buyOrder, TradeOrderInformation sellOrder, ICloudLatencyStrategy strategy, TradeProcessor[] trade, AbuseControlProcessor abuseControlProcessor)
	{
		int num = 0;
		bool flag = false;
		int num2 = 20;
		bool flag2 = false;
		int executionDelayMs = algo.ExecutionDelayMs;
		bool flag3 = executionDelayMs > 0;
		if (!flag3)
		{
			slotPendingEntryDirection[slotNo] = 0;
			slotPendingEntryReversed[slotNo] = false;
		}
		else if (!model.TabMode.IsBacktest() && slotPendingEntryDirection[slotNo] != 0)
		{
			LatencyMode latencyMode = data.SlotMode[slotNo];
			if ((latencyMode != LatencyMode.Entry1 && latencyMode != LatencyMode.Entry2) || 1 == 0)
			{
				slotPendingEntryDirection[slotNo] = 0;
				slotPendingEntryReversed[slotNo] = false;
			}
			else
			{
				if (!((data.CurrentTime - slotPendingEntryTime[slotNo]).TotalMilliseconds >= (double)executionDelayMs))
				{
					return;
				}
				bool flag4 = model.AllowOpenLong && (triggers[slotNo].GapBuyAllowed || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
				bool flag5 = model.AllowOpenShort && (triggers[slotNo].GapSellAllowed || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
				bool flag6 = ((slotPendingEntryDirection[slotNo] > 0) ? flag4 : flag5);
				if (opened || !sessionController.CanOpenOpportunities || !abuseControlProcessor.TradingAllowed || !flag6)
				{
					slotPendingEntryDirection[slotNo] = 0;
					slotPendingEntryReversed[slotNo] = false;
					visual.LogInfo($"[{slotNo}] Pending entry cancelled: trading no longer allowed after delay.", data.CurrentTime);
					return;
				}
				num = slotPendingEntryDirection[slotNo];
				flag = slotPendingEntryReversed[slotNo];
				num2 = slotPendingEntryConnectorNo[slotNo];
				slotPendingEntryDirection[slotNo] = 0;
				slotPendingEntryReversed[slotNo] = false;
				flag2 = true;
				visual.LogInfo($"[{slotNo}] Pending entry direction {num} executed after {algo.ExecutionDelayMs} ms delay.", data.CurrentTime);
			}
		}
		if (buyOrder != null && sellOrder != null)
		{
			data.SlotSignalBroker[slotNo] = LatencySignalBroker.Any;
		}
		else if (buyOrder == null && sellOrder == null)
		{
			if (trade.Length >= 2 && algo.Type == LatencyType.Hidden && algo.HiddenToxicControl.CycleEntry == HiddenCycleEntry.Any)
			{
				data.SlotSignalBroker[slotNo] = LatencySignalBroker.Any;
			}
			else
			{
				num2 = 20 + slotBrokerIndexForEntry1[slotNo];
				data.SlotSignalBroker[slotNo] = ((num2 != 20) ? LatencySignalBroker.B2 : LatencySignalBroker.B1);
			}
		}
		if (!flag2 && !opened && newTick != null && newTick.ConnectorNo < 10 && sessionController.CanOpenOpportunities && abuseControlProcessor.TradingAllowed)
		{
			bool allowLong = model.AllowOpenLong && (triggers[slotNo].GapBuyAllowed || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
			bool allowShort = model.AllowOpenShort && (triggers[slotNo].GapSellAllowed || algo.AllowMultipleEntryOnSameGap) && model.SchedulerAllowToOpenNewPositions();
			int num3 = slotBrokerIndexForEntry1[slotNo];
			int num4 = slotBrokerIndexForEntry1[slotNo];
			if (buyOrder != null && sellOrder != null)
			{
				num3 = 0;
				num4 = 0;
				if (trade.Length >= 2 && algo.Type == LatencyType.Hidden && algo.HiddenToxicControl.HedgeExit == HiddenHedgeExit.AtFirstBroker)
				{
					if (buyOrder.ConnectorNo == 20)
					{
						allowLong = false;
					}
					if (sellOrder.ConnectorNo == 20)
					{
						allowShort = false;
					}
				}
			}
			num = strategy.GetTradeDirection(slotNo, newTick.ConnectorNo, num3, num4, buyOrder?.OpenTime, sellOrder?.OpenTime, data, allowLong, allowShort);
			flag = strategy.LastSignalReversed;
			if (num == 0 && trade.Length >= 2 && data.SlotSignalBroker[slotNo] == LatencySignalBroker.Any)
			{
				num3 ^= 1;
				num4 ^= 1;
				num = strategy.GetTradeDirection(slotNo, newTick.ConnectorNo, num3, num4, buyOrder?.OpenTime, sellOrder?.OpenTime, data, allowLong, allowShort);
				flag = strategy.LastSignalReversed;
				if (num != 0)
				{
					num2 = 20 + num3;
				}
			}
		}
		if (num == 0 && sessionController.CanOpenOpportunities && !opened && abuseControlProcessor.TradingAllowed)
		{
			num = atc.SignalsControl.GetTradeDirection();
		}
		if (tradeStopOrders && !cheshTradeStopOrders)
		{
			cheshTradeStopOrders = true;
			visual.LogError("Drawdown pips reached", data.CurrentTime);
		}
		if (flag3 && !flag2 && num != 0 && !model.TabMode.IsBacktest() && slotPendingEntryDirection[slotNo] == 0)
		{
			slotPendingEntryDirection[slotNo] = num;
			slotPendingEntryReversed[slotNo] = flag;
			slotPendingEntryTime[slotNo] = data.CurrentTime;
			slotPendingEntryConnectorNo[slotNo] = num2;
			visual.LogInfo($"[{slotNo}] Entry signal direction {num} deferred by {algo.ExecutionDelayMs} ms (ExecutionDelayMs).", data.CurrentTime);
			return;
		}
		DateTime currentTime = data.CurrentTime;
		if (flag3 && model.TabMode.IsBacktest())
		{
			currentTime = data.CurrentTime.AddMilliseconds(executionDelayMs);
		}
		if (num > 0)
		{
			slotVirtualSignalTime[slotNo] = data.CurrentTime;
			if (buyOrder == null && sellOrder == null)
			{
				if (!tradeStopOrders)
				{
					int num5 = num2 - 20;
					opened = true;
					model.DashSignals++;
					double num6 = ((num5 == 0) ? data.SlotNextVolume1[slotNo] : data.SlotNextVolume2[slotNo]);
					string text = null;
					double num7;
					if (algo.FixTP > 0.0)
					{
						num7 = algo.FixTP;
					}
					else
					{
						num7 = ((algo.UseDifferentSettings && num5 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
					}
					decimal num8 = (decimal)num7;
					if (algo.FixTpPlusSignal)
					{
						int num9 = ((num > 0) ? ((int)Math.Round(data.OpenGapBuyPt[0][num5], 0)) : ((int)Math.Round(0.0 - data.OpenGapSellPt[0][num5], 0)));
						num8 += (decimal)num9;
					}
					if (num8 > 0m && algo.FixTP > 0.0 && !algo.TakeProfitClose)
					{
						text = "TP_PIPS:" + num8.ToString(CultureInfo.InvariantCulture);
					}
					double num10;
					if (algo.FixSL > 0.0)
					{
						num10 = algo.FixSL;
					}
					else
					{
						num10 = ((algo.UseDifferentSettings && num5 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
					}
					decimal num11 = (decimal)num10;
					if (num11 > 0m && algo.FixSL > 0.0 && !algo.TakeProfitClose)
					{
						string text2 = "SL_PIPS:" + num11.ToString(CultureInfo.InvariantCulture);
						text = (string.IsNullOrEmpty(text) ? text2 : (text + ";" + text2));
					}
					TradeCommandOpen tradeCommandOpen = trade[num5].OpenOrder(new TradeCommandOpenRequest
					{
						SlotNo = slotNo,
						Reason = OrderReason.OpportunityOpen,
						Fill = model.SlowProviders[num5].Fill,
						Side = OrderSide.Buy,
						FastPrice = rawFastAsk,
						Volume = num6,
						CurrentTime = currentTime,
						ForceMarketOrder = false,
						QuoteId = text,
						GapPt = (int)Math.Round(data.OpenGapBuyPt[0][num5], 0)
					});
					double num12;
					if (algo.FixTP > 0.0)
					{
						num12 = algo.FixTP;
					}
					else
					{
						num12 = ((algo.UseDifferentSettings && num5 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
					}
					decimal num13 = (decimal)num12;
					if (algo.FixTpPlusSignal)
					{
						int num14 = ((num > 0) ? ((int)Math.Round(data.OpenGapBuyPt[0][num5], 0)) : ((int)Math.Round(0.0 - data.OpenGapSellPt[0][num5], 0)));
						num13 += (decimal)num14;
					}
					if (num13 > 0m && algo.FixTP > 0.0 && !algo.TakeProfitClose && string.IsNullOrEmpty(tradeCommandOpen.QuoteId))
					{
						decimal num15 = (decimal)algo.Point_;
						decimal d = (decimal)tradeCommandOpen.SentPrice + num13 * num15;
						int digits = algo.Digits;
						tradeCommandOpen.QuoteId = "TP_PRICE:" + Math.Round(d, digits).ToString(CultureInfo.InvariantCulture);
					}
					double num16;
					if (algo.FixSL > 0.0)
					{
						num16 = algo.FixSL;
					}
					else
					{
						num16 = ((algo.UseDifferentSettings && num5 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
					}
					decimal num17 = (decimal)num16;
					if (num17 > 0m && algo.FixSL > 0.0 && !algo.TakeProfitClose && string.IsNullOrEmpty(tradeCommandOpen.QuoteId))
					{
						decimal num18 = (decimal)algo.Point_;
						decimal d2 = (decimal)tradeCommandOpen.SentPrice - num17 * num18;
						int digits2 = algo.Digits;
						tradeCommandOpen.QuoteId = "SL_PRICE:" + Math.Round(d2, digits2).ToString(CultureInfo.InvariantCulture);
					}
					abuseControlProcessor.OrderSent(data.CurrentTime);
					visual.LogInfo($"[{slotNo}] BUY {trade[num5].ProviderModel.Name} {trade[num5].Symbol} {tradeCommandOpen.SentOrderType} {num6:G8} at {trade[num5].FormatPrice(tradeCommandOpen.SentPrice)} Gap={AlgoLatencyDiagnosticsBase.FormatGaps(data.OpenGapBuyPt, num5)} pt{(flag ? " REVERSED" : "")}.", data.CurrentTime);
					visual.TradeSignal(new TradeSignal
					{
						ConnectorNo = num2,
						Price = tradeCommandOpen.CommandPrice,
						Time = data.CurrentTime,
						Side = OrderSide.Buy
					});
					slotBrokerIndexWithVirtualPosition[slotNo] = num5;
					slotVirtualSignalPrice[slotNo] = tradeCommandOpen.CommandPrice;
					slotLastRealOperationBrokerIndex[slotNo] = num5;
					slotLastRealOperation[slotNo] = SlotRealOperation.OpenLong;
					triggers[slotNo].IncreaseOpportunitiesOnConnectorNo = num2;
					if (!strategy.ImmediatelyEntry)
					{
						triggers[slotNo].IncreaseToxicOnConnectorNo = num2;
					}
					else
					{
						triggers[slotNo].IncreaseToxicOnConnectorNo = 0;
					}
					triggers[slotNo].IncreasePositionsOnConnectorNo = num2;
					slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
					data.SlotMode[slotNo] = LatencyMode.Entry1CFM;
				}
			}
			else
			{
				opened = true;
				model.DashSignals++;
				TradeCommandClose tradeCommandClose = trade[sellOrder.ConnectorNo - 20].CloseOrder(new TradeCommandCloseRequest
				{
					Order = sellOrder,
					FastPrice = rawFastAsk,
					Reason = OrderReason.OpportunityOpen,
					Fill = model.SlowProviders[sellOrder.ConnectorNo - 20].Fill,
					CurrentTime = currentTime,
					ForceMarketOrder = false,
					QuoteId = null,
					GapPt = (int)Math.Round(data.OpenGapBuyPt[0][sellOrder.ConnectorNo - 20], 0)
				});
				abuseControlProcessor.OrderSent(data.CurrentTime);
				visual.LogInfo($"[{slotNo}] CLOSE SELL {trade[sellOrder.ConnectorNo - 20].ProviderModel.Name} {trade[sellOrder.ConnectorNo - 20].Symbol} {tradeCommandClose.SentOrderType} at {trade[sellOrder.ConnectorNo - 20].FormatPrice(tradeCommandClose.SentPrice)} Gap={AlgoLatencyDiagnosticsBase.FormatGaps(data.OpenGapBuyPt, sellOrder.ConnectorNo - 20)} pt.", data.CurrentTime);
				visual.TradeSignal(new TradeSignal
				{
					ConnectorNo = sellOrder.ConnectorNo,
					Price = tradeCommandClose.CommandPrice,
					Time = data.CurrentTime,
					Side = OrderSide.Buy
				});
				slotBrokerIndexWithVirtualPosition[slotNo] = buyOrder.ConnectorNo - 20;
				slotVirtualSignalPrice[slotNo] = data.SlowAsk[buyOrder.ConnectorNo - 20];
				slotLastRealOperationBrokerIndex[slotNo] = sellOrder.ConnectorNo;
				slotLastRealOperation[slotNo] = SlotRealOperation.CloseShort;
				triggers[slotNo].IncreaseOpportunitiesOnConnectorNo = sellOrder.ConnectorNo;
				slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
				data.SlotMode[slotNo] = LatencyMode.Entry2CFM;
			}
		}
		else
		{
			if (num >= 0)
			{
				return;
			}
			slotVirtualSignalTime[slotNo] = data.CurrentTime;
			if (buyOrder == null && sellOrder == null)
			{
				if (tradeStopOrders)
				{
					return;
				}
				int num19 = num2 - 20;
				opened = true;
				model.DashSignals++;
				double num20 = ((num19 == 0) ? data.SlotNextVolume1[slotNo] : data.SlotNextVolume2[slotNo]);
				string text3 = null;
				double num21;
				if (algo.FixTP > 0.0)
				{
					num21 = algo.FixTP;
				}
				else
				{
					num21 = ((algo.UseDifferentSettings && num19 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
				}
				decimal num22 = (decimal)num21;
				if (algo.FixTpPlusSignal)
				{
					int num23 = ((num < 0) ? ((int)Math.Round(0.0 - data.OpenGapSellPt[0][num19], 0)) : ((int)Math.Round(data.OpenGapBuyPt[0][num19], 0)));
					num22 += (decimal)num23;
				}
				if (num22 > 0m && algo.FixTP > 0.0 && !algo.TakeProfitClose)
				{
					text3 = "TP_PIPS:" + num22.ToString(CultureInfo.InvariantCulture);
				}
				double num24;
				if (algo.FixSL > 0.0)
				{
					num24 = algo.FixSL;
				}
				else
				{
					num24 = ((algo.UseDifferentSettings && num19 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
				}
				decimal num25 = (decimal)num24;
				if (num25 > 0m && algo.FixSL > 0.0 && !algo.TakeProfitClose)
				{
					string text4 = "SL_PIPS:" + num25.ToString(CultureInfo.InvariantCulture);
					text3 = (string.IsNullOrEmpty(text3) ? text4 : (text3 + ";" + text4));
				}
				TradeCommandOpen tradeCommandOpen2 = trade[num19].OpenOrder(new TradeCommandOpenRequest
				{
					SlotNo = slotNo,
					Reason = OrderReason.OpportunityOpen,
					Fill = model.SlowProviders[num19].Fill,
					Side = OrderSide.Sell,
					FastPrice = rawFastBid,
					Volume = num20,
					CurrentTime = currentTime,
					ForceMarketOrder = false,
					QuoteId = text3,
					GapPt = (int)Math.Round(data.OpenGapSellPt[0][num19], 0)
				});
				double num26;
				if (algo.FixTP > 0.0)
				{
					num26 = algo.FixTP;
				}
				else
				{
					num26 = ((algo.UseDifferentSettings && num19 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
				}
				decimal num27 = (decimal)num26;
				if (algo.FixTpPlusSignal)
				{
					int num28 = ((num < 0) ? ((int)Math.Round(0.0 - data.OpenGapSellPt[0][num19], 0)) : ((int)Math.Round(data.OpenGapBuyPt[0][num19], 0)));
					num27 += (decimal)num28;
				}
				if (num27 > 0m && algo.FixTP > 0.0 && !algo.TakeProfitClose && string.IsNullOrEmpty(tradeCommandOpen2.QuoteId))
				{
					decimal num29 = (decimal)algo.Point_;
					decimal d3 = (decimal)tradeCommandOpen2.SentPrice - num27 * num29;
					int digits3 = algo.Digits;
					tradeCommandOpen2.QuoteId = "TP_PRICE:" + Math.Round(d3, digits3).ToString(CultureInfo.InvariantCulture);
				}
				double num30;
				if (algo.FixSL > 0.0)
				{
					num30 = algo.FixSL;
				}
				else
				{
					num30 = ((algo.UseDifferentSettings && num19 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
				}
				decimal num31 = (decimal)num30;
				if (num31 > 0m && algo.FixSL > 0.0 && !algo.TakeProfitClose && string.IsNullOrEmpty(tradeCommandOpen2.QuoteId))
				{
					decimal num32 = (decimal)algo.Point_;
					decimal d4 = (decimal)tradeCommandOpen2.SentPrice + num31 * num32;
					int digits4 = algo.Digits;
					tradeCommandOpen2.QuoteId = "SL_PRICE:" + Math.Round(d4, digits4).ToString(CultureInfo.InvariantCulture);
				}
				if (model.Close.RealTp)
				{
					double num33;
					if (algo.FixTP > 0.0)
					{
						num33 = algo.FixTP;
					}
					else
					{
						num33 = ((algo.UseDifferentSettings && num19 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
					}
					decimal num34 = (decimal)num33;
					if (num34 > 0m)
					{
						decimal num35 = (decimal)algo.Point_;
						decimal d5 = (decimal)tradeCommandOpen2.SentPrice - num34 * num35;
						int digits5 = algo.Digits;
						tradeCommandOpen2.QuoteId = "TP_PRICE:" + Math.Round(d5, digits5).ToString(CultureInfo.InvariantCulture);
					}
				}
				abuseControlProcessor.OrderSent(data.CurrentTime);
				visual.LogInfo($"[{slotNo}] SELL {trade[num19].ProviderModel.Name} {trade[num19].Symbol} {tradeCommandOpen2.SentOrderType} {num20:G8} at {trade[num19].FormatPrice(tradeCommandOpen2.SentPrice)} Gap={AlgoLatencyDiagnosticsBase.FormatGaps(data.OpenGapSellPt, num19)} pt{(flag ? " REVERSED" : "")}.", data.CurrentTime);
				visual.TradeSignal(new TradeSignal
				{
					ConnectorNo = num2,
					Price = tradeCommandOpen2.CommandPrice,
					Time = data.CurrentTime,
					Side = OrderSide.Sell
				});
				slotBrokerIndexWithVirtualPosition[slotNo] = num19;
				slotVirtualSignalPrice[slotNo] = tradeCommandOpen2.CommandPrice;
				slotLastRealOperationBrokerIndex[slotNo] = num19;
				slotLastRealOperation[slotNo] = SlotRealOperation.OpenShort;
				triggers[slotNo].IncreaseOpportunitiesOnConnectorNo = num2;
				if (!strategy.ImmediatelyEntry)
				{
					triggers[slotNo].IncreaseToxicOnConnectorNo = num2;
				}
				else
				{
					triggers[slotNo].IncreaseToxicOnConnectorNo = 0;
				}
				triggers[slotNo].IncreasePositionsOnConnectorNo = num2;
				slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
				data.SlotMode[slotNo] = LatencyMode.Entry1CFM;
			}
			else
			{
				opened = true;
				model.DashSignals++;
				TradeCommandClose tradeCommandClose2 = trade[buyOrder.ConnectorNo - 20].CloseOrder(new TradeCommandCloseRequest
				{
					Order = buyOrder,
					FastPrice = rawFastBid,
					Reason = OrderReason.OpportunityOpen,
					Fill = model.SlowProviders[buyOrder.ConnectorNo - 20].Fill,
					CurrentTime = currentTime,
					ForceMarketOrder = false,
					QuoteId = null,
					GapPt = (int)Math.Round(data.OpenGapSellPt[0][buyOrder.ConnectorNo - 20], 0)
				});
				abuseControlProcessor.OrderSent(data.CurrentTime);
				visual.LogInfo($"[{slotNo}] CLOSE BUY {trade[buyOrder.ConnectorNo - 20].ProviderModel.Name} {trade[buyOrder.ConnectorNo - 20].Symbol} {tradeCommandClose2.SentOrderType} at {trade[buyOrder.ConnectorNo - 20].FormatPrice(tradeCommandClose2.SentPrice)} Gap={AlgoLatencyDiagnosticsBase.FormatGaps(data.OpenGapSellPt, buyOrder.ConnectorNo - 20)} pt.", data.CurrentTime);
				visual.TradeSignal(new TradeSignal
				{
					ConnectorNo = buyOrder.ConnectorNo,
					Price = tradeCommandClose2.CommandPrice,
					Time = data.CurrentTime,
					Side = OrderSide.Sell
				});
				slotBrokerIndexWithVirtualPosition[slotNo] = sellOrder.ConnectorNo - 20;
				slotVirtualSignalPrice[slotNo] = data.SlowBid[sellOrder.ConnectorNo - 20];
				slotLastRealOperationBrokerIndex[slotNo] = buyOrder.ConnectorNo - 20;
				slotLastRealOperation[slotNo] = SlotRealOperation.CloseLong;
				slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
				data.SlotMode[slotNo] = LatencyMode.Entry2CFM;
				triggers[slotNo].IncreaseOpportunitiesOnConnectorNo = buyOrder.ConnectorNo;
			}
		}
	}

	private void ProcessWaitingExit(int slotNo, TradeOrderInformation oneOrder, AlgoTickEvent newTick, ICloudLatencyStrategy strategy, TradeProcessor[] trade, SessionController sessionController, AbuseControlProcessor abuseControlProcessor)
	{
		if (newTick == null)
		{
			return;
		}
		strategy.NormalizeProfits(slotNo, data);
		if (!sessionController.CanCloseOpportunities || !abuseControlProcessor.TradingAllowed || !strategy.CheckCloseConditions(slotNo, data))
		{
			return;
		}
		slotVirtualSignalTime[slotNo] = data.CurrentTime;
		bool flag = algo.Type == LatencyType.Hidden && algo.HiddenToxicControl.KeepHedgeOpenedTimes > 0 && data.SlotKeepHedgeOpenedCounter[slotNo] < algo.HiddenToxicControl.KeepHedgeOpenedTimes;
		if (algo.Type == LatencyType.Hidden && (data.SlotMode[slotNo] == LatencyMode.Exit1 || ((data.SlotMode[slotNo] == LatencyMode.Exit2) & flag)))
		{
			double num = Math.Abs(data.SlotOrderVolume1[slotNo] + data.SlotOrderVolume2[slotNo]);
			int num2 = (oneOrder.ConnectorNo - 20) ^ 1;
			if (trade.Length == 1)
			{
				num2 = 0;
			}
			if (num2 == 1)
			{
				num = VolumeCalculator.RoundVolume(num * algo.Volume2.Multiplier, algo.Volume2.MinVolume, algo.Volume2.MaxVolume, algo.Volume2.VolumeStep);
			}
			else if (trade.Length >= 2)
			{
				num = VolumeCalculator.RoundVolume(num / algo.Volume2.Multiplier, algo.Volume1.MinVolume, algo.Volume1.MaxVolume, algo.Volume1.VolumeStep);
			}
			string text = null;
			double num3;
			if (algo.FixTP > 0.0)
			{
				num3 = algo.FixTP;
			}
			else
			{
				num3 = ((algo.UseDifferentSettings && num2 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
			}
			decimal num4 = (decimal)num3;
			if (num4 > 0m && algo.FixTP > 0.0 && !algo.TakeProfitClose)
			{
				text = "TP_PIPS:" + num4.ToString(CultureInfo.InvariantCulture);
			}
			double num5;
			if (algo.FixSL > 0.0)
			{
				num5 = algo.FixSL;
			}
			else
			{
				num5 = ((algo.UseDifferentSettings && num2 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
			}
			decimal num6 = (decimal)num5;
			if (num6 > 0m && algo.FixSL > 0.0 && !algo.TakeProfitClose)
			{
				string text2 = "SL_PIPS:" + num6.ToString(CultureInfo.InvariantCulture);
				text = (string.IsNullOrEmpty(text) ? text2 : (text + ";" + text2));
			}
			TradeCommandOpen tradeCommandOpen = trade[num2].OpenOrder(new TradeCommandOpenRequest
			{
				SlotNo = slotNo,
				Reason = OrderReason.OpportunityClose,
				Fill = model.SlowProviders[num2].Fill,
				Side = ((oneOrder.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy),
				FastPrice = ((oneOrder.Side == OrderSide.Buy) ? rawFastBid : rawFastAsk),
				Volume = num,
				CurrentTime = data.CurrentTime,
				ForceMarketOrder = algo.HiddenToxicControl.ForceMarketOrderForOppExit,
				QuoteId = text,
				GapPt = (int)Math.Round((oneOrder.Side == OrderSide.Buy) ? data.OpenGapSellPt[0][num2] : data.OpenGapBuyPt[0][num2], 0)
			});
			abuseControlProcessor.OrderSent(data.CurrentTime);
			visual.LogInfo($"[{slotNo}] {((oneOrder.Side == OrderSide.Buy) ? "SELL" : "BUY")} {trade[num2].ProviderModel.Name} {trade[num2].Symbol} {tradeCommandOpen.SentOrderType} {num:G8} at {trade[num2].FormatPrice(tradeCommandOpen.SentPrice)} [{strategy.CloseReason}].", data.CurrentTime);
			visual.TradeSignal(new TradeSignal
			{
				ConnectorNo = num2 + 20,
				Price = tradeCommandOpen.CommandPrice,
				Time = data.CurrentTime,
				Side = ((oneOrder.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy)
			});
			slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
			data.SlotMode[slotNo] = LatencyMode.Exit1CFM;
			triggers[slotNo].IncreasePositionsOnConnectorNo = num2 + 20;
			slotVirtualSignalPrice[slotNo] = ((oneOrder.Side == OrderSide.Buy) ? data.SlowBid[oneOrder.ConnectorNo - 20] : data.SlowAsk[oneOrder.ConnectorNo - 20]);
			slotBrokerIndexWithVirtualPosition[slotNo] = oneOrder.ConnectorNo - 20;
			slotLastRealOperationBrokerIndex[slotNo] = num2;
			slotLastRealOperation[slotNo] = ((oneOrder.Side == OrderSide.Buy) ? SlotRealOperation.OpenShort : SlotRealOperation.OpenLong);
			slotCloseReason[slotNo] = strategy.CloseReason;
			return;
		}
		if (algo.TakeProfitClose && !tpCloseModifiedOrderIds.Contains(oneOrder.Id) && slowConnectors != null && slowConnectors.Count > oneOrder.ConnectorNo - 20)
		{
			try
			{
				int num7 = oneOrder.ConnectorNo - 20;
				decimal num8 = (decimal)algo.Point_;
				double num9;
				if (algo.FixTP > 0.0)
				{
					num9 = algo.FixTP;
				}
				else
				{
					num9 = ((algo.UseDifferentSettings && num7 == 1) ? algo.ExitRules2.TakeProfit : algo.ExitRules.TakeProfit);
				}
				decimal num10 = (decimal)num9;
				double num11;
				if (algo.FixSL > 0.0)
				{
					num11 = algo.FixSL;
				}
				else
				{
					num11 = ((algo.UseDifferentSettings && num7 == 1) ? algo.ExitRules2.StopLoss : algo.ExitRules.StopLoss);
				}
				decimal num12 = (decimal)num11;
				decimal d = ((oneOrder.Side == OrderSide.Buy) ? ((decimal)data.SlowBid[num7] + num10 * num8) : ((decimal)data.SlowAsk[num7] - num10 * num8));
				decimal d2 = ((oneOrder.Side == OrderSide.Buy) ? ((decimal)data.SlowBid[num7] - num12 * num8) : ((decimal)data.SlowAsk[num7] + num12 * num8));
				int digits = algo.Digits;
				decimal num13 = Math.Round(d, digits);
				decimal slPrice = Math.Round(d2, digits);
				OrderModifyResult orderModifyResult = slowConnectors[num7]?.Modify(new OrderModifyRequest
				{
					Fill = model.SlowProviders[num7].Fill,
					CancelToken = new ManualResetEvent(initialState: false),
					Symbol = model.SlowProviders[num7].Symbol,
					OrderId = oneOrder.Id,
					Side = oneOrder.Side,
					SlPrice = slPrice,
					TpPrice = num13,
					Magic = model.SlowProviders[num7].Magic,
					PlacedType = (int)model.SlowProviders[num7].PlacedType,
					Comment = model.SlowProviders[num7].Comment
				});
				if (orderModifyResult == null || string.IsNullOrEmpty(orderModifyResult.Error))
				{
					visual.LogInfo($"[{slotNo}] TakeProfitClose set TP to {trade[num7].FormatPrice((double)num13)}", data.CurrentTime);
					tpCloseModifiedOrderIds.Add(oneOrder.Id);
					slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
					data.SlotMode[slotNo] = ((data.SlotMode[slotNo] == LatencyMode.Exit1) ? LatencyMode.Exit1CFM : LatencyMode.Exit2CFM);
					slotVirtualSignalPrice[slotNo] = ((oneOrder.Side == OrderSide.Buy) ? data.SlowBid[num7] : data.SlowAsk[num7]);
					slotBrokerIndexWithVirtualPosition[slotNo] = num7;
					slotLastRealOperationBrokerIndex[slotNo] = num7;
					slotLastRealOperation[slotNo] = ((oneOrder.Side == OrderSide.Buy) ? SlotRealOperation.CloseLong : SlotRealOperation.CloseShort);
					slotCloseReason[slotNo] = strategy.CloseReason;
					return;
				}
				visual.LogWarning($"[{slotNo}] TakeProfitClose modify failed: {orderModifyResult.Error} (tp={trade[num7].FormatPrice((double)num13)})", data.CurrentTime);
			}
			catch (Exception ex)
			{
				visual.LogWarning($"[{slotNo}] TakeProfitClose exception: {ex.Message}", data.CurrentTime);
			}
		}
		if (!algo.TakeProfitClose)
		{
			TradeCommandClose tradeCommandClose = trade[oneOrder.ConnectorNo - 20].CloseOrder(new TradeCommandCloseRequest
			{
				Order = oneOrder,
				FastPrice = ((oneOrder.Side == OrderSide.Buy) ? rawFastBid : rawFastAsk),
				Reason = OrderReason.OpportunityClose,
				Fill = model.SlowProviders[oneOrder.ConnectorNo - 20].Fill,
				CurrentTime = data.CurrentTime,
				ForceMarketOrder = algo.HiddenToxicControl.ForceMarketOrderForOppExit,
				QuoteId = null,
				GapPt = (int)Math.Round((oneOrder.Side == OrderSide.Buy) ? data.OpenGapSellPt[0][oneOrder.ConnectorNo - 20] : data.OpenGapBuyPt[0][oneOrder.ConnectorNo - 20], 0)
			});
			abuseControlProcessor.OrderSent(data.CurrentTime);
			visual.LogInfo($"[{slotNo}] CLOSE {oneOrder.Side} {trade[oneOrder.ConnectorNo - 20].ProviderModel.Name} {trade[oneOrder.ConnectorNo - 20].Symbol} {tradeCommandClose.SentOrderType} {oneOrder.Volume:G8} at {trade[oneOrder.ConnectorNo - 20].FormatPrice(tradeCommandClose.SentPrice)} [{strategy.CloseReason}].", data.CurrentTime);
			visual.TradeSignal(new TradeSignal
			{
				ConnectorNo = oneOrder.ConnectorNo,
				Price = tradeCommandClose.CommandPrice,
				Time = data.CurrentTime,
				Side = ((oneOrder.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy)
			});
			slotBeforeConfirmationMode[slotNo] = data.SlotMode[slotNo];
			data.SlotMode[slotNo] = ((data.SlotMode[slotNo] == LatencyMode.Exit1) ? LatencyMode.Exit1CFM : LatencyMode.Exit2CFM);
			slotVirtualSignalPrice[slotNo] = tradeCommandClose.CommandPrice;
			slotBrokerIndexWithVirtualPosition[slotNo] = oneOrder.ConnectorNo - 20;
			slotLastRealOperationBrokerIndex[slotNo] = oneOrder.ConnectorNo - 20;
			slotLastRealOperation[slotNo] = ((oneOrder.Side == OrderSide.Buy) ? SlotRealOperation.CloseLong : SlotRealOperation.CloseShort);
			slotCloseReason[slotNo] = strategy.CloseReason;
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

	private void OnFastConnectorsLogin(IConnector specific)
	{
		for (int i = 0; i < fastConnectors.Count; i++)
		{
			if (specific == null || specific == fastConnectors[i])
			{
				fastConnectors[i].Subscribe(fastSymbols[i], model.FastProviders[i].GetSymbolId());
			}
		}
	}

	private void FastConnector_LoggedIn(object sender, EventArgs e)
	{
		OnFastConnectorsLogin(sender as IConnector);
	}

	private void OnSlowConnectorsLogin(IConnector specific)
	{
		for (int i = 0; i < slowConnectors.Count; i++)
		{
			if (specific == null || specific == slowConnectors[i])
			{
				slowConnectors[i].Subscribe(slowSymbols[i], model.SlowProviders[i].GetSymbolId());
			}
		}
	}

	private void SlowConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSlowConnectorsLogin(sender as IConnector);
	}

	private void OnProviderConnectorsLogin(IConnector specific)
	{
		for (int i = 0; i < signalConnectors.Count; i++)
		{
			if (specific == null || specific == signalConnectors[i])
			{
				signalConnectors[i].Subscribe(signalsSymbols[i], model.Providers[i].GetSymbolId());
			}
		}
	}

	private void ProviderConnector_LoggedIn(object sender, EventArgs e)
	{
		OnProviderConnectorsLogin(sender as IConnector);
	}

	private void FastConnector_Tick(object sender, TickEventArgs e)
	{
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector))
		{
			return;
		}
		for (int i = 0; i < fastConnectors.Count; i++)
		{
			if (fastSymbols[i] == e.Symbol && fastConnectors[i] == connector)
			{
				double bid = Math.Round((double)e.Bid, fastDigits[i]);
				double ask = Math.Round((double)e.Ask, fastDigits[i]);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i + fastsConfig.ConnectorNoOffset, bid, ask);
				eventsQueue.Enqueue(algoTickEvent);
			}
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
			if (signalsSymbols[i] == e.Symbol && signalConnectors[i] == connector)
			{
				double bid = Math.Round((double)e.Bid, signalsDigits[i]);
				double ask = Math.Round((double)e.Ask, signalsDigits[i]);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i + signalsConfig.ConnectorNoOffset, bid, ask);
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
				double bid = Math.Round((double)e.Bid, slowDigits[i]);
				double ask = Math.Round((double)e.Ask, slowDigits[i]);
				AlgoTickEvent algoTickEvent = ticksPool.Get();
				algoTickEvent.Initialize(i + slowsConfig.ConnectorNoOffset, bid, ask);
				eventsQueue.Enqueue(algoTickEvent);
			}
		}
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		if (model.TabMode.IsBacktestMulti())
		{
			btMulti.OnStartPressed(eventsReceiver);
		}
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

	private void BuClone_Click(object sender, RoutedEventArgs e)
	{
		eventsReceiver.OnTradeTabEvent(new TradeTabCloneEvent(model));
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
		ProviderEditDialog.AddProvider(model, model.FastProviders, fastsConfig.Name, fastsConfig.MaximumCount, fastsConfig.ShowInternalProviders, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddProviderProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.Providers, signalsConfig.Name, signalsConfig.MaximumCount, signalsConfig.ShowInternalProviders, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddSlowProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.SlowProviders, slowsConfig.Name, slowsConfig.MaximumCount, slowsConfig.ShowInternalProviders, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: true);
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
	}}
