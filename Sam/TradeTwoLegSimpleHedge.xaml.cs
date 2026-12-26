using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.WPF.Charts.Markets;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Logging;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;

namespace Sam;

public partial class TradeTwoLegSimpleHedge : UserControl, ITradeTabInterface, IComponentConnector
{
	public enum TwoLegSimpleHedgeMode
	{
		Initial,
		WaitHedge,
		WaitUnlockSignal,
		WaitUnlockSlMode,
		WaitLock
	}

	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private readonly HashSet<string> slowOpenedIds = new HashSet<string>();

	private readonly HashSet<string> fastOpenedIds = new HashSet<string>();

	private TwoLegSimpleHedgeMode mode;

	private DateTime slModeStart;

	private TabModel model;

	private ManualResetEvent threadStop;

	private ManualResetEvent threadStopped;

	private ITradeTabEventsReceiver eventsReceiver;

	private decimal prevSlowBid;

	private decimal prevSlowAsk;

	private decimal prevFastBid;

	private decimal prevFastAsk;

	private DecimalMovingAverage averageBid;

	private DecimalMovingAverage averageAsk;

	private DecimalMovingAverage averageSpread;

	private decimal gapBuy;

	private decimal gapSell;

	private IConnector fastConnector;

	private IConnector slowConnector;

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

	private decimal fastClosePrice;

	private decimal slowClosePrice;

	private DateTime lockBeginTime;

	private decimal? trailSl;

	private bool slModeSignalBuy;

	private FillPolicy slowConnectorFill;

	private FillPolicy fastConnectorFill;

	private readonly SignalsControl signalsControl = new SignalsControl();

