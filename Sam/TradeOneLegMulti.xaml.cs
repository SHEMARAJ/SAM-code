using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegMulti;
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

public partial class TradeOneLegMulti : UserControl, ITradeTabInterface, ITradeVisualizerListener, ITradeProcessorListener, IComponentConnector
{
	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private AlgoOneLegMultiModel algo;

	private AlgoControlModel control;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private AlgoOneLegMultiDiagnosticsSetters diagnosticsSetters;

	private AlgoOneLegMultiChartSetters liveChartSetters;

	private ITradeTabEventsReceiver eventsReceiver;

	private ExecutionControl executionController;

	private SlippageController slippageController;

	private volatile string executionStopReason;

	private bool controlStopRequested;

	private readonly List<IConnector> fastConnectors = new List<IConnector>();

	private readonly List<string> fastSymbols = new List<string>();

	private IConnector slowConnector;

	private IConnector signalConnector;

	private readonly ThreadSafeQueue<AlgoEvent> eventsQueue = new ThreadSafeQueue<AlgoEvent>();

	private readonly ObjectPool<AlgoTickEvent> ticksPool = new ObjectPool<AlgoTickEvent>(20480, threadSafe: true, () => new AlgoTickEvent());

	private bool gapBuyAllowed = true;

	private bool gapSellAllowed = true;

	public TradeOneLegMulti(Guid connectorId)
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
		algo = model.AlgoOneLegMulti;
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
		if (model.Started || stopOrders.Running || model.SlowProviders.Count < 1 || model.FastProviders.Count < 1)
		{
			return;
		}
		model.Started = true;
		model.FeederOk = true;
		Dictionary<int, ProviderModel> dictionary = new Dictionary<int, ProviderModel>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		dictionary[0] = model.SlowProviders[0];
		dictionary2[0] = algo.Digits;
		for (int i = 0; i < model.FastProviders.Count; i++)
		{
			dictionary[i + 1] = model.FastProviders[i];
			dictionary2[i + 1] = algo.Digits;
		}
		if (model.Providers.Count > 0)
		{
			dictionary2[10] = algo.Digits;
			dictionary[10] = model.Providers[0];
		}
		visual.Start(model, this, control, dictionary, dictionary2);
		diagnosticsSetters = AlgoOneLegMultiDiagnostics.Configure(algo.Digits, model.FastProviders.Count, model.Providers.Count > 0, model.AlgoOneLegMulti.SlotsCount, visual);
		liveChartSetters = null;
		if (control.ViewChart)
		{
			liveChartSetters = AlgoOneLegMultiDiagnostics.ConfigureCharts(algo.Digits, model.FastProviders, model.Providers, model.SlowProviders, visual);
		}
		if (control.ViewDebug)
		{
			AlgoOneLegMultiDiagnostics.ConfigureDebug(diagnosticsSetters, visual);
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
				AlgoOneLegMultiDiagnosticsSetters algoOneLegMultiDiagnosticsSetters = diagnosticsSetters.Clone();
				algoOneLegMultiDiagnosticsSetters.SetValues(data[i]);
				array[i] = algoOneLegMultiDiagnosticsSetters;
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
		if (data is AlgoOneLegMultiDiagnostics algoOneLegMultiDiagnostics)
		{
			VEncoder vEncoder = new VEncoder();
			algoOneLegMultiDiagnostics.Push(vEncoder);
			return vEncoder.ToArray();
		}
		return null;
	}

