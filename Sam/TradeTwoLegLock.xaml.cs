using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Serialization;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.WPF.Charts.Markets;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Logging;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Tabs.TradeTabs.Controllers;

namespace Sam;

public partial class TradeTwoLegLock : UserControl, ITradeTabInterface, IComponentConnector
{
	public enum TwoLegSimpleHedgeMode
	{
		WaitHedge,
		WaitUnlockSignal,
		WaitUnlockSlMode,
		WaitLock
	}

	public enum LockStateConnector
	{
		Slow,
		Slow2
	}

	public class LockStateStorageModel
	{
		public List<string> SlowIds { get; set; } = new List<string>();

		public List<string> Slow2Ids { get; set; } = new List<string>();

		public decimal SlowClosePrice { get; set; }

		public decimal SlowClosePrice2 { get; set; }
	}

	public class LockState
	{
		private readonly string storagePath;

		private List<string> slowIds = new List<string>();

		private List<string> slow2Ids = new List<string>();

		public TwoLegSimpleHedgeMode mode;

		public DateTime slModeStart;

		public decimal slowClosePrice;

		public decimal slowClosePrice2;

		public decimal? trailSl;

		public DateTime lockBeginTime;

		public OrdersStatistic slowStat;

		public OrdersStatistic slowStat2;

		public bool slModeSignalBuy;

		public int Number;

		private readonly object sync = new object();

		public bool Contains(LockStateConnector lsConnector, string id)
		{
			if (lsConnector != LockStateConnector.Slow)
			{
				return slow2Ids.Contains(id);
			}
			return slowIds.Contains(id);
		}

		public IEnumerable<string> GetIds(LockStateConnector connector)
		{
			if (connector != LockStateConnector.Slow)
			{
				return slow2Ids;
			}
			return slowIds;
		}

		public void Set(List<string> slowIds, List<string> slow2Ids)
		{
			this.slowIds = slowIds;
			this.slow2Ids = slow2Ids;
		}

		public void AfterOpen(LockStateConnector lsConnector, string id)
		{
			lock (sync)
			{
				if (lsConnector == LockStateConnector.Slow)
				{
					slowIds.Add(id);
				}
				else
				{
					slow2Ids.Add(id);
				}
				Save();
			}
		}

		public void AfterClose()
		{
			lock (sync)
			{
				Save();
			}
		}

		public LockState(int number, TabModel model)
		{
			Number = number;
			storagePath = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".storage");
			try
			{
				Directory.CreateDirectory(storagePath);
			}
			catch
			{
			}
			storagePath = Path.Combine(storagePath, model.Guid + "_" + Number + ".xml");
			try
			{
				using FileStream stream = new FileStream(storagePath, FileMode.Open);
				if (new XmlSerializer(typeof(LockStateStorageModel)).Deserialize(stream) is LockStateStorageModel lockStateStorageModel)
				{
					if (lockStateStorageModel.SlowIds != null)
					{
						slowIds = lockStateStorageModel.SlowIds.ToList();
					}
					if (lockStateStorageModel.Slow2Ids != null)
					{
						slow2Ids = lockStateStorageModel.Slow2Ids.ToList();
					}
					slowClosePrice = lockStateStorageModel.SlowClosePrice;
					slowClosePrice2 = lockStateStorageModel.SlowClosePrice2;
				}
			}
			catch
			{
			}
		}