	public TradeTwoLegSimpleHedge(Guid connectorId)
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
		slow.InitializeProviderControl(model.Slow, showInternalProviders: false);
		model.LogError = LogError;
		model.LogInfo = LogInfo;
		model.LogWarning = LogWarning;
		model.LogClear = LogClear;
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
		fast.RestoreNullCombo(cm);
		slow.RestoreNullCombo(cm);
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
			slowOpenedIds.Clear();
			fastOpenedIds.Clear();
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

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			signalsControl.Start();
			decimal? num = null;
			trailSl = null;
			bool flag = true;
			model.Fast.Parent = model;
			model.Slow.Parent = model;
			mode = TwoLegSimpleHedgeMode.Initial;
			model.Fast.InitView();
			model.Slow.InitView();
			model.GapBuy = 0m;
			model.GapSell = 0m;
			prevSlowAsk = 0m;
			prevSlowBid = 0m;
			prevFastAsk = 0m;
			prevFastBid = 0m;
			averageBid = new DecimalMovingAverage(model.Open.AvtoShiftPeriod);
			averageAsk = new DecimalMovingAverage(model.Open.AvtoShiftPeriod);
			averageSpread = new DecimalMovingAverage(model.Open.AvtoShiftPeriod);
			gapSell = 0m;
			gapBuy = 0m;
			using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
			fastConnector = connectorStartScope.Open(model.Fast, _connectorId, LogMessage);
			slowConnector = connectorStartScope.Open(model.Slow, _connectorId, LogMessage);
			if (fastConnector == null || slowConnector == null)
			{
				model.LogError("One or more connectors not found or not started", DateTime.UtcNow);
				return;
			}
			fastConnector.Tick += FastConnector_Tick;
			slowConnector.Tick += SlowConnector_Tick;
			fastConnector.LoggedIn += FastConnector_LoggedIn;
			slowConnector.LoggedIn += SlowConnector_LoggedIn;
			connectorStartScope.RememberEvents(fastConnector, FastConnector_Tick, FastConnector_LoggedIn);
			connectorStartScope.RememberEvents(slowConnector, SlowConnector_Tick, SlowConnector_LoggedIn);
			connectorStartScope.Commit();
			model.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
			while (!threadStop.WaitOne(100))
			{
				if (fastConnector.IsLoggedIn() && slowConnector.IsLoggedIn())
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
				File.AppendAllText(swDebugPath, "GapBuy;GapSell;AvBid;AvAsk;Spread;SpreadK;MinLev;MinLevClose;FixTp;FixSl;FastSpread;dTFast;tpsFast;dTSlow;tpsSlow;\r\n");
				File.AppendAllText(swQuotesPath, "LocalTime;FastTime;FastBid;FastAsk;SlowBid;SlowAsk;GapLong;GapShort;dTFast;tpsFast;dTSlow;tpsSlow;\r\n");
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
				fsData = new FileStream(path + "\\" + text2 + ".2legsh", FileMode.Create);
			}
			TimeSpan start = model.Open.StartTimeSpan();
			TimeSpan stop = model.Open.EndTimeSpan();
			lockBeginTime = DateTime.UtcNow;
			while (!threadStop.WaitOne(model.SleepMs))
			{
				decimal fastAsk = model.Fast.Ask;
				decimal fastBid = model.Fast.Bid;
				decimal slowBid = model.Slow.Bid;
				decimal slowAsk = model.Slow.Ask;
				if (fastBid == 0m || fastAsk == 0m || slowBid == 0m || slowAsk == 0m)
				{
					continue;
				}
				bool flag2 = true;
				if (fastBid != prevFastBid)
				{
					flag2 = false;
				}
				if (fastAsk != prevFastAsk)
				{
					flag2 = false;
				}
				if (slowBid != prevSlowBid)
				{
					flag2 = false;
				}
				if (slowAsk != prevSlowAsk)
				{
					flag2 = false;
				}
				decimal num2 = (decimal)(DateTime.UtcNow - model.Fast.Time).TotalMilliseconds;
				decimal num3 = (decimal)(DateTime.UtcNow - model.Slow.Time).TotalMilliseconds;
				model.FeederOk = fastConnector.IsLoggedIn() && num2 < 200000m && slowConnector.IsLoggedIn() && num3 < 200000m;
				if (!model.FeederOk)
				{
					flag2 = true;
				}
				if (fastBid > fastAsk || fastAsk <= 0m)
				{
					flag2 = true;
				}
				if (fastBid > 0m)
				{
					decimal num4 = slowBid / fastBid;
					if (num4 > 3m || num4 < 0.3m)
					{
						flag2 = true;
					}
				}
				if (flag2)
				{
					continue;
				}
				model.Fast.CalculateViewSpread(model.Point);
				model.Slow.CalculateViewSpread(model.Point);
				bool flag3 = fastBid > prevFastBid;
				bool flag4 = fastAsk < prevFastAsk;
				decimal value = (slowBid - prevSlowBid) / model.Point;
				decimal value2 = (slowAsk - prevSlowAsk) / model.Point;
				prevFastBid = fastBid;
				prevFastAsk = fastAsk;
				prevSlowBid = slowBid;
				prevSlowAsk = slowAsk;
				if (model.Open.AvtoShiftBid)
				{
					if (model.Open.SignalMode == 0)
					{
						averageBid.Process((fastBid - slowBid) / model.Point);
						gapSell = (fastBid - slowBid) / model.Point - averageBid.Output;
						averageAsk.Process((fastBid - slowAsk) / model.Point);
						gapBuy = (fastBid - slowAsk) / model.Point - averageAsk.Output;
					}
					else
					{
						averageBid.Process((fastAsk - slowBid) / model.Point);
						gapSell = (fastAsk - slowBid) / model.Point - averageBid.Output;
						averageAsk.Process((fastBid - slowAsk) / model.Point);
						gapBuy = (fastBid - slowAsk) / model.Point - averageAsk.Output;
					}
				}
				else if (model.Open.SignalMode == 0)
				{
					fastBid += model.Open.ShiftBid * model.Point;
					fastAsk += model.Open.ShiftAsk * model.Point;
					gapSell = (fastBid - slowBid) / model.Point;
					gapBuy = (fastBid - slowBid) / model.Point;
				}
				else
				{
					fastBid += model.Open.ShiftBid * model.Point;
					fastAsk += model.Open.ShiftAsk * model.Point;
					gapSell = (fastAsk - slowBid) / model.Point;
					gapBuy = (fastBid - slowAsk) / model.Point;
				}
				model.GapSell = gapSell;
				model.GapBuy = gapBuy;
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
						chartValues[0] = new DoubleTimeValue((double)gapBuy, utcNow2);
						chartGap.AddDoubleTimeValuesTo(chartGapBuyFlow, chartValues);
						chartValues[0] = new DoubleTimeValue((double)gapSell, utcNow2);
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
					SaveData(BitConverter.GetBytes((double)gapBuy));
					SaveData(BitConverter.GetBytes((double)gapSell));
					SaveData(BitConverter.GetBytes(utcNow.Ticks));
				}
				if (swQuotesPath != null)
				{
					File.AppendAllText(swQuotesPath, DateTime.UtcNow.ToString("HH:mm:ss.ffffff") + ";" + model.Fast.Time.ToString("HH:mm:ss.ffffff") + ";" + model.FormatPrice(fastBid) + ";" + model.FormatPrice(fastAsk) + ";" + model.FormatPrice(slowBid) + ";" + model.FormatPrice(slowAsk) + ";" + To_str2(gapBuy) + ";" + To_str2(gapSell) + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";\r\n");
				}
				decimal num5 = (slowAsk - slowBid) / model.Point;
				if (model.Open.UseAverageSpread)
				{
					num5 = averageSpread.Process(num5);
				}
				decimal num6 = 1.0m;
				if (model.Open.AvtoSettings)
				{
					num6 = num5;
					if (num6 < 1.0m)
					{
						num6 = 1.0m;
					}
				}
				OrdersStatistic slowStat = new OrdersStatistic(slowConnector.GetOrders(model.Slow.Symbol, model.Magic, 1), slowBid, slowAsk);
				OrdersStatistic fastStat = new OrdersStatistic(fastConnector.GetOrders(model.Fast.Symbol, model.Magic, 1), fastBid, fastAsk);
				int num7 = slowStat.OrdersCount + fastStat.OrdersCount;
				_ = slowStat.Profit + fastStat.Profit;
				model.Fast.Volume = fastStat.Volume;
				model.Slow.Volume = slowStat.Volume;
				decimal num8 = model.Open.MinimumLevel * num6 + num5 + model.Open.Comission;
				decimal num9 = model.Close.MinimumLevelClose * num6;
				decimal num10 = model.Close.FixTP * num6 + model.Open.Comission;
				decimal num11 = model.Close.FixSL * num6 + num5;
				decimal num12 = (fastAsk - fastBid) / model.Point;
				decimal num13 = model.Close.FixTrailStart * num6 + model.Open.Comission;
				decimal num14 = model.Close.FixTrailStop * num6 + num5;
				if (swDebugPath != null)
				{
					StringBuilder stringBuilder = new StringBuilder();
					stringBuilder.Append(To_str2(gapBuy) + ";");
					stringBuilder.Append(To_str2(gapSell) + ";");
					decimal output = averageBid.Output;
					decimal output2 = averageAsk.Output;
					stringBuilder.Append(model.FormatPrice(output) + ";");
					stringBuilder.Append(model.FormatPrice(output2) + ";");
					stringBuilder.Append(To_str2(num5) + ";");
					stringBuilder.Append(To_str2(num6) + ";");
					stringBuilder.Append(To_str2(num8) + ";");
					stringBuilder.Append(To_str2(num9) + ";");
					stringBuilder.Append(To_str2(num10) + ";");
					stringBuilder.Append(To_str2(num11) + ";");
					stringBuilder.Append(To_str2(num12) + ";");
					stringBuilder.Append(model.Fast.TpsCalculator.ToDebugString() + ";");
					stringBuilder.Append(model.Fast.TpsCalculator.ToDebugString() + ";");
					stringBuilder.Append(model.Slow.TpsCalculator.ToDebugString() + ";");
					stringBuilder.Append(model.Slow.TpsCalculator.ToDebugString() + ";\r\n");
					File.AppendAllText(swDebugPath, stringBuilder.ToString());
				}
				bool flag5 = false;
				if (Math.Abs(value) >= num8)
				{
					flag5 = true;
				}
				if (Math.Abs(value2) >= num8)
				{
					flag5 = true;
				}
				model.Fast.Balance = fastConnector.Balance;
				model.Slow.Balance = slowConnector.Balance;
				model.Fast.PingMs = fastConnector.PingMs;
				model.Slow.PingMs = slowConnector.PingMs;
				if (slowConnector.Balance.HasValue && slowConnector.Equity.HasValue)
				{
					decimal? num15 = num;
					if (!num15.HasValue)
					{
						num = slowConnector.Balance - slowConnector.Balance * (decimal?)model.Open.RiskDeposit * (decimal?)0.01m;
					}
					if (slowConnector.Equity < num)
					{
						if (flag)
						{
							model.LogError("Drawdown reached. Trading stopped.", DateTime.UtcNow);
						}
						flag = false;
					}
				}
				if (mode == TwoLegSimpleHedgeMode.Initial)
				{
					if (num7 == 0)
					{
						mode = TwoLegSimpleHedgeMode.WaitHedge;
						LogInfo("Open Hedge on " + slowConnector.ViewId() + " " + fastConnector.ViewId(), DateTime.UtcNow);
						continue;
					}
					MyParallel.Invoke(() =>
					{
						if (slowStat.OrdersCount > 0)
						{
							Close(slowConnector, slowConnectorFill, slowStat.Orders[0], (slowStat.Orders[0].Side == OrderSide.Buy) ? slowBid : slowAsk, 0m, "initial closing", canUseSLMode: false);
						}
					}, () =>
					{
						if (fastStat.OrdersCount > 0)
						{
							Close(fastConnector, fastConnectorFill, fastStat.Orders[0], (fastStat.Orders[0].Side == OrderSide.Buy) ? fastBid : fastAsk, 0m, "initial closing", canUseSLMode: false);
						}
					});
				}
				else if (mode == TwoLegSimpleHedgeMode.WaitHedge)
				{
					ProcessHedgeMode(fastStat, slowStat, fastBid, fastAsk, slowBid, slowAsk);
				}
				else if (mode == TwoLegSimpleHedgeMode.WaitUnlockSignal)
				{
					if (GoToLockMode(num7))
					{
						continue;
					}
					bool flag6 = true;
					bool flag7 = num12 >= model.Open.MinSpread && (num12 <= model.Open.MaxSpread || model.Open.MaxSpread == 0m);
					int tradeDirection = signalsControl.GetTradeDirection();
					if (tradeDirection == 0 && (!flag7 || !(fastAsk >= fastBid) || !OpenOrderSettingsModelBase.IsInStartEndSpan(DateTime.UtcNow, start, stop) || !model.Fast.TpsCalculator.IsAbove(model.Open.MinimumTPS)))
					{
						continue;
					}
					if (tradeDirection > 0 || ((((gapBuy >= num8) & flag3) && model.AllowOpenLong && !flag5 && Math.Abs(gapBuy) > num5) & flag))
					{
						if (model.Open.MaxGapForOpen > 0m)
						{
							flag6 = gapBuy <= model.Open.MaxGapForOpen;
						}
						if ((flag6 || tradeDirection != 0) && (tradeDirection != 0 || CanClose(slowConnector, slowStat.OrderSell, slowStat.SellProfit) || CanClose(fastConnector, fastStat.OrderSell, fastStat.SellProfit)))
						{
							if (model.Open.StopMode)
							{
								slModeSignalBuy = true;
								slModeStart = DateTime.UtcNow;
								mode = TwoLegSimpleHedgeMode.WaitUnlockSlMode;
							}
							MyParallel.Invoke(() =>
							{
								if (slowStat.OrderSell != null)
								{
									slowClosePrice = Close(slowConnector, slowConnectorFill, slowStat.OrderSell, slowAsk, gapBuy, "unlock close sell[BUY]", canUseSLMode: true);
								}
							}, () =>
							{
								if (fastStat.OrderSell != null)
								{
									fastClosePrice = Close(fastConnector, fastConnectorFill, fastStat.OrderSell, fastAsk, gapBuy, "unlock close sell[BUY]", canUseSLMode: true);
								}
							});
						}
					}
					if (tradeDirection >= 0 && !((((gapSell < -num8) & flag4) && model.AllowOpenShort && !flag5 && Math.Abs(gapSell) > num5) & flag))
					{
						continue;
					}
					if (model.Open.MaxGapForOpen > 0m)
					{
						flag6 = gapSell >= -model.Open.MaxGapForOpen;
					}
					if ((!flag6 && tradeDirection == 0) || (tradeDirection == 0 && !CanClose(slowConnector, slowStat.OrderBuy, slowStat.BuyProfit) && !CanClose(fastConnector, fastStat.OrderBuy, fastStat.BuyProfit)))
					{
						continue;
					}
					if (model.Open.StopMode)
					{
						slModeSignalBuy = false;
						slModeStart = DateTime.UtcNow;
						mode = TwoLegSimpleHedgeMode.WaitUnlockSlMode;
					}
					MyParallel.Invoke(() =>
					{
						if (slowStat.OrderBuy != null)
						{
							slowClosePrice = Close(slowConnector, slowConnectorFill, slowStat.OrderBuy, slowBid, gapSell, "unlock close buy[SELL]", canUseSLMode: true);
						}
					}, () =>
					{
						if (fastStat.OrderBuy != null)
						{
							fastClosePrice = Close(fastConnector, fastConnectorFill, fastStat.OrderBuy, fastBid, gapSell, "unlock close buy[SELL]", canUseSLMode: true);
						}
					});
				}
				else if (mode == TwoLegSimpleHedgeMode.WaitUnlockSlMode)
				{
					if (GoToLockMode(num7))
					{
						continue;
					}
					bool flag8 = num7 == 2;
					if (model.Open.LockType == LockType.Full)
					{
						flag8 = num7 == 4;
					}
					if (!flag8)
					{
						if (slModeSignalBuy)
						{
							MyParallel.Invoke(() =>
							{
								if (slowStat.OrderSell != null)
								{
									slowClosePrice = Close(slowConnector, slowConnectorFill, slowStat.OrderSell, slowAsk, gapBuy, "unlock close sell[BUY]", canUseSLMode: false);
								}
							}, () =>
							{
								if (fastStat.OrderSell != null)
								{
									fastClosePrice = Close(fastConnector, fastConnectorFill, fastStat.OrderSell, fastAsk, gapBuy, "unlock close sell[BUY]", canUseSLMode: false);
								}
							});
							continue;
						}
						MyParallel.Invoke(() =>
						{
							if (slowStat.OrderBuy != null)
							{
								slowClosePrice = Close(slowConnector, slowConnectorFill, slowStat.OrderBuy, slowBid, gapSell, "unlock close buy[SELL]", canUseSLMode: false);
							}
						}, () =>
						{
							if (fastStat.OrderBuy != null)
							{
								fastClosePrice = Close(fastConnector, fastConnectorFill, fastStat.OrderBuy, fastBid, gapSell, "unlock close buy[SELL]", canUseSLMode: false);
							}
						});
					}
					else
					{
						if ((DateTime.UtcNow - slModeStart).TotalMilliseconds <= (double)model.Open.StopModeMs)
						{
							continue;
						}
						bool flag9 = false;
						if (fastStat.OrderBuy != null && fastStat.OrderBuy.StopLoss > 0m)
						{
							flag9 = true;
						}
						if (fastStat.OrderSell != null && fastStat.OrderSell.StopLoss > 0m)
						{
							flag9 = true;
						}
						if (slowStat.OrderBuy != null && slowStat.OrderBuy.StopLoss > 0m)
						{
							flag9 = true;
						}
						if (slowStat.OrderSell != null && slowStat.OrderSell.StopLoss > 0m)
						{
							flag9 = true;
						}
						if (!flag9)
						{
							mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
							continue;
						}
						MyParallel.Invoke(() =>
						{
							if (slowStat.OrderBuy != null)
							{
								RemoveSL(slowConnector, slowConnectorFill, threadStop, slowStat.OrderBuy);
							}
						}, () =>
						{
							if (fastStat.OrderBuy != null)
							{
								RemoveSL(fastConnector, fastConnectorFill, threadStop, fastStat.OrderBuy);
							}
						}, () =>
						{
							if (slowStat.OrderSell != null)
							{
								RemoveSL(slowConnector, slowConnectorFill, threadStop, slowStat.OrderSell);
							}
						}, () =>
						{
							if (fastStat.OrderSell != null)
							{
								RemoveSL(fastConnector, fastConnectorFill, threadStop, fastStat.OrderSell);
							}
						});
					}
				}
				else
				{
					if (mode != TwoLegSimpleHedgeMode.WaitLock)
					{
						continue;
					}
					bool flag10 = (DateTime.UtcNow - lockBeginTime).TotalSeconds >= (double)model.Close.MinOrderTimeSec2Leg;
					if (slowStat.SellsCount + fastStat.SellsCount > 0)
					{
						bool flag11 = false;
						string text3 = "";
						if (signalsControl.GetCloseSignal())
						{
							flag11 = true;
							text3 = "Manual";
						}
						if (model.Close.CloseTimerSec > 0 && (DateTime.UtcNow - lockBeginTime).TotalSeconds >= (double)model.Close.CloseTimerSec)
						{
							flag11 = true;
							text3 = "BY TIMER";
						}
						if (!flag11 && model.Close.MinimumLevelClose != 0m && ((gapSell >= num9) & flag10))
						{
							flag11 = true;
							text3 = "BY GAP SELL = " + To_str2(gapSell);
						}
						if (!flag11 && model.Close.CloseTimerSec == 0 && (slowClosePrice > 0m || fastClosePrice > 0m))
						{
							decimal num16 = ((slowClosePrice > 0m) ? (slowClosePrice - slowAsk) : (fastClosePrice - fastAsk));
							if ((num16 >= num10 * model.Point) & flag10)
							{
								flag11 = true;
								text3 = "BY TAKEPROFIT=" + To_str2(num16 / model.Point);
							}
							else if (num16 <= -num11 * model.Point)
							{
								flag11 = true;
								text3 = "BY STOPLOSS=" + To_str2(num16 / model.Point);
							}
							if ((!flag11 && model.Close.Trailing) & flag10)
							{
								if (trailSl.HasValue)
								{
									decimal? num17 = -trailSl * (decimal?)model.Point;
									if ((decimal?)num16 <= num17)
									{
										text3 = "BY TRAIL=" + ToStr2(num16 / model.Point);
										flag11 = true;
									}
								}
								if (!flag11 && num16 >= num13 * model.Point)
								{
									decimal num18 = -(num16 / model.Point - num14);
									if (!trailSl.HasValue)
									{
										trailSl = num18;
									}
									else if (num18 < trailSl.Value)
									{
										trailSl = num18;
									}
								}
							}
							if (flag11)
							{
								text3 = ((!(slowClosePrice > 0m)) ? (text3 + " fastClosePrice=" + model.FormatPrice(fastClosePrice) + ";fastAsk=" + model.FormatPrice(fastAsk)) : (text3 + " slowClosePrice=" + model.FormatPrice(slowClosePrice) + ";slowAsk=" + model.FormatPrice(slowAsk)));
							}
						}
						if (flag11)
						{
							mode = TwoLegSimpleHedgeMode.WaitHedge;
							LogInfo("Open Hedge " + text3, DateTime.UtcNow);
							ProcessHedgeMode(fastStat, slowStat, fastBid, fastAsk, slowBid, slowAsk);
						}
						continue;
					}
					bool flag12 = false;
					string text4 = "";
					if (model.Close.CloseTimerSec > 0 && (DateTime.UtcNow - lockBeginTime).TotalSeconds >= (double)model.Close.CloseTimerSec)
					{
						flag12 = true;
						text4 = "BY TIMER";
					}
					if (!flag12 && model.Close.MinimumLevelClose != 0m && ((gapBuy <= -num9) & flag10))
					{
						flag12 = true;
						text4 = "BY GAP BUY = " + To_str2(gapBuy);
					}
					if (!flag12 && model.Close.CloseTimerSec == 0 && (slowClosePrice > 0m || fastClosePrice > 0m))
					{
						decimal num19 = ((slowClosePrice > 0m) ? (slowBid - slowClosePrice) : (fastBid - fastClosePrice));
						if ((num19 >= num10 * model.Point) & flag10)
						{
							flag12 = true;
							text4 = "BY TAKEPROFIT=" + To_str2(num19 / model.Point);
						}
						else if (num19 <= -num11 * model.Point)
						{
							flag12 = true;
							text4 = "BY STOPLOSS=" + To_str2(num19 / model.Point);
						}
						if ((!flag12 && model.Close.Trailing) & flag10)
						{
							if (trailSl.HasValue)
							{
								decimal? num20 = -trailSl * (decimal?)model.Point;
								if ((decimal?)num19 <= num20)
								{
									text4 = "BY TRAIL=" + ToStr2(num19 / model.Point);
									flag12 = true;
								}
							}
							if (!flag12 && num19 >= num13 * model.Point)
							{
								decimal num21 = -(num19 / model.Point - num14);
								if (!trailSl.HasValue)
								{
									trailSl = num21;
								}
								else if (num21 < trailSl.Value)
								{
									trailSl = num21;
								}
							}
						}
						if (flag12)
						{
							text4 = ((!(slowClosePrice > 0m)) ? (text4 + " fastClosePrice=" + model.FormatPrice(fastClosePrice) + ";fastBid=" + model.FormatPrice(fastBid)) : (text4 + " slowClosePrice=" + model.FormatPrice(slowClosePrice) + ";slowBid=" + model.FormatPrice(slowBid)));
						}
					}
					if (flag12)
					{
						mode = TwoLegSimpleHedgeMode.WaitHedge;
						LogInfo("Open Hedge " + text4, DateTime.UtcNow);
						ProcessHedgeMode(fastStat, slowStat, fastBid, fastAsk, slowBid, slowAsk);
					}
				}
			}
			slowConnector.Tick -= SlowConnector_Tick;
			fastConnector.Tick -= FastConnector_Tick;
			slowConnector.LoggedIn -= SlowConnector_LoggedIn;
			fastConnector.LoggedIn -= FastConnector_LoggedIn;
			if (stopOrders.CloseRequested)
			{
				StrategyStopOrders.Close(stopOrders, slowConnector, model.Slow.Symbol, model.Magic, 1, prevSlowBid, prevSlowAsk, (FillPolicy)model.Open.Fill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, slowOpenedIds);
				StrategyStopOrders.Close(stopOrders, fastConnector, model.Fast.Symbol, model.Magic, 1, prevFastBid, prevFastAsk, (FillPolicy)model.Open.Fill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, fastOpenedIds);
			}
			ConnectorsFactory.Current.Release(slowConnector, model.Slow.CacheKey, LogMessage);
			ConnectorsFactory.Current.Release(fastConnector, model.Fast.CacheKey, LogMessage);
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

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private bool GoToLockMode(int ordersTotal)
	{
		bool flag = false;
		if (model.Open.LockType == LockType.Full)
		{
			if (ordersTotal <= 2)
			{
				flag = true;
			}
		}
		else if (ordersTotal <= 1)
		{
			flag = true;
		}
		if (flag)
		{
			mode = TwoLegSimpleHedgeMode.WaitLock;
			lockBeginTime = DateTime.UtcNow;
		}
		return flag;
	}

	private void ProcessHedgeMode(OrdersStatistic fastStat, OrdersStatistic slowStat, decimal fastBid, decimal fastAsk, decimal slowBid, decimal slowAsk)
	{
		if (model.Open.LockType == LockType.Buy)
		{
			if (fastStat.Orders.Count > 0 && slowStat.Orders.Count > 0)
			{
				fastClosePrice = 0m;
				slowClosePrice = 0m;
				trailSl = null;
				mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
				LogInfo("Wait signal on " + slowConnector.ViewId() + " " + fastConnector.ViewId() + " BUY LOCK TYPE", DateTime.UtcNow);
			}
			else if (model.AllowOpenLong || model.AllowOpenShort)
			{
				MyParallel.Invoke(() =>
				{
					if (fastStat.Orders.Count == 0)
					{
						Buy(fastOpenedIds, fastConnector, fastConnectorFill, model.Fast.Symbol, model.Open.Lot, fastAsk, 0m);
					}
				}, () =>
				{
					if (slowStat.Orders.Count == 0)
					{
						Sell(slowOpenedIds, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.LotSlow, slowBid, 0m);
					}
				});
			}
		}
		if (model.Open.LockType == LockType.Sell)
		{
			if (fastStat.Orders.Count > 0 && slowStat.Orders.Count > 0)
			{
				fastClosePrice = 0m;
				slowClosePrice = 0m;
				trailSl = null;
				mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
				LogInfo("Wait signal on " + slowConnector.ViewId() + " " + fastConnector.ViewId() + " SELL LOCK TYPE", DateTime.UtcNow);
			}
			else if (model.AllowOpenLong || model.AllowOpenShort)
			{
				MyParallel.Invoke(() =>
				{
					if (fastStat.Orders.Count == 0)
					{
						Sell(fastOpenedIds, fastConnector, fastConnectorFill, model.Fast.Symbol, model.Open.Lot, fastBid, 0m);
					}
				}, () =>
				{
					if (slowStat.Orders.Count == 0)
					{
						Buy(slowOpenedIds, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.LotSlow, slowAsk, 0m);
					}
				});
			}
		}
		if (model.Open.LockType != LockType.Full)
		{
			return;
		}
		if (fastStat.Orders.Count > 1 && slowStat.Orders.Count > 1)
		{
			fastClosePrice = 0m;
			slowClosePrice = 0m;
			trailSl = null;
			mode = TwoLegSimpleHedgeMode.WaitUnlockSignal;
			LogInfo("Wait signal on " + slowConnector.ViewId() + " " + fastConnector.ViewId() + " FULL LOCK TYPE", DateTime.UtcNow);
		}
		else
		{
			if (!model.AllowOpenLong && !model.AllowOpenShort)
			{
				return;
			}
			MyParallel.Invoke(() =>
			{
				if (fastStat.BuysCount == 0)
				{
					Buy(fastOpenedIds, fastConnector, fastConnectorFill, model.Fast.Symbol, model.Open.Lot, fastAsk, 0m);
				}
			}, () =>
			{
				if (fastStat.SellsCount == 0)
				{
					Sell(fastOpenedIds, fastConnector, fastConnectorFill, model.Fast.Symbol, model.Open.Lot, fastBid, 0m);
				}
			}, () =>
			{
				if (slowStat.BuysCount == 0)
				{
					Buy(slowOpenedIds, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.LotSlow, slowAsk, 0m);
				}
			}, () =>
			{
				if (slowStat.SellsCount == 0)
				{
					Sell(slowOpenedIds, slowConnector, slowConnectorFill, model.Slow.Symbol, model.Open.LotSlow, slowBid, 0m);
				}
			});
		}
	}

	private void OnSlowLogin()
	{
		slowConnectorFill = model.Open.Fill.FromBase();
		slowConnector.Subscribe(model.Slow.Symbol, model.Slow.GetSymbolId());
	}

	private void OnFastLogin()
	{
		fastConnectorFill = model.Open.Fill.FromBase();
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

	private void Buy(HashSet<string> openedIds, IConnector connector, FillPolicy fill, string symbol, decimal lot, decimal price, decimal gap)
	{
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo("BUY " + symbol + " " + To_str2(lot) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId(), DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Buy,
			Magic = model.Magic,
			Slippage = model.Slippage,
			Track = 1,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			if (!string.IsNullOrWhiteSpace(orderOpenResult.Id))
			{
				lock (openedIds)
				{
					openedIds.Add(orderOpenResult.Id);
				}
			}
			decimal value = -(orderOpenResult.OpenPrice - price) / model.Point;
			model.LogInfo("BUY OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + To_str1(value) + ";Execution=" + To_str_ms(orderOpenResult.ExecutionTime) + " ms", DateTime.UtcNow);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("BUY FAILED " + symbol + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		}
	}

	private void Sell(HashSet<string> openedIds, IConnector connector, FillPolicy fill, string symbol, decimal lot, decimal price, decimal gap)
	{
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo("SELL " + symbol + " " + To_str2(lot) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId(), DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Sell,
			Magic = model.Magic,
			Slippage = model.Slippage,
			Track = 1,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			if (!string.IsNullOrWhiteSpace(orderOpenResult.Id))
			{
				lock (openedIds)
				{
					openedIds.Add(orderOpenResult.Id);
				}
			}
			decimal value = -(price - orderOpenResult.OpenPrice) / model.Point;
			model.LogInfo("SELL OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + To_str1(value) + ";Execution=" + To_str_ms(orderOpenResult.ExecutionTime) + " ms", DateTime.UtcNow);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("SELL FAILED " + symbol + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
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

	public decimal Close(IConnector connector, FillPolicy fill, OrderInformation order, decimal price, decimal gap, string extraMessage, bool canUseSLMode)
	{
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
		string text = "CLOSE " + order.Symbol + " " + To_str2(order.Volume) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId();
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
				if (orderCloseResult != null)
				{
					decimal value = -((order.Side == OrderSide.Buy) ? ((price - orderCloseResult.ClosePrice) / model.Point) : ((orderCloseResult.ClosePrice - price) / model.Point));
					model.LogInfo("CLOSE OK " + order.Symbol + " at " + model.FormatPrice(orderCloseResult.ClosePrice) + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + To_str1(value) + " " + extraMessage + " ;Execution=" + To_str_ms(orderCloseResult.ExecutionTime) + " ms", DateTime.UtcNow);
				}
			}
			else
			{
				model.LogError(connector.ViewId() + " " + orderCloseResult.Error, DateTime.UtcNow);
				model.LogError("CLOSE FAILED " + order.Symbol + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + " " + extraMessage, DateTime.UtcNow);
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
			model.LogInfo("MODIFY OK " + order.Symbol + " sl to " + model.FormatPrice(num) + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + " " + extraMessage + " ;Execution=" + To_str_ms(orderModifyResult.ExecutionTime) + " ms", DateTime.UtcNow);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderModifyResult.Error, DateTime.UtcNow);
			model.LogError("MODIFY FAILED " + order.Symbol + ";Gap=" + To_str2(gap) + ";Price=" + model.FormatPrice(price) + " " + extraMessage, DateTime.UtcNow);
		}
		return num;
	}

	private static string To_str1(decimal value)
	{
		return value.ToString("F1", CultureInfo.InvariantCulture);
	}

	private static string To_str2(decimal value)
	{
		return value.ToString("F2", CultureInfo.InvariantCulture);
	}

	private static string ToStr2(decimal value)
	{
		return value.ToString("F2", CultureInfo.InvariantCulture);
	}

	private static string To_str_ms(TimeSpan span)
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