	public ITradeVisualizerDiagnosticsData GetDiagnosticsFromTrace(byte[] chunk)
	{
		AlgoOneLegMultiDiagnostics algoOneLegMultiDiagnostics = new AlgoOneLegMultiDiagnostics(model.FastProviders.Count, model.AlgoOneLegMulti.SlotsCount);
		VDecoder decoder = new VDecoder(chunk);
		if (!algoOneLegMultiDiagnostics.Pop(decoder))
		{
			return null;
		}
		return algoOneLegMultiDiagnostics;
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
				RegisterExecutionResult(tradeCommandClose.ResultOrder.CloseExecutionTimeMs, tradeCommandClose.ResultOrder.CloseSlippagePt);
				visual.Order(tradeCommandClose.ResultOrder);
				visual.LogInfo($"CLOSE OK [{tradeCommandClose.ResultOrder.SlotNo}]. Price {trade.FormatPrice(tradeCommandClose.ResultOrder.ClosePrice)}. Slippage={tradeCommandClose.ResultOrder.CloseSlippagePt} pt. Execution={tradeCommandClose.ResultOrder.CloseExecutionTimeMs} ms.{((tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs > 0) ? $" PendingExecution={tradeCommandClose.ResultOrder.ClosePendingExecutionTimeMs} ms." : "")}", command.Time);
			}
			else if (!string.IsNullOrEmpty(tradeCommandClose.ResultError))
			{
				visual.LogError($"CLOSE FAILED [{tradeCommandClose.CommandOrder.SlotNo}]. Error={tradeCommandClose.ResultError}.", command.Time);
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

	private void CloseAllBeforeControlStop(TradeProcessor trade, AlgoOneLegMultiDiagnostics data)
	{
		if (controlStopRequested)
		{
			return;
		}
		int num = 0;
		TradeProcessorSlot[] slots = trade.GetSlots();
		if (slots != null)
		{
			TradeProcessorSlot[] array = slots;
			for (int i = 0; i < array.Length; i++)
			{
				foreach (TradeOrderInformation value in array[i].Orders.Values)
				{
					trade.CloseOrder(new TradeCommandCloseRequest
					{
						Order = value,
						FastPrice = ((value.Side == OrderSide.Buy) ? data.FastBid[0] : data.FastAsk[0]),
						Reason = OrderReason.OpportunityClose,
						Fill = model.SlowProviders[0].Fill,
						CurrentTime = data.CurrentTime,
						ForceMarketOrder = true,
						QuoteId = null
					});
					num++;
				}
			}
		}
		if (num == 0 && trade.EmergencyClose() == 0)
		{
			controlStopRequested = true;
			if (!model.TabMode.IsBacktest())
			{
				((ITradeProcessorListener)this).RequestStop();
			}
			else
			{
				visual.GenerateStopEvent();
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private bool ProcessOpenConditions(AlgoTickEvent newTick, AlgoOneLegMultiDiagnostics data, TradeProcessor trade, TradeProcessorSlot slot, ICloudOneLegMultiStrategy strategy, SessionController sessionController)
	{
		if (executionStopReason != null || !executionController.CanOpen())
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		if (newTick != null && newTick.ConnectorNo >= 1 && newTick.ConnectorNo < 10 && sessionController.CanOpenOpportunities)
		{
			num = newTick.ConnectorNo - 1;
			bool allowLong = model.AllowOpenLong && gapBuyAllowed && model.SchedulerAllowToOpenNewPositions();
			bool allowShort = model.AllowOpenShort && gapSellAllowed && model.SchedulerAllowToOpenNewPositions();
			num2 = strategy.GetTradeDirection(slot.SlotNumber, num, data, allowLong, allowShort);
		}
		if (num2 == 0)
		{
			num2 = atc.SignalsControl.GetTradeDirection();
		}
		if (num2 > 0)
		{
			trade.OpenOrder(new TradeCommandOpenRequest
			{
				SlotNo = slot.SlotNumber,
				Reason = OrderReason.OpportunityOpen,
				Fill = model.SlowProviders[0].Fill,
				Side = OrderSide.Buy,
				FastPrice = data.FastAsk[num],
				Volume = data.NextVolume,
				CurrentTime = data.CurrentTime,
				ForceMarketOrder = false,
				QuoteId = newTick?.QuoteId
			});
			visual.LogInfo($"BUY {trade.Symbol} {data.NextVolume:G8} at {trade.FormatPrice(data.SlowAsk)} Gap={data.GapBuyPt[num]} pt.", data.CurrentTime);
			visual.TradeSignal(new TradeSignal
			{
				ConnectorNo = 0,
				Price = data.SlowAsk,
				Time = data.CurrentTime,
				Side = OrderSide.Buy
			});
			return true;
		}
		if (num2 < 0)
		{
			trade.OpenOrder(new TradeCommandOpenRequest
			{
				SlotNo = slot.SlotNumber,
				Reason = OrderReason.OpportunityOpen,
				Fill = model.SlowProviders[0].Fill,
				Side = OrderSide.Sell,
				FastPrice = data.FastBid[num],
				Volume = data.NextVolume,
				CurrentTime = data.CurrentTime,
				ForceMarketOrder = false,
				QuoteId = newTick?.QuoteId
			});
			visual.LogInfo($"SELL {trade.Symbol} {data.NextVolume:G8} at {trade.FormatPrice(data.SlowBid)} Gap={data.GapSellPt[num]} pt.", data.CurrentTime);
			visual.TradeSignal(new TradeSignal
			{
				ConnectorNo = 0,
				Price = data.SlowBid,
				Time = data.CurrentTime,
				Side = OrderSide.Sell
			});
			return true;
		}
		return false;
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
			atc.SignalsControl.Start();
			fastConnectors.Clear();
			fastSymbols.Clear();
			if (!model.TabMode.IsBacktest())
			{
				using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
				foreach (ProviderModel fastProvider in model.FastProviders)
				{
					fastProvider.Parent = model;
					IConnector connector = connectorStartScope.Open(fastProvider, _connectorId, visual.LogMessage);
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
					connector.Tick += FastConnector_Tick;
					connector.LoggedIn += FastConnector_LoggedIn;
					connectorStartScope.RememberEvents(connector, FastConnector_Tick, FastConnector_LoggedIn);
					fastConnectors.Add(connector);
					fastSymbols.Add(fastProvider.Symbol);
				}
				if (model.Providers.Count > 0)
				{
					signalConnector = connectorStartScope.Open(model.Providers[0], _connectorId, visual.LogMessage);
					if (signalConnector == null)
					{
						visual.LogError("Signal connector not found or not started", DateTime.UtcNow);
						((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
						{
							model.Started = false;
							model.FeederOk = false;
							State.TabsConfig.Save();
						}));
						return;
					}
					signalConnector.Tick += SignalConnector_Tick;
					signalConnector.LoggedIn += SignalConnector_LoggedIn;
					connectorStartScope.RememberEvents(signalConnector, SignalConnector_Tick, SignalConnector_LoggedIn);
				}
				else
				{
					signalConnector = null;
				}
				slowConnector = connectorStartScope.Open(model.SlowProviders[0], _connectorId, visual.LogMessage);
				if (slowConnector == null)
				{
					visual.LogError("Slow connector not found or not started", DateTime.UtcNow);
					((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
					{
						model.Started = false;
						model.FeederOk = false;
						State.TabsConfig.Save();
					}));
					return;
				}
				slowConnector.Tick += SlowConnector_Tick;
				slowConnector.LoggedIn += SlowConnector_LoggedIn;
				connectorStartScope.RememberEvents(slowConnector, SlowConnector_Tick, SlowConnector_LoggedIn);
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
					if (!slowConnector.IsLoggedIn())
					{
						flag = false;
					}
					if (signalConnector != null && !signalConnector.IsLoggedIn())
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
					OnFastConnectorsLogin(null);
					OnSlowConnectorLogin();
					OnSignalConnectorLogin();
				}
			}
			else
			{
				int num = 1;
				List<string> list = new List<string>(num);
				CollectionsMarshal.SetCount(list, num);
				CollectionsMarshal.AsSpan(list)[0] = model.SlowProviders[0].TicksPath;
				List<string> list2 = list;
				num = 1;
				List<int> list3 = new List<int>(num);
				CollectionsMarshal.SetCount(list3, num);
				CollectionsMarshal.AsSpan(list3)[0] = 0;
				List<int> list4 = list3;
				for (int num2 = 0; num2 < model.FastProviders.Count; num2++)
				{
					list2.Add(model.FastProviders[num2].TicksPath);
					list4.Add(num2 + 1);
				}
				if (model.Providers.Count > 0)
				{
					list2.Add(model.Providers[0].TicksPath);
					list4.Add(10);
				}
				List<AlgoEvent> list5 = TradeVisualizer.PlayTicks(list2, list4, model.AlgoControl);
				eventsQueue.Enqueue(list5.ToArray());
			}
			bool flag2 = false;
			TradeProcessor tradeProcessor = new TradeProcessor(this, model.Guid, model.AlgoOneLegMulti.SlotsCount, 0, slowConnector, model.SlowProviders[0], algo.Digits, algo.Point_, 0, model.TabMode.IsBacktest());
			executionController = new ExecutionControl(model.AlgoOneLegMulti.ExecutionControl, _connectorId);
			slippageController = new SlippageController(model.AlgoOneLegMulti.SlippageControl);
			executionStopReason = null;
			controlStopRequested = false;
			AlgoOneLegMultiDiagnostics algoOneLegMultiDiagnostics = new AlgoOneLegMultiDiagnostics(model.FastProviders.Count, model.AlgoOneLegMulti.SlotsCount);
			ICloudOneLegMultiStrategy cloudOneLegMultiStrategy = null;
			cloudOneLegMultiStrategy = new FactoryClient("Private7.1LegMulti", model).CreateStrategy((ICloudStrategyFactory x) => x.CreateOneLegMulti(model.FastProviders.Count, model.Providers.Count > 0, model), visual.LogError);
			DateTime dateTime = DateTime.MinValue;
			DateTime utcNow = DateTime.UtcNow;
			gapBuyAllowed = true;
			gapSellAllowed = true;
			SessionController sessionController = new SessionController(model.AlgoOneLegMulti.SessionControl);
			while (!threadStop.WaitOne(0))
			{
				AlgoEvent[] array = eventsQueue.Dequeue(100);
				eventsQueue.Processed(array.Length);
				if (cloudOneLegMultiStrategy == null)
				{
					continue;
				}
				if (array.Length == 0)
				{
					if ((DateTime.UtcNow - utcNow).TotalSeconds >= 1.0)
					{
						if (!model.TabMode.IsBacktest())
						{
							array = new AlgoEvent[1]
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
					algoOneLegMultiDiagnostics.QueueSize = array.Length;
				}
				AlgoEvent[] array2 = array;
				foreach (AlgoEvent algoEvent in array2)
				{
					AlgoTickEvent algoTickEvent = null;
					algoOneLegMultiDiagnostics.CurrentTime = DateTime.UtcNow;
					model.DashCurrentTime = algoOneLegMultiDiagnostics.CurrentTime;
					model.DashSchedulerAction = model.CurrentSchedulerAction;
					if (slowConnector != null && slowConnector.Equity.HasValue)
					{
						algoOneLegMultiDiagnostics.LiveEquity = (double)slowConnector.Equity.Value;
						model.DashLiveEquity = algoOneLegMultiDiagnostics.LiveEquity;
					}
					algoOneLegMultiDiagnostics.NextVolume = algo.Volume;
					if (algo.UseDynamicVolume)
					{
						algoOneLegMultiDiagnostics.NextVolume = algoOneLegMultiDiagnostics.LiveEquity / algo.DynamicVolumeEquityDivider;
						int num3 = (int)Math.Round(algoOneLegMultiDiagnostics.NextVolume / algo.VolumeStep, 0);
						algoOneLegMultiDiagnostics.NextVolume = algo.VolumeStep * (double)num3;
						if (algoOneLegMultiDiagnostics.NextVolume < algo.MinVolume)
						{
							algoOneLegMultiDiagnostics.NextVolume = algo.MinVolume;
						}
					}
					else
					{
						algoOneLegMultiDiagnostics.NextVolume = algo.Volume;
					}
					if (algoEvent is AlgoTickEvent algoTickEvent2)
					{
						if (!algoTickEvent2.Valid())
						{
							continue;
						}
						if (algoTickEvent2 is AlgoBacktestTickEvent algoBacktestTickEvent)
						{
							algoOneLegMultiDiagnostics.CurrentTime = algoBacktestTickEvent.Time;
							model.DashCurrentTime = algoOneLegMultiDiagnostics.CurrentTime;
							algoOneLegMultiDiagnostics.TicksDelayMs = algoBacktestTickEvent.TicksDelayMs;
							algoOneLegMultiDiagnostics.QueueSize = algoBacktestTickEvent.QueueSize;
						}
						else
						{
							algoOneLegMultiDiagnostics.TicksDelayMs = (DateTime.UtcNow - algoTickEvent2.CreationTime).TotalMilliseconds;
						}
						visual.Tick(algoTickEvent2.ConnectorNo, algoTickEvent2.Bid, algoTickEvent2.Ask, 0.0, 0.0, algoOneLegMultiDiagnostics.CurrentTime, algoOneLegMultiDiagnostics.TicksDelayMs, algoOneLegMultiDiagnostics.QueueSize);
						algoOneLegMultiDiagnostics.Type = DiagnosticsType.Tick;
						algoOneLegMultiDiagnostics.ConnectorNo = algoTickEvent2.ConnectorNo;
						if (algoTickEvent2.ConnectorNo == 0)
						{
							if (algoTickEvent2.Bid != algoOneLegMultiDiagnostics.SlowBid || algoTickEvent2.Ask != algoOneLegMultiDiagnostics.SlowAsk)
							{
								algoOneLegMultiDiagnostics.SlowBid = algoTickEvent2.Bid;
								algoOneLegMultiDiagnostics.SlowAsk = algoTickEvent2.Ask;
								algoOneLegMultiDiagnostics.SlowTime = algoOneLegMultiDiagnostics.CurrentTime;
								algoTickEvent = algoTickEvent2;
								tradeProcessor.Tick(algoTickEvent2.Bid, algoTickEvent2.Ask, algoOneLegMultiDiagnostics.CurrentTime);
							}
						}
						else if (algoTickEvent2.ConnectorNo < 10)
						{
							if (algoTickEvent2.Bid != algoOneLegMultiDiagnostics.FastBid[algoTickEvent2.ConnectorNo - 1] || algoTickEvent2.Ask != algoOneLegMultiDiagnostics.FastAsk[algoTickEvent2.ConnectorNo - 1])
							{
								algoOneLegMultiDiagnostics.FastBid[algoTickEvent2.ConnectorNo - 1] = algoTickEvent2.Bid;
								algoOneLegMultiDiagnostics.FastAsk[algoTickEvent2.ConnectorNo - 1] = algoTickEvent2.Ask;
								algoOneLegMultiDiagnostics.FastTime[algoTickEvent2.ConnectorNo - 1] = algoOneLegMultiDiagnostics.CurrentTime;
								if (fastConnectors.Count > 0)
								{
									algoOneLegMultiDiagnostics.FastPingMs[algoTickEvent2.ConnectorNo - 1] = fastConnectors[algoTickEvent2.ConnectorNo - 1]?.PingMs;
								}
								tradeProcessor.TickOnAnother(algoOneLegMultiDiagnostics.CurrentTime);
								algoTickEvent = algoTickEvent2;
							}
						}
						else if (algoTickEvent2.Bid != algoOneLegMultiDiagnostics.SignalBid || algoTickEvent2.Ask != algoOneLegMultiDiagnostics.SignalAsk)
						{
							algoOneLegMultiDiagnostics.SignalBid = algoTickEvent2.Bid;
							algoOneLegMultiDiagnostics.SignalAsk = algoTickEvent2.Ask;
							algoOneLegMultiDiagnostics.SlowTime = algoOneLegMultiDiagnostics.CurrentTime;
							algoTickEvent = algoTickEvent2;
							tradeProcessor.TickOnAnother(algoOneLegMultiDiagnostics.CurrentTime);
						}
						if (!flag2 && algoTickEvent != null)
						{
							flag2 = algoOneLegMultiDiagnostics.SlowBid > 0.0 && algoOneLegMultiDiagnostics.SlowAsk > 0.0;
							for (int num4 = 0; num4 < algoOneLegMultiDiagnostics.FastBid.Length; num4++)
							{
								if (algoOneLegMultiDiagnostics.FastBid[num4] == 0.0)
								{
									flag2 = false;
								}
								if (algoOneLegMultiDiagnostics.FastAsk[num4] == 0.0)
								{
									flag2 = false;
								}
							}
							if (model.Providers.Count > 0 && (algoOneLegMultiDiagnostics.SignalAsk == 0.0 || algoOneLegMultiDiagnostics.SignalBid == 0.0))
							{
								flag2 = false;
							}
						}
						if (flag2)
						{
							bool flag3 = (algoOneLegMultiDiagnostics.CurrentTime - algoOneLegMultiDiagnostics.SlowTime).TotalSeconds <= 15.0;
							if (flag3 != model.FeederOk)
							{
								model.FeederOk = flag3;
								if (!flag3)
								{
									algoTickEvent = null;
									if ((DateTime.UtcNow - dateTime).TotalSeconds >= 15.0)
									{
										dateTime = DateTime.UtcNow;
										if (model.TabMode.IsStandard())
										{
											OnSlowConnectorLogin();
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
						algoOneLegMultiDiagnostics.Type = DiagnosticsType.CommandCompleted;
						algoOneLegMultiDiagnostics.ConnectorNo = 0;
					}
					else if (algoEvent is AlgoHeartBeatEvent)
					{
						algoOneLegMultiDiagnostics.Type = DiagnosticsType.Heartbeat;
						algoOneLegMultiDiagnostics.ConnectorNo = 0;
					}
					if (!flag2)
					{
						continue;
					}
					if (algoTickEvent != null)
					{
						cloudOneLegMultiStrategy.NewTick(algoTickEvent.ConnectorNo, algoOneLegMultiDiagnostics);
						if (algoTickEvent.ConnectorNo >= 1 && (!gapBuyAllowed || !gapSellAllowed) && algoTickEvent.ConnectorNo < 10)
						{
							bool flag4 = true;
							bool flag5 = true;
							for (int num5 = 0; num5 < algoOneLegMultiDiagnostics.FastBid.Length; num5++)
							{
								if (algoOneLegMultiDiagnostics.GapBuyPt[num5] >= 0)
								{
									flag4 = false;
								}
								if (algoOneLegMultiDiagnostics.GapSellPt[num5] <= 0)
								{
									flag5 = false;
								}
							}
							if (!gapBuyAllowed && flag4)
							{
								gapBuyAllowed = true;
							}
							if (!gapSellAllowed && flag5)
							{
								gapSellAllowed = true;
							}
						}
					}
					TradeProcessorSlot[] slots = tradeProcessor.GetSlots();
					if (slots != null)
					{
						if (executionStopReason != null && sessionController.State != SessionState.EquityStop)
						{
							visual.LogInfo("[" + executionStopReason + "] Threshold reached. Closing all positions before stop.", algoOneLegMultiDiagnostics.CurrentTime);
							sessionController.SwitchToEquityStop();
						}
						if (sessionController.State == SessionState.EquityStop)
						{
							CloseAllBeforeControlStop(tradeProcessor, algoOneLegMultiDiagnostics);
							visual.Diagnostics(algoOneLegMultiDiagnostics.Clone());
							continue;
						}
						bool flag6 = false;
						int num6 = 0;
						if (sessionController.State == SessionState.Emergency && tradeProcessor.EmergencyClose() == 0 && sessionController.SecondsFromLastEmergency() >= 60)
						{
							sessionController.SwitchToTrading();
						}
						sessionController.Begin();
						if (sessionController.CanCheckEmergency(algoOneLegMultiDiagnostics.CurrentTime))
						{
							sessionController.ProcessEmergency(tradeProcessor.SlotsOrdersCount, tradeProcessor.LiveOrdersCount);
						}
						TradeProcessorSlot[] array3 = slots;
						foreach (TradeProcessorSlot tradeProcessorSlot in array3)
						{
							if (tradeProcessorSlot.Orders.Count == 0)
							{
								algoOneLegMultiDiagnostics.OrderVolume[tradeProcessorSlot.SlotNumber] = 0.0;
								algoOneLegMultiDiagnostics.OrderProfitPt[tradeProcessorSlot.SlotNumber] = 0;
								if (!flag6)
								{
									flag6 = ProcessOpenConditions(algoTickEvent, algoOneLegMultiDiagnostics, tradeProcessor, tradeProcessorSlot, cloudOneLegMultiStrategy, sessionController);
									if (flag6)
									{
										model.DashSignals++;
									}
								}
								continue;
							}
							int num8 = 0;
							double num9 = 0.0;
							double entryPrice = 0.0;
							foreach (TradeOrderInformation value in tradeProcessorSlot.Orders.Values)
							{
								num8 += value.ProfitPt;
								if (value.Side == OrderSide.Buy)
								{
									gapBuyAllowed = false;
									num9 += value.Volume;
									entryPrice = value.OpenPrice;
								}
								else
								{
									gapSellAllowed = false;
									num9 -= value.Volume;
									entryPrice = value.OpenPrice;
								}
							}
							algoOneLegMultiDiagnostics.OrderVolume[tradeProcessorSlot.SlotNumber] = num9;
							algoOneLegMultiDiagnostics.OrderProfitPt[tradeProcessorSlot.SlotNumber] = num8;
							num6 += num8;
							bool flag7 = false;
							if (algoTickEvent != null && cloudOneLegMultiStrategy.CheckCloseConditions(tradeProcessorSlot.SlotNumber, entryPrice, algoOneLegMultiDiagnostics))
							{
								flag7 = true;
							}
							if (!flag7)
							{
								flag7 = atc.SignalsControl.GetCloseSignal();
							}
							if (!flag7)
							{
								flag7 = model.CurrentSchedulerAction == TradeSchedulerAction.CloseAll;
							}
							if (!flag7)
							{
								continue;
							}
							foreach (TradeOrderInformation value2 in tradeProcessorSlot.Orders.Values)
							{
								TradeCommandClose tradeCommandClose = tradeProcessor.CloseOrder(new TradeCommandCloseRequest
								{
									Order = value2,
									FastPrice = ((value2.Side == OrderSide.Buy) ? algoOneLegMultiDiagnostics.FastBid[0] : algoOneLegMultiDiagnostics.FastAsk[0]),
									Reason = OrderReason.OpportunityClose,
									Fill = model.SlowProviders[0].Fill,
									CurrentTime = algoOneLegMultiDiagnostics.CurrentTime,
									ForceMarketOrder = false,
									QuoteId = null,
									GapPt = (int)Math.Round((value2.Side == OrderSide.Buy) ? ((double)algoOneLegMultiDiagnostics.GapSellPt[0]) : ((double)algoOneLegMultiDiagnostics.GapBuyPt[0]), 0)
								});
								visual.LogInfo($"CLOSE {((value2.Side == OrderSide.Buy) ? "BUY" : "SELL")} {tradeProcessor.Symbol} at {tradeProcessor.FormatPrice(tradeCommandClose.CommandPrice)}", algoOneLegMultiDiagnostics.CurrentTime);
								visual.TradeSignal(new TradeSignal
								{
									ConnectorNo = 0,
									Price = tradeCommandClose.CommandPrice,
									Time = algoOneLegMultiDiagnostics.CurrentTime,
									Side = ((value2.Side == OrderSide.Buy) ? OrderSide.Sell : OrderSide.Buy)
								});
							}
						}
						algoOneLegMultiDiagnostics.SessionProfitPt = (int)Math.Round(tradeProcessor.SessionProfitPt, 0);
						sessionController.ProcessDrawdown(sessionController.InitialBalancePt + (double)algoOneLegMultiDiagnostics.SessionProfitPt + (double)num6);
						algoOneLegMultiDiagnostics.InitialBalancePt = (int)sessionController.InitialBalancePt;
						algoOneLegMultiDiagnostics.CurrentEquityPt = algoOneLegMultiDiagnostics.InitialBalancePt + algoOneLegMultiDiagnostics.SessionProfitPt + num6;
						algoOneLegMultiDiagnostics.MaximumDrawdownPt = (int)sessionController.MaximumDrawdownPt;
						algoOneLegMultiDiagnostics.DrawdownThresholdPt = (int)sessionController.DrawdownEquityThresholdPt;
						if (sessionController.StateChanged)
						{
							if (sessionController.State == SessionState.DrawdownReached)
							{
								visual.LogError("Drawdown reached", algoOneLegMultiDiagnostics.CurrentTime);
							}
							if (sessionController.State == SessionState.Emergency)
							{
								visual.LogError("Emergency", algoOneLegMultiDiagnostics.CurrentTime);
							}
						}
						model.DashSessionProfitPt = algoOneLegMultiDiagnostics.SessionProfitPt + num6;
					}
					visual.Diagnostics(algoOneLegMultiDiagnostics.Clone());
				}
				if (model.TabMode.IsBacktest())
				{
					break;
				}
			}
			TradeProcessor.StopAll(new TradeProcessor[1] { tradeProcessor }, stopOrders, visual.LogError, visual.LogInfo);
			if (!model.TabMode.IsBacktest())
			{
				if (slowConnector != null)
				{
					slowConnector.Tick -= SlowConnector_Tick;
					slowConnector.LoggedIn -= SlowConnector_LoggedIn;
					ConnectorsFactory.Current.Release(slowConnector, model.SlowProviders[0].CacheKey, visual.LogMessage);
				}
				if (signalConnector != null)
				{
					signalConnector.Tick -= SignalConnector_Tick;
					signalConnector.LoggedIn -= SignalConnector_LoggedIn;
					ConnectorsFactory.Current.Release(signalConnector, model.Providers[0].CacheKey, visual.LogMessage);
				}
				for (int num10 = 0; num10 < fastConnectors.Count; num10++)
				{
					try
					{
						IConnector connector2 = fastConnectors[num10];
						connector2.Tick -= FastConnector_Tick;
						connector2.LoggedIn -= FastConnector_LoggedIn;
						ConnectorsFactory.Current.Release(connector2, model.FastProviders[num10].CacheKey, visual.LogMessage);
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
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			threadStopped.Set();
			stopOrders.Running = false;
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

	private void OnSlowConnectorLogin()
	{
		slowConnector.Subscribe(model.SlowProviders[0].Symbol, model.SlowProviders[0].GetSymbolId());
	}

	private void SlowConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSlowConnectorLogin();
	}

	private void OnSignalConnectorLogin()
	{
		signalConnector?.Subscribe(model.Providers[0].Symbol, model.Providers[0].GetSymbolId());
	}

	private void SignalConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSignalConnectorLogin();
	}

	private void FastConnector_Tick(object sender, TickEventArgs e)
	{
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector))
		{
			return;
		}
		int num = -1;
		for (int i = 0; i < fastConnectors.Count; i++)
		{
			if (fastSymbols[i] == e.Symbol && fastConnectors[i] == connector)
			{
				num = i;
				break;
			}
		}
		if (num >= 0)
		{
			double bid = Math.Round((double)e.Bid, algo.Digits);
			double ask = Math.Round((double)e.Ask, algo.Digits);
			AlgoTickEvent algoTickEvent = ticksPool.Get();
			algoTickEvent.Initialize(num + 1, bid, ask, connector.CurrentTime());
			eventsQueue.Enqueue(algoTickEvent);
		}
	}

	private void SignalConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Bid > 0m && e.Ask > 0m && e.Symbol == model.Providers[0].Symbol)
		{
			double bid = Math.Round((double)e.Bid, algo.Digits);
			double ask = Math.Round((double)e.Ask, algo.Digits);
			AlgoTickEvent algoTickEvent = ticksPool.Get();
			algoTickEvent.Initialize(10, bid, ask, e.QuoteId);
			eventsQueue.Enqueue(algoTickEvent);
		}
	}

	private void SlowConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Bid > 0m && e.Ask > 0m && e.Symbol == model.SlowProviders[0].Symbol)
		{
			double bid = Math.Round((double)e.Bid, algo.Digits);
			double ask = Math.Round((double)e.Ask, algo.Digits);
			AlgoTickEvent algoTickEvent = ticksPool.Get();
			algoTickEvent.Initialize(0, bid, ask, e.QuoteId);
			eventsQueue.Enqueue(algoTickEvent);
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
		ProviderEditDialog.AddProvider(model, model.FastProviders, "fast", 5, showInternalProviders: true, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddSignalProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.Providers, "signal", 1, showInternalProviders: true, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: false);
	}

	private void BuAddSlowProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.SlowProviders, "slow", 1, showInternalProviders: false, model.TabMode.IsBacktest() ? ProviderMode.TicksFile : ProviderMode.Connector, isSlowProvider: true);
	}
}