		private void Save()
		{
			try
			{
				using FileStream stream = new FileStream(storagePath, FileMode.Create);
				XmlSerializer xmlSerializer = new XmlSerializer(typeof(LockStateStorageModel));
				LockStateStorageModel o = new LockStateStorageModel
				{
					SlowIds = slowIds.ToList(),
					Slow2Ids = slow2Ids.ToList(),
					SlowClosePrice = slowClosePrice,
					SlowClosePrice2 = slowClosePrice2
				};
				xmlSerializer.Serialize(stream, o);
			}
			catch
			{
			}
		}
	}

	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private ManualResetEvent threadStop;

	private ManualResetEvent threadStopped;

	private ITradeTabEventsReceiver eventsReceiver;

	private ExecutionControl executionControl;

	private IConnector fastConnector;

	private IConnector slowConnector;

	private IConnector slowConnector2;

	private string swDebugPath;

	private string swQuotesPath;

	private FileStream fsData;

	private DoubleTimeValue[] chartValues;

	private ChartGroup.InternalChart chartPrice;

	private ChartGroup.InternalChart chartGap;

	private int chartFastBidFlow;

	private int chartSlowBidFlow;

	private int chartFastAskFlow;

	private int chartSlowAskFlow;

	private int chartGapBuyFlow;

	private int chartGapSellFlow;

	private LockState unlocked;

	private FillPolicy slowConnectorFill;

	private decimal closeSlippagePt;

	private readonly SignalsControl signalsControl = new SignalsControl();

	public TradeTwoLegLock(Guid connectorId)
	{
		_connectorId = connectorId;
		InitializeComponent();
	}

	private void BuClone_Click(object sender, RoutedEventArgs e)
	{
		eventsReceiver.OnTradeTabEvent(new TradeTabCloneEvent(model));
	}

	public void InitializeTab(ITradeTabEventsReceiver eventsReceiver)
	{
		this.eventsReceiver = eventsReceiver;
		model = DataContext as TabModel;
		fast.InitializeProviderControl(model.Fast, showInternalProviders: true);
		slow1.InitializeProviderControl(model.Slow, showInternalProviders: false);
		slow2.InitializeProviderControl(model.Slow2, showInternalProviders: false);
		model.LogError = LogError;
		model.LogInfo = LogInfo;
		model.LogWarning = LogWarning;
		model.LogClear = LogClear;
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
		fast.RestoreNullCombo(cm);
		slow1.RestoreNullCombo(cm);
		slow2.RestoreNullCombo(cm);
	}

	private void LogMessage(object sender, LogEventArgs e)
	{
		if (e.EventType == LogEventType.Info)
		{
			LogInfo(e.Message, e.TimeUtc);
		}
		else if (e.EventType == LogEventType.Warning)
		{
			LogWarning(e.Message, e.TimeUtc);
		}
		else
		{
			LogError(e.Message, e.TimeUtc);
		}
	}

	private void LogInfo(string message, DateTime timeUtc)
	{
		Log(message, Colors.White, Color.FromRgb(0, 35, 68), timeUtc);
	}

	private void LogError(string message, DateTime timeUtc)
	{
		Log(message, Color.FromRgb(243, 86, 81), Color.FromRgb(243, 86, 81), timeUtc);
	}

	private void LogWarning(string message, DateTime timeUtc)
	{
		Log(message, Colors.LightBlue, Colors.Blue, timeUtc);
	}

	private void LogClear()
	{
		logBlock.Text = "";
	}

	private void Log(string _message, Color color, Color dashboardColor, DateTime timeUtc)
	{
		string message = timeUtc.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "> " + _message + "\r\n";
		RobotLog.Information(model.Title, _message);
		SafeInvoke(() =>
		{
			model.LastLog = _message;
			model.LastLogBrush = new SolidColorBrush(dashboardColor);
			Run run = new Run(message)
			{
				Tag = DateTime.UtcNow,
				Foreground = new SolidColorBrush(color)
			};
			try
			{
				while (logBlock.Inlines.Count > 250)
				{
					logBlock.Inlines.Remove(logBlock.Inlines.LastInline);
				}
			}
			catch
			{
			}
			if (logBlock.Inlines.Count == 0)
			{
				logBlock.Inlines.Add(run);
			}
			else
			{
				logBlock.Inlines.InsertBefore(logBlock.Inlines.FirstInline, run);
			}
		});
	}

	public void SafeInvoke(Action action)
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			if (!State.Closing)
			{
				action();
			}
		}), Array.Empty<object>());
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		Start();
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		stopOrders.CloseRequested = true;
		Stop(wait: false);
	}

	public void Start()
	{
		if (!stopOrders.Running && !model.Started)
		{
			model.Started = true;
			model.FeederOk = false;
			LogClear();
			LogInfo(model.Title + " started", DateTime.UtcNow);
			ClearChart();
			threadStop = new ManualResetEvent(initialState: false);
			threadStopped = new ManualResetEvent(initialState: false);
			stopOrders.Begin();
			new Thread(ThreadProc).Start();
			State.TabsConfig.Save();
		}
	}

	public void Stop(bool wait)
	{
		if (!model.Started)
		{
			return;
		}
		threadStop.Set();
		if (wait || !stopOrders.CloseRequested || State.Closing)
		{
			if (wait || stopOrders.CloseRequested)
			{
				stopOrders.WaitForStop(threadStopped);
				threadStop.Dispose();
				threadStopped.Dispose();
			}
			model.Started = false;
			model.FeederOk = false;
			State.TabsConfig.Save();
		}
	}

	public void ClearChart()
	{
		chartGroup.Clear();
		chartGroup.Settings.FirstShowMaximumBars = 150;
		chartGroup.Settings.ShowLegend = false;
		chartGroup.Settings.ShiftOnUpdate = true;
		chartGroup.Settings.ScaleDateFormat2 = "HH:mm:ss.ffffff";
		chartGroup.Settings.Foreground = Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue);
		chartGroup.Settings.Background = Color.FromRgb(0, 35, 68);
		chartGroup.Settings.NavigatorBackground = Color.FromRgb(0, 109, 197);
		chartGroup.Settings.NavigatorThumb = Color.FromRgb(32, 141, 229);
		chartGroup.Settings.TransparentPanel = Color.FromRgb(0, 35, 68);
		chartGroup.Settings.ChartBackground = Color.FromRgb(82, 187, 234);
		chartGroup.Settings.GridPen = Color.FromArgb(50, 0, 35, 68);
		chartGroup.Settings.MaximumItems = 10000;
		chartGroup.Settings.MaximumVisibleItems = 1000;
		chartValues = new DoubleTimeValue[1];
		if (model.AllowView)
		{
			chartPrice = chartGroup.CreateChart("Price", autoscale: true, 1.0, model.Digits);
			chartFastBidFlow = chartPrice.AddDoubleTimeFlow("FastBid", TimeFrame.Tick, Color.FromRgb(191, 215, 48), 2, fill: false);
			chartSlowBidFlow = chartPrice.AddDoubleTimeFlow("SlowBid", TimeFrame.Tick, Color.FromArgb(100, 191, 215, 48), 2, fill: false);
			chartFastAskFlow = chartPrice.AddDoubleTimeFlow("FastAsk", TimeFrame.Tick, Color.FromRgb(212, 102, 0), 2, fill: false);
			chartSlowAskFlow = chartPrice.AddDoubleTimeFlow("SlowAsk", TimeFrame.Tick, Color.FromArgb(100, 212, 215, 48), 2, fill: false);
			chartGap = chartGroup.CreateChart("Gap", autoscale: true, 1.0, model.Digits);
			chartGapBuyFlow = chartGap.AddDoubleTimeFlow("GapBuy", TimeFrame.Tick, Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue), 2, fill: false);
			chartGapSellFlow = chartGap.AddDoubleTimeFlow("GapSell", TimeFrame.Tick, Color.FromArgb(100, byte.MaxValue, byte.MaxValue, byte.MaxValue), 2, fill: false);
		}
	}

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			signalsControl.Start();
			bool flag = true;
			model.Fast.Parent = model;
			model.Slow.Parent = model;
			model.Slow2.Parent = model;
			model.Fast.InitView();
			model.Slow.InitView();
			model.Slow2.InitView();
			model.GapBuy = 0m;
			model.GapSell = 0m;
			model.GapBuy2 = 0m;
			model.GapSell2 = 0m;
			executionControl = new ExecutionControl(model.ExecutionControlEnabled, model.ExecutionThresholdMs, model.MaxExecutionsCountAboveThreshold, model.MaxConsecutiveExecutionsCountAboveThreshold, _connectorId);
			executionControl.Blocked += (object? sender, EventArgs args) =>
			{
				LogInfo("Stop trading due to slow execution.", DateTime.UtcNow);
			};
			executionControl.ExternalBlocked += (object? sender, EventArgs args) =>
			{
				LogError("Trading disabled due to slow execution.", DateTime.UtcNow);
			};
			executionControl.ExternalUnblocked += (object? sender, EventArgs args) =>
			{
				LogInfo("Trading enabled due to fast execution.", DateTime.UtcNow);
			};
			using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
			if (model.ExecutionControlExternal)
			{
				executionControl.StartExternalProvider(model.ExecutionControlExternalProvider, LogMessage, model.ExecutionControlExternalSymbol, model.ExecutionControlExternalLot, model.ExecutionControlExternalPeriod);
			}
			fastConnector = connectorStartScope.Open(model.Fast, _connectorId, LogMessage);
			slowConnector = connectorStartScope.Open(model.Slow, _connectorId, LogMessage);
			slowConnector2 = connectorStartScope.Open(model.Slow2, _connectorId, LogMessage);
			if (fastConnector == null || slowConnector == null || slowConnector2 == null)
			{
				model.LogError("One or more connectors not found or not started", DateTime.UtcNow);
				executionControl.StopExternalProvider(_connectorId);
				return;
			}
			fastConnector.Tick += FastConnector_Tick;
			slowConnector.Tick += SlowConnector_Tick;
			slowConnector2.Tick += SlowConnector2_Tick;
			fastConnector.LoggedIn += FastConnector_LoggedIn;
			slowConnector.LoggedIn += SlowConnector_LoggedIn;
			slowConnector2.LoggedIn += SlowConnector2_LoggedIn;
			connectorStartScope.RememberEvents(fastConnector, FastConnector_Tick, FastConnector_LoggedIn);
			connectorStartScope.RememberEvents(slowConnector, SlowConnector_Tick, SlowConnector_LoggedIn);
			connectorStartScope.RememberEvents(slowConnector2, SlowConnector2_Tick, SlowConnector2_LoggedIn);
			connectorStartScope.Commit();
			model.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
			while (!threadStop.WaitOne(100))
			{
				if (fastConnector.IsLoggedIn() && slowConnector.IsLoggedIn() && slowConnector2.IsLoggedIn())
				{
					model.LogInfo(model.Title + " logged in OK.", DateTime.UtcNow);
					break;
				}
			}
			if (!threadStop.WaitOne(0))
			{
				if (fastConnector.IsLoggedIn())
				{
					OnFastLogin();
				}
				if (slowConnector.IsLoggedIn())
				{
					OnSlowLogin();
				}
				if (slowConnector2.IsLoggedIn())
				{
					OnSlowLogin2();
				}
			}
			if (model.Log)
			{
				string text = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
				string pathLogs = Global.PathLogs;
				pathLogs = Path.Combine(pathLogs, model.StrategyTitleToPath());
				try
				{
					Directory.CreateDirectory(pathLogs);
				}
				catch
				{
				}
				swDebugPath = Path.Combine(pathLogs, "db_" + text + ".log");
				swQuotesPath = Path.Combine(pathLogs, "qu_" + text + ".log");
				File.AppendAllText(swDebugPath, "GapBuy;GapSell;AvBid;AvAsk;Spread;SpreadK;MinLev;MinLevClose;FixTp;FixSl;FastSpread;dTFast;tpsFast;dTSlow;tpsSlow;dtSlow2;tpsSlow2;\r\n");
				File.AppendAllText(swQuotesPath, "LocalTime;FastTime;FastBid;FastAsk;SlowBid;SlowAsk;GapLong;GapShort;dTFast;tpsFast;dTSlow;tpsSlow;dtSlow2;tpsSlow2;\r\n");
			}
			else
			{
				swDebugPath = null;
				swQuotesPath = null;
			}
			if (model.SaveTicks)
			{
				string text2 = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
				string path = Path.GetDirectoryName(AppContext.BaseDirectory) + "\\.data";
				path = Path.Combine(path, model.StrategyTitleToPath());
				try
				{
					Directory.CreateDirectory(path);
				}
				catch
				{
				}
				fsData = new FileStream(path + "\\" + text2 + ".2legl", FileMode.Create);
			}
			FactoryClient factoryClient = new FactoryClient("Private7.2LegLock", model);
			ICloudTwoLegLockStrategy strategy = factoryClient.CreateStrategy((ICloudStrategyFactory x) => x.CreateTwoLegLock(new TradeModelBase()), model.LogError);
			unlocked = null;
			LockState[] lockStates = new LockState[model.Open.LocksCount];
			for (int num = 0; num < lockStates.Length; num++)
			{
				lockStates[num] = new LockState(num, model)
				{
					lockBeginTime = DateTime.UtcNow
				};
			}
			while (!threadStop.WaitOne(model.SleepMs))
			{
				executionControl.ProcessExternalProvider(slowConnectorFill, threadStop);
				decimal num2 = (decimal)(DateTime.UtcNow - model.Fast.Time).TotalMilliseconds;
				decimal num3 = (decimal)(DateTime.UtcNow - model.Slow.Time).TotalMilliseconds;
				decimal num4 = (decimal)(DateTime.UtcNow - model.Slow2.Time).TotalMilliseconds;
				model.FeederOk = fastConnector.IsLoggedIn() && num2 < 200000m && slowConnector.IsLoggedIn() && num3 < 200000m && slowConnector2.IsLoggedIn() && num4 < 200000m;
				decimal fastAsk = model.Fast.Ask;
				decimal fastBid = model.Fast.Bid;
				decimal slowBid = model.Slow.Bid;
				decimal slowAsk = model.Slow.Ask;
				decimal slowBid2 = model.Slow2.Bid;
				decimal slowAsk2 = model.Slow2.Ask;
				if (strategy == null || !strategy.Tick(model.FeederOk, fastBid, fastAsk, slowBid, slowAsk, slowBid2, slowAsk2, slowConnector.Equity, slowConnector2.Equity))
				{
					continue;
				}
				model.Fast.CalculateViewSpread(model.Point);
				model.Slow.CalculateViewSpread(model.Point);
				model.Slow2.CalculateViewSpread(model.Point);
				model.GapSell = strategy.GapSell;
				model.GapBuy = strategy.GapBuy;
				model.GapSell2 = strategy.GapSell2;
				model.GapBuy2 = strategy.GapBuy2;
				if (model.AllowView)
				{
					SafeInvoke(() =>
					{
						DateTime utcNow2 = DateTime.UtcNow;
						chartValues[0] = new DoubleTimeValue((double)fastBid, utcNow2);
						chartPrice.AddDoubleTimeValuesTo(chartFastBidFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)slowBid, utcNow2);
						chartPrice.AddDoubleTimeValuesTo(chartSlowBidFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)fastAsk, utcNow2);
						chartPrice.AddDoubleTimeValuesTo(chartFastAskFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)slowAsk, utcNow2);
						chartPrice.AddDoubleTimeValuesTo(chartSlowAskFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)strategy.GapBuy, utcNow2);
						chartGap.AddDoubleTimeValuesTo(chartGapBuyFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)strategy.GapSell, utcNow2);
						chartGap.AddDoubleTimeValuesTo(chartGapSellFlow, chartValues);
					});
				}
				if (fsData != null)
				{
					DateTime utcNow = DateTime.UtcNow;
					SaveData(BitConverter.GetBytes((double)fastBid));
					SaveData(BitConverter.GetBytes((double)fastAsk));
					SaveData(BitConverter.GetBytes((double)slowBid));
					SaveData(BitConverter.GetBytes((double)slowAsk));
					SaveData(BitConverter.GetBytes((double)strategy.GapBuy));
					SaveData(BitConverter.GetBytes((double)strategy.GapSell));
					SaveData(BitConverter.GetBytes(utcNow.Ticks));
				}
				if (swQuotesPath != null)
				{
					File.AppendAllText(swQuotesPath, DateTime.UtcNow.ToString("HH:mm:ss.ffffff") + ";" + model.Fast.Time.ToString("HH:mm:ss.ffffff") + ";" + model.FormatPrice(fastBid) + ";" + model.FormatPrice(fastAsk) + ";" + model.FormatPrice(slowBid) + ";" + model.FormatPrice(slowAsk) + ";" + ToStr2(strategy.GapBuy) + ";" + ToStr2(strategy.GapSell) + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";" + model.Slow2.TpsCalculator.ToDebugString() + ";" + model.Slow2.TpsCalculator.ToDebugString() + ";\r\n");
				}
				List<OrderInformation> orders = slowConnector.GetOrders(model.Slow.Symbol, model.Magic, 1);
				List<OrderInformation> orders2 = slowConnector2.GetOrders(model.Slow2.Symbol, model.Magic, 2);
				decimal volume = 0m;
				decimal volume2 = 0m;
				int i;
				for (i = 0; i < lockStates.Length; i++)
				{
					List<OrderInformation> list = orders.Where((OrderInformation x) => lockStates[i].Contains(LockStateConnector.Slow, x.Id)).ToList();
					List<OrderInformation> list2 = orders2.Where((OrderInformation x) => lockStates[i].Contains(LockStateConnector.Slow2, x.Id)).ToList();
					lockStates[i].slowStat = new OrdersStatistic(list, slowBid, slowAsk);
					lockStates[i].slowStat2 = new OrdersStatistic(list2, slowBid2, slowAsk2);
					volume += lockStates[i].slowStat.Volume;
					volume2 += lockStates[i].slowStat2.Volume;
					lockStates[i].Set(list.Select((OrderInformation x) => x.Id).ToList(), list2.Select((OrderInformation x) => x.Id).ToList());
				}
				model.Fast.Volume = 0m;
				model.Slow.Volume = volume;
				model.Slow2.Volume = volume2;
				model.Fast.Balance = fastConnector.Equity;
				model.Slow.Balance = slowConnector.Equity;
				model.Slow2.Balance = slowConnector2.Equity;
				model.Fast.PingMs = fastConnector.PingMs;
				model.Slow.PingMs = slowConnector.PingMs;
				model.Slow2.PingMs = slowConnector2.PingMs;
				model.DashCurrentTime = DateTime.UtcNow;
				model.DashSchedulerAction = model.CurrentSchedulerAction;
				double? num5 = null;
				if (slowConnector != null && slowConnector.Equity.HasValue)
				{
					num5 = (double)slowConnector.Equity.Value;
				}
				if (slowConnector2 != null && slowConnector2.Equity.HasValue)
				{
					num5 = (num5.HasValue ? (num5 + (double)slowConnector2.Equity.Value) : new double?((double)slowConnector2.Equity.Value));
				}
				model.DashLiveEquity = num5;
				if (strategy.StopEquity)
				{
					if (flag)
					{
						model.LogError("Equity drawdown reached. Trading stopped.", DateTime.UtcNow);
					}
					flag = false;
				}
				LockState[] array = lockStates;
				foreach (LockState ls in array)
				{
					if (ls.mode == TwoLegSimpleHedgeMode.WaitHedge)
					{
						ProcessHedgeMode(ls, slowBid, slowAsk, slowBid2, slowAsk2);
					}
					else if (ls.mode == TwoLegSimpleHedgeMode.WaitUnlockSignal)
					{
						if ((unlocked != null && unlocked != ls) || GoToLockMode(ls))
						{
							continue;
						}
						unlocked = null;
						int tradeDirection = signalsControl.GetTradeDirection();
						if (tradeDirection == 0 && (!OpenOrderSettingsModelBase.IsInStartEndSpan(DateTime.UtcNow, strategy.StartTime, strategy.EndTime) || !model.Fast.TpsCalculator.IsAbove(model.Open.MinimumTPS) || !executionControl.CanOpen()))
						{
							continue;
						}
						int num7 = ((tradeDirection != 0) ? tradeDirection : strategy.GetTradeDirection(ls.slowStat.OrderSell, ls.slowStat2.OrderSell, ls.slowStat.OrderBuy, ls.slowStat2.OrderBuy, model.AllowOpenLong, model.AllowOpenShort));
						if (num7 > 0)
						{
							if (!CanClose(slowConnector, ls.slowStat.OrderSell, ls.slowStat.SellProfit) && !CanClose(slowConnector2, ls.slowStat2.OrderSell, ls.slowStat2.SellProfit))
							{
								continue;
							}
							model.DashSignals++;
							unlocked = ls;
							if (model.Open.StopMode)
							{
								ls.slModeSignalBuy = true;
								ls.slModeStart = DateTime.UtcNow;
								ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSlMode;
							}
							MyParallel.Invoke(() =>
							{
								if (ls.slowStat.OrderSell != null && model.Open.LockType != LockType.Buy)
								{
									ls.slowClosePrice = Close(ls, slowConnector, slowConnectorFill, ls.slowStat.OrderSell, slowAsk, strategy.GapBuy, "unlock close sell[BUY]", canUseSLMode: true);
								}
							}, () =>
							{
								if (ls.slowStat2.OrderSell != null && model.Open.LockType != LockType.Sell)
								{
									ls.slowClosePrice2 = Close(ls, slowConnector2, slowConnectorFill, ls.slowStat2.OrderSell, slowAsk2, strategy.GapBuy2, "unlock close sell[BUY]", canUseSLMode: true);
								}
							});
							ls.AfterClose();
						}
						else
						{
							if (num7 >= 0 || (!CanClose(slowConnector, ls.slowStat.OrderBuy, ls.slowStat.BuyProfit) && !CanClose(slowConnector2, ls.slowStat2.OrderBuy, ls.slowStat2.BuyProfit)))
							{
								continue;
							}
							model.DashSignals++;
							unlocked = ls;
							if (model.Open.StopMode)
							{
								ls.slModeSignalBuy = false;
								ls.slModeStart = DateTime.UtcNow;
								ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSlMode;
							}
							MyParallel.Invoke(() =>
							{
								if (ls.slowStat.OrderBuy != null && model.Open.LockType != LockType.Sell)
								{
									ls.slowClosePrice = Close(ls, slowConnector, slowConnectorFill, ls.slowStat.OrderBuy, slowBid, strategy.GapSell, "unlock close buy[SELL]", canUseSLMode: true);
								}
							}, () =>
							{
								if (ls.slowStat2.OrderBuy != null && model.Open.LockType != LockType.Buy)
								{
									ls.slowClosePrice2 = Close(ls, slowConnector2, slowConnectorFill, ls.slowStat2.OrderBuy, slowBid2, strategy.GapSell2, "unlock close buy[SELL]", canUseSLMode: true);
								}
							});
							ls.AfterClose();
						}
					}
					else if (ls.mode == TwoLegSimpleHedgeMode.WaitUnlockSlMode)
					{
						if (GoToLockMode(ls))
						{
							continue;
						}
						bool flag2 = false;
						if (model.Open.LockType == LockType.Full)
						{
							flag2 = ls.slowStat.OrdersCount == 2 && ls.slowStat2.OrdersCount == 2;
						}
						else if (model.Open.LockType == LockType.Buy)
						{
							flag2 = ls.slowStat.BuysCount == 1 && ls.slowStat2.SellsCount == 1;
						}
						else if (model.Open.LockType == LockType.Sell)
						{
							flag2 = ls.slowStat.SellsCount == 1 && ls.slowStat2.BuysCount == 1;
						}
						if (!flag2)
						{
							if (ls.slModeSignalBuy)
							{
								MyParallel.Invoke(() =>
								{
									if (ls.slowStat.OrderSell != null && model.Open.LockType != LockType.Buy)
									{
										ls.slowClosePrice = Close(ls, slowConnector, slowConnectorFill, ls.slowStat.OrderSell, slowAsk, strategy.GapBuy, "unlock close sell[BUY]", canUseSLMode: false);
									}
								}, () =>
								{
									if (ls.slowStat2.OrderSell != null && model.Open.LockType != LockType.Sell)
									{
										ls.slowClosePrice2 = Close(ls, slowConnector2, slowConnectorFill, ls.slowStat2.OrderSell, slowAsk2, strategy.GapBuy2, "unlock close sell[BUY]", canUseSLMode: false);
									}
								});
								ls.AfterClose();
								continue;
							}
							MyParallel.Invoke(() =>
							{
								if (ls.slowStat.OrderBuy != null && model.Open.LockType != LockType.Sell)
								{
									ls.slowClosePrice = Close(ls, slowConnector, slowConnectorFill, ls.slowStat.OrderBuy, slowBid, strategy.GapSell, "unlock close buy[SELL]", canUseSLMode: false);
								}
							}, () =>
							{
								if (ls.slowStat2.OrderBuy != null && model.Open.LockType != LockType.Buy)
								{
									ls.slowClosePrice2 = Close(ls, slowConnector2, slowConnectorFill, ls.slowStat2.OrderBuy, slowBid2, strategy.GapSell2, "unlock close buy[SELL]", canUseSLMode: false);
								}
							});
							ls.AfterClose();
						}
						else
						{
							if ((DateTime.UtcNow - ls.slModeStart).TotalMilliseconds <= (double)model.Open.StopModeMs)
							{
								continue;
							}
							bool flag3 = false;
							if (ls.slowStat2.OrderBuy != null && ls.slowStat2.OrderBuy.StopLoss > 0m)
							{
								flag3 = true;
							}
							if (ls.slowStat2.OrderSell != null && ls.slowStat2.OrderSell.StopLoss > 0m)
							{
								flag3 = true;
							}
							if (ls.slowStat.OrderBuy != null && ls.slowStat.OrderBuy.StopLoss > 0m)
							{
								flag3 = true;
							}
							if (ls.slowStat.OrderSell != null && ls.slowStat.OrderSell.StopLoss > 0m)
							{
								flag3 = true;
							}
							if (!flag3)
							{
								ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
								continue;
							}
							MyParallel.Invoke(() =>
							{
								if (ls.slowStat.OrderBuy != null)
								{
									RemoveSL(slowConnector, slowConnectorFill, threadStop, ls.slowStat.OrderBuy);
								}
							}, () =>
							{
								if (ls.slowStat2.OrderBuy != null)
								{
									RemoveSL(slowConnector2, slowConnectorFill, threadStop, ls.slowStat2.OrderBuy);
								}
							}, () =>
							{
								if (ls.slowStat.OrderSell != null)
								{
									RemoveSL(slowConnector, slowConnectorFill, threadStop, ls.slowStat.OrderSell);
								}
							}, () =>
							{
								if (ls.slowStat2.OrderSell != null)
								{
									RemoveSL(slowConnector2, slowConnectorFill, threadStop, ls.slowStat2.OrderSell);
								}
							});
						}
					}
					else
					{
						if (ls.mode != TwoLegSimpleHedgeMode.WaitLock)
						{
							continue;
						}
						bool closeSignal = signalsControl.GetCloseSignal();
						int num8 = ls.slowStat.SellsCount + ls.slowStat2.SellsCount;
						if (closeSignal || strategy.CheckCloseConditions(num8, ls.lockBeginTime, ls.slowClosePrice, ls.slowClosePrice2, slowBid, slowAsk, slowBid2, slowAsk2, ref ls.trailSl, closeSlippagePt, closeSlippagePt))
						{
							if (num8 > 0)
							{
								string text3 = (closeSignal ? "Manual" : strategy.CloseReason);
								text3 = ((!(ls.slowClosePrice > 0m)) ? (text3 + " slowClosePrice2=" + model.FormatPrice(ls.slowClosePrice2) + ";slowAsk2=" + model.FormatPrice(slowAsk2)) : (text3 + " slowClosePrice=" + model.FormatPrice(ls.slowClosePrice) + ";slowAsk=" + model.FormatPrice(slowAsk)));
								ls.mode = TwoLegSimpleHedgeMode.WaitHedge;
								LogInfo($"Open Hedge [{ls.Number}] {text3}", DateTime.UtcNow);
								ProcessHedgeMode(ls, slowBid, slowAsk, slowBid2, slowAsk2);
							}
							else
							{
								string text4 = (closeSignal ? "Manual" : strategy.CloseReason);
								text4 = ((!(ls.slowClosePrice > 0m)) ? (text4 + " slowClosePrice2=" + model.FormatPrice(ls.slowClosePrice2) + ";slowBid2=" + model.FormatPrice(slowBid2)) : (text4 + " slowClosePrice=" + model.FormatPrice(ls.slowClosePrice) + ";slowBid=" + model.FormatPrice(slowBid)));
								ls.mode = TwoLegSimpleHedgeMode.WaitHedge;
								LogInfo($"Open Hedge [{ls.Number}] {text4}", DateTime.UtcNow);
								ProcessHedgeMode(ls, slowBid, slowAsk, slowBid2, slowAsk2);
							}
						}
					}
				}
			}
			slowConnector.Tick -= SlowConnector_Tick;
			slowConnector2.Tick -= SlowConnector2_Tick;
			fastConnector.Tick -= FastConnector_Tick;
			slowConnector2.LoggedIn -= SlowConnector2_LoggedIn;
			slowConnector.LoggedIn -= SlowConnector_LoggedIn;
			fastConnector.LoggedIn -= FastConnector_LoggedIn;
			if (stopOrders.CloseRequested)
			{
				StrategyStopOrders.Close(stopOrders, slowConnector, model.Slow.Symbol, model.Magic, 1, model.Slow.Bid, model.Slow.Ask, (FillPolicy)model.Open.Fill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, lockStates.SelectMany((LockState s) => s.GetIds(LockStateConnector.Slow)).ToHashSet());
				StrategyStopOrders.Close(stopOrders, slowConnector2, model.Slow2.Symbol, model.Magic, 2, model.Slow2.Bid, model.Slow2.Ask, (FillPolicy)model.Open.Fill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, lockStates.SelectMany((LockState s) => s.GetIds(LockStateConnector.Slow2)).ToHashSet());
			}
			ConnectorsFactory.Current.Release(slowConnector, model.Slow.CacheKey, LogMessage);
			ConnectorsFactory.Current.Release(fastConnector, model.Fast.CacheKey, LogMessage);
			ConnectorsFactory.Current.Release(slowConnector2, model.Slow2.CacheKey, LogMessage);
			executionControl.StopExternalProvider(_connectorId);
			swQuotesPath = null;
			swDebugPath = null;
			if (fsData != null)
			{
				fsData.Flush();
				fsData.Dispose();
				fsData = null;
			}
		}
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			ManualResetEvent finished = threadStopped;
			stopOrders.Running = false;
			finished.Set();
			SafeInvoke(() =>
			{
				if (threadStopped == finished && model.Started)
				{
					Stop(wait: true);
				}
			});
		}
	}

	private bool GoToLockMode(LockState ls)
	{
		bool flag = false;
		if (model.Open.LockType == LockType.Full)
		{
			if (ls.slowStat.OrdersCount <= 1 && ls.slowStat2.OrdersCount <= 1)
			{
				flag = true;
			}
		}
		else if (model.Open.LockType == LockType.Buy)
		{
			if (ls.slowStat.BuysCount == 1 && ls.slowStat2.SellsCount == 0)
			{
				flag = true;
			}
			if (ls.slowStat.BuysCount == 0 && ls.slowStat2.SellsCount == 1)
			{
				flag = true;
			}
		}
		else if (model.Open.LockType == LockType.Sell)
		{
			if (ls.slowStat.SellsCount == 1 && ls.slowStat2.BuysCount == 0)
			{
				flag = true;
			}
			if (ls.slowStat.SellsCount == 0 && ls.slowStat2.BuysCount == 1)
			{
				flag = true;
			}
		}
		if (flag)
		{
			ls.mode = TwoLegSimpleHedgeMode.WaitLock;
			ls.lockBeginTime = DateTime.UtcNow;
		}
		return flag;
	}

	private void ProcessHedgeMode(LockState ls, decimal slowBid, decimal slowAsk, decimal slowBid2, decimal slowAsk2)
	{
		if (model.Open.LockType == LockType.Buy)
		{
			if (ls.slowStat.BuysCount > 0 && ls.slowStat2.SellsCount > 0)
			{
				ls.slowClosePrice = 0m;
				ls.slowClosePrice2 = 0m;
				ls.trailSl = null;
				ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
				LogInfo($"Wait signal on [{ls.Number}] {slowConnector.ViewId()} {slowConnector2.ViewId()} BUY LOCK TYPE", DateTime.UtcNow);
				if (ls == unlocked)
				{
					unlocked = null;
				}
			}
			else if (model.AllowOpenLong || model.AllowOpenShort)
			{
				MyParallel.Invoke(slowConnector != slowConnector2, () =>
				{
					if (ls.slowStat.BuysCount == 0)
					{
						Buy(ls, LockStateConnector.Slow, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.Lot, slowAsk, 0m, model.Magic, 1);
					}
				}, () =>
				{
					if (ls.slowStat2.SellsCount == 0)
					{
						Sell(ls, LockStateConnector.Slow2, slowConnector2, slowConnectorFill, model.Slow2.Symbol, model.Open.LotSlow, slowBid2, 0m, model.Magic, 2);
					}
				});
			}
		}
		if (model.Open.LockType == LockType.Sell)
		{
			if (ls.slowStat.SellsCount > 0 && ls.slowStat2.BuysCount > 0)
			{
				ls.slowClosePrice = 0m;
				ls.slowClosePrice2 = 0m;
				ls.trailSl = null;
				ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
				LogInfo($"Wait signal on [{ls.Number}] {slowConnector.ViewId()} {slowConnector2.ViewId()} SELL LOCK TYPE", DateTime.UtcNow);
				if (ls == unlocked)
				{
					unlocked = null;
				}
			}
			else if (model.AllowOpenLong || model.AllowOpenShort)
			{
				MyParallel.Invoke(slowConnector != slowConnector2, () =>
				{
					if (ls.slowStat.SellsCount == 0)
					{
						Sell(ls, LockStateConnector.Slow, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.Lot, slowBid, 0m, model.Magic, 1);
					}
				}, () =>
				{
					if (ls.slowStat2.BuysCount == 0)
					{
						Buy(ls, LockStateConnector.Slow2, slowConnector2, slowConnectorFill, model.Slow2.Symbol, model.Open.LotSlow, slowAsk2, 0m, model.Magic, 2);
					}
				});
			}
		}
		if (model.Open.LockType != LockType.Full)
		{
			return;
		}
		if (ls.slowStat.Orders.Count > 1 && ls.slowStat2.Orders.Count > 1)
		{
			ls.slowClosePrice = 0m;
			ls.slowClosePrice2 = 0m;
			ls.trailSl = null;
			ls.mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
			LogInfo($"Wait signal on [{ls.Number}] {slowConnector.ViewId()} {slowConnector2.ViewId()} FULL LOCK TYPE", DateTime.UtcNow);
			if (ls == unlocked)
			{
				unlocked = null;
			}
		}
		else
		{
			if (!model.AllowOpenLong && !model.AllowOpenShort)
			{
				return;
			}
			MyParallel.Invoke(slowConnector != slowConnector2, () =>
			{
				if (ls.slowStat.BuysCount == 0)
				{
					Buy(ls, LockStateConnector.Slow, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.Lot, slowAsk, 0m, model.Magic, 1);
				}
			}, () =>
			{
				if (ls.slowStat2.SellsCount == 0)
				{
					Sell(ls, LockStateConnector.Slow2, slowConnector2, slowConnectorFill, model.Slow2.Symbol, model.Open.LotSlow, slowBid2, 0m, model.Magic, 2);
				}
			}, () =>
			{
				if (ls.slowStat.SellsCount == 0)
				{
					Sell(ls, LockStateConnector.Slow, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.Lot, slowBid, 0m, model.Magic, 1);
				}
			}, () =>
			{
				if (ls.slowStat2.BuysCount == 0)
				{
					Buy(ls, LockStateConnector.Slow2, slowConnector2, slowConnectorFill, model.Slow2.Symbol, model.Open.LotSlow, slowAsk2, 0m, model.Magic, 2);
				}
			});
		}
	}

	private void SlowConnector2_LoggedIn(object sender, EventArgs e)
	{
		OnSlowLogin2();
	}

	private void SlowConnector2_Tick(object sender, TickEventArgs e)
	{
		if (e.Symbol == model.Slow2.Symbol)
		{
			model.Slow2.CalculateTpsForNewTick();
			model.Slow2.Bid = e.Bid;
			model.Slow2.Ask = e.Ask;
			model.Slow2.Time = DateTime.UtcNow;
		}
	}

	private void OnSlowLogin2()
	{
		slowConnector2.Subscribe(model.Slow2.Symbol, model.Slow2.GetSymbolId());
	}

	private void OnSlowLogin()
	{
		slowConnectorFill = (FillPolicy)model.Open.Fill;
		slowConnector.Subscribe(model.Slow.Symbol, model.Slow.GetSymbolId());
	}

	private void OnFastLogin()
	{
		fastConnector.Subscribe(model.Fast.Symbol, model.Fast.GetSymbolId());
	}

	private void SlowConnector_LoggedIn(object sender, EventArgs e)
	{
		OnSlowLogin();
	}

	private void FastConnector_LoggedIn(object sender, EventArgs e)
	{
		OnFastLogin();
	}

	private void SaveData(byte[] data)
	{
		fsData.Write(data, 0, data.Length);
	}

	private void SlowConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Symbol == model.Slow.Symbol)
		{
			model.Slow.CalculateTpsForNewTick();
			model.Slow.Bid = e.Bid;
			model.Slow.Ask = e.Ask;
			model.Slow.Time = DateTime.UtcNow;
		}
	}

	private void FastConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Symbol == model.Fast.Symbol)
		{
			model.Fast.CalculateTpsForNewTick();
			model.Fast.Bid = e.Bid;
			model.Fast.Ask = e.Ask;
			model.Fast.Time = DateTime.UtcNow;
		}
	}

	public bool CanClose(IConnector connector, OrderInformation order, decimal profit)
	{
		if (connector == null)
		{
			return false;
		}
		if (order == null)
		{
			return false;
		}
		if ((connector.CurrentTime() - order.OpenTime).TotalSeconds >= (double)model.Open.MinOrderTimeSec)
		{
			if (!(profit >= (decimal)model.Open.MinOrderPoint * model.Point))
			{
				return profit <= -((decimal)model.Open.MinOrderPoint * model.Point);
			}
			return true;
		}
		return false;
	}

	public void Buy(LockState ls, LockStateConnector lsConnector, IConnector connector, FillPolicy fill, string symbol, decimal lot, decimal price, decimal gap, int magic, int track)
	{
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo($"BUY {symbol} {ToStr2(lot)} signal received at {model.FormatPrice(price)} on {connector.ViewId()} [{ls.Number}]", DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Buy,
			Magic = magic,
			Slippage = model.Slippage,
			Track = track,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			ls.AfterOpen(lsConnector, orderOpenResult.Id);
			decimal value = -(orderOpenResult.OpenPrice - price) / model.Point;
			model.LogInfo($"BUY OK [{ls.Number}] {symbol} at {model.FormatPrice(orderOpenResult.OpenPrice)};Gap={ToStr2(gap)};Price={model.FormatPrice(price)};Slippage={ToStr1(value)};Execution={ToStrMs(orderOpenResult.ExecutionTime)} ms", DateTime.UtcNow);
			executionControl.RegisterExecutionTime((int)orderOpenResult.ExecutionTime.TotalMilliseconds);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo($"BUY FAILED [{ls.Number}] {symbol};Gap={ToStr2(gap)};Price={model.FormatPrice(price)}", DateTime.UtcNow);
		}
	}

	public void Sell(LockState ls, LockStateConnector lsConnector, IConnector connector, FillPolicy fill, string symbol, decimal lot, decimal price, decimal gap, int magic, int track)
	{
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo($"SELL {symbol} {ToStr2(lot)} signal received at {model.FormatPrice(price)} on {connector.ViewId()} [{ls.Number}]", DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Sell,
			Magic = magic,
			Slippage = model.Slippage,
			Track = track,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			ls.AfterOpen(lsConnector, orderOpenResult.Id);
			decimal value = -(price - orderOpenResult.OpenPrice) / model.Point;
			model.LogInfo($"SELL OK [{ls.Number}] {symbol} at {model.FormatPrice(orderOpenResult.OpenPrice)};Gap={ToStr2(gap)};Price={model.FormatPrice(price)};Slippage={ToStr1(value)};Execution={ToStrMs(orderOpenResult.ExecutionTime)} ms", DateTime.UtcNow);
			executionControl.RegisterExecutionTime((int)orderOpenResult.ExecutionTime.TotalMilliseconds);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo($"SELL FAILED [{ls.Number}] {symbol};Gap={ToStr2(gap)};Price={model.FormatPrice(price)}", DateTime.UtcNow);
		}
	}

	public static void RemoveSL(IConnector connector, FillPolicy fill, ManualResetEvent cancelToken, OrderInformation order)
	{
		connector.Modify(new OrderModifyRequest
		{
			Fill = fill,
			CancelToken = cancelToken,
			Symbol = order.Symbol,
			OrderId = order.Id,
			Side = order.Side,
			SlPrice = 0m,
			TpPrice = 0m
		});
	}

	public decimal Close(LockState ls, IConnector connector, FillPolicy fill, OrderInformation order, decimal price, decimal gap, string extraMessage, bool canUseSLMode)
	{
		closeSlippagePt = 0m;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			if (order.Side == OrderSide.Buy)
			{
				price += (decimal)model.Open.PendingDistance * model.Point;
			}
			else
			{
				price -= (decimal)model.Open.PendingDistance * model.Point;
			}
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			if (order.Side == OrderSide.Buy)
			{
				price -= (decimal)model.Open.PendingDistance * model.Point;
			}
			else
			{
				price += (decimal)model.Open.PendingDistance * model.Point;
			}
		}
		string text = $"CLOSE {order.Symbol} {ToStr2(order.Volume)} signal received at {model.FormatPrice(price)} on {connector.ViewId()} [{ls.Number}]";
		model.LogInfo(text, DateTime.UtcNow);
		if (model.AllowEMail)
		{
			EMailSender.Push("Westernpips Private 7 " + model.Title + " signal", text, State.OptionsConfig.Smtp.Clone()).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!canUseSLMode || !model.Open.StopMode)
		{
			OrderCloseResult orderCloseResult = connector.Close(new OrderCloseRequest
			{
				Fill = fill,
				CancelToken = threadStop,
				Symbol = order.Symbol,
				OrderId = order.Id,
				Price = price,
				Volume = order.Volume,
				Side = order.Side,
				Slippage = model.Slippage,
				Type = model.Close.OrderType.FromBase(),
				LifetimeMs = model.Close.PendingLifeTimeMs,
				Digits = model.Digits,
				QuoteId = null
			});
			if (string.IsNullOrEmpty(orderCloseResult.Error))
			{
				decimal value = (closeSlippagePt = -((order.Side == OrderSide.Buy) ? ((price - orderCloseResult.ClosePrice) / model.Point) : ((orderCloseResult.ClosePrice - price) / model.Point)));
				model.LogInfo($"CLOSE OK [{ls.Number}] {order.Symbol} at {model.FormatPrice(orderCloseResult.ClosePrice)};Gap={ToStr2(gap)};Price={model.FormatPrice(price)};Slippage={ToStr1(value)};Execution={ToStrMs(orderCloseResult.ExecutionTime)} ms {extraMessage}", DateTime.UtcNow);
				executionControl.RegisterExecutionTime((int)orderCloseResult.ExecutionTime.TotalMilliseconds);
			}
			else
			{
				model.LogError(connector.ViewId() + " " + orderCloseResult.Error, DateTime.UtcNow);
				model.LogError($"CLOSE FAILED [{ls.Number}] {order.Symbol};Gap={ToStr2(gap)};Price={model.FormatPrice(price)} {extraMessage}", DateTime.UtcNow);
			}
			return orderCloseResult.ClosePrice;
		}
		decimal num = ((order.Side == OrderSide.Buy) ? (price - model.Point * (decimal)model.Open.StopModePoints) : (price + model.Point * (decimal)model.Open.StopModePoints));
		OrderModifyResult orderModifyResult = connector.Modify(new OrderModifyRequest
		{
			Fill = fill,
			CancelToken = threadStop,
			Symbol = order.Symbol,
			OrderId = order.Id,
			Side = order.Side,
			SlPrice = num,
			TpPrice = 0m
		});
		if (string.IsNullOrEmpty(orderModifyResult.Error))
		{
			model.LogInfo($"MODIFY OK [{ls.Number}] {order.Symbol} sl to {model.FormatPrice(num)};Gap={ToStr2(gap)};Price={model.FormatPrice(price)};Execution={ToStrMs(orderModifyResult.ExecutionTime)} ms {extraMessage}", DateTime.UtcNow);
			executionControl.RegisterExecutionTime((int)orderModifyResult.ExecutionTime.TotalMilliseconds);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderModifyResult.Error, DateTime.UtcNow);
			model.LogError($"MODIFY FAILED [{ls.Number}] {order.Symbol};Gap={ToStr2(gap)};Price={model.FormatPrice(price)} {extraMessage}", DateTime.UtcNow);
		}
		return num;
	}

	private static string ToStr1(decimal value)
	{
		return value.ToString("F1", CultureInfo.InvariantCulture);
	}

	private static string ToStr2(decimal value)
	{
		return value.ToString("F2", CultureInfo.InvariantCulture);
	}

	private static string ToStrMs(TimeSpan span)
	{
		return span.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
	}

	private void BuLoad_Click(object sender, RoutedEventArgs e)
	{
		PresetModel.LoadDialog(model);
	}

	private void BuSave_Click(object sender, RoutedEventArgs e)
	{
		PresetModel.SaveDialog(model);
	}

	private void LogClear_Click(object sender, RoutedEventArgs e)
	{
		LogClear();
	}

	private void LogCopy_Click(object sender, RoutedEventArgs e)
	{
		Clipboard.SetText(logBlock.Text);
	}

	private void TbOpenOrderType_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		OrderTypeEditor orderTypeEditor = new OrderTypeEditor(model.Open.OrderType, model.Open.PendingDistance, model.Open.PendingLifeTimeMs, model.Open.Fill)
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (orderTypeEditor.ShowDialog() == true)
		{
			model.Open.OrderType = orderTypeEditor.OrderType;
			model.Open.Fill = orderTypeEditor.Fill.Value;
			model.Open.PendingDistance = orderTypeEditor.PendingDistance;
			model.Open.PendingLifeTimeMs = orderTypeEditor.PendingLifeTime;
		}
	}

	private void TbCloseOrderType_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		OrderTypeEditor orderTypeEditor = new OrderTypeEditor(model.Close.OrderType, model.Close.PendingDistance, model.Close.PendingLifeTimeMs, null)
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (orderTypeEditor.ShowDialog() == true)
		{
			model.Close.OrderType = orderTypeEditor.OrderType;
			model.Close.PendingDistance = orderTypeEditor.PendingDistance;
			model.Close.PendingLifeTimeMs = orderTypeEditor.PendingLifeTime;
		}
	}

	private void TbExecutionControl_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		_ = new ExecutionControlEditor(model)
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		}.ShowDialog() == true;
	}

	private void BuSignalLong_Click(object sender, RoutedEventArgs e)
	{
		signalsControl.OnSignalLong();
	}

	private void BuSingalShort_Click(object sender, RoutedEventArgs e)
	{
		signalsControl.OnSignalShort();
	}

	private void BuSignalClose_Click(object sender, RoutedEventArgs e)
	{
		signalsControl.OnSignalClose();
	}}
