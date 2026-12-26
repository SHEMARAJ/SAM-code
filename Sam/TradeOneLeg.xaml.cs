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

public partial class TradeOneLeg : UserControl, ITradeTabInterface, IComponentConnector
{
	private sealed class CloseDelayState
	{
		public DateTime AllowedCloseTime { get; init; }

		public int MinOrderTimeSec { get; init; }

		public int RandomDelaySec { get; init; }

		public bool RandomizedClosure { get; init; }

		public string PendingCloseSignal { get; set; }

		public string TimeCloseSignal
		{
			get
			{
				if (!RandomizedClosure)
				{
					return "by MIN ORDER TIME";
				}
				return "by RANDOMIZED CLOSURE";
			}
		}
	}

	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private readonly HashSet<string> openedIds = new HashSet<string>();

	private TabModel model;

	private ITradeTabEventsReceiver eventsReceiver;

	private ManualResetEvent threadStop;

	private ManualResetEvent threadStopped;

	private IConnector fastConnector;

	private IConnector slowConnector;

	private ExecutionControl executionControl;

	private readonly SignalsControl signalsControl = new SignalsControl();

	private FillPolicy slowConnectorFill;

	private string swDebugPath;

	private string swQuotesPath;

	private FileStream fsData;

	private DateTime lastOpenCloseTime;

	private decimal slippageAtOpenPt;

	private DoubleTimeValue[] chartValues;

	private ChartGroup.InternalChart chartPrice;

	private ChartGroup.InternalChart chartGap;

	private int chartFastBidFlow;

	private int chartSlowBidFlow;

	private int chartFastAskFlow;

	private int chartSlowAskFlow;

	private int chartGapBuyFlow;

	private int chartGapSellFlow;

	private readonly Dictionary<string, CloseDelayState> closeDelayStateByOrderId = new Dictionary<string, CloseDelayState>();

	private readonly object randomizedCloseLock = new object();

	private readonly Random randomizedCloseRandom = new Random();

	public TradeOneLeg(Guid connectorId)
	{
		_connectorId = connectorId;
		InitializeComponent();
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
			openedIds.Clear();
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

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			signalsControl.Start();
			bool flag = true;
			model.Fast.Parent = model;
			model.Slow.Parent = model;
			model.Fast.InitView();
			model.Slow.InitView();
			model.GapBuy = 0m;
			model.GapSell = 0m;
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
			if (fastConnector == null)
			{
				model.LogError("Fast connector not found or not started", DateTime.UtcNow);
				executionControl.StopExternalProvider(_connectorId);
				return;
			}
			slowConnector = connectorStartScope.Open(model.Slow, _connectorId, LogMessage);
			if (slowConnector == null)
			{
				model.LogError("Slow connector not found or not started", DateTime.UtcNow);
				executionControl.StopExternalProvider(_connectorId);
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
				File.AppendAllText(swDebugPath, "GapBuy;GapSell;FastCoef;Position;AvBid;AvAsk;Spread;SpreadK;MinLev;MinLevClose;FixTp;FixSl;TrailSl;FastSpread;dTFast;tpsFast;dTSlow;tpsSlow;\r\n");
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
				fsData = new FileStream(path + "\\" + text2 + ".1leg", FileMode.Create);
			}
			FactoryClient factoryClient = new FactoryClient("Private7.1Leg", model);
			ICloudOneLegStrategy strategy = factoryClient.CreateStrategy((ICloudStrategyFactory x) => x.CreateOneLeg(new TradeModelBase()), model.LogError);
			lastOpenCloseTime = DateTime.UtcNow;
			lock (randomizedCloseLock)
			{
				closeDelayStateByOrderId.Clear();
			}
			while (!threadStop.WaitOne(model.SleepMs))
			{
				executionControl.ProcessExternalProvider(slowConnectorFill, threadStop);
				decimal num = (decimal)(DateTime.UtcNow - model.Fast.Time).TotalMilliseconds;
				decimal num2 = (decimal)(DateTime.UtcNow - model.Slow.Time).TotalMilliseconds;
				model.FeederOk = fastConnector.IsLoggedIn() && num < 200000m && slowConnector.IsLoggedIn() && num2 < 200000m;
				decimal fastBid = model.Fast.Bid;
				decimal fastAsk = model.Fast.Ask;
				decimal slowBid = model.Slow.Bid;
				decimal slowAsk = model.Slow.Ask;
				if (strategy == null || !strategy.Tick(model.FeederOk, fastBid, fastAsk, slowBid, slowAsk, slowConnector.Equity))
				{
					continue;
				}
				model.Fast.CalculateViewSpread(model.Point);
				model.Slow.CalculateViewSpread(model.Point);
				model.GapSell = strategy.GapSell;
				model.GapBuy = strategy.GapBuy;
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
					File.AppendAllText(swQuotesPath, DateTime.UtcNow.ToString("HH:mm:ss.ffffff") + ";" + model.Fast.Time.ToString("HH:mm:ss.ffffff") + ";" + model.FormatPrice(fastBid) + ";" + model.FormatPrice(fastAsk) + ";" + model.FormatPrice(slowBid) + ";" + model.FormatPrice(slowAsk) + ";" + ToStr2(strategy.GapBuy) + ";" + ToStr2(strategy.GapSell) + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Fast.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";" + model.Slow.TpsCalculator.ToDebugString() + ";\r\n");
				}
				List<OrderInformation> orders = slowConnector.GetOrders(model.Slow.Symbol, model.Magic, 1);
				OrderInformation orderInformation = orders.FirstOrDefault();
				CleanupCloseTimeState(orders);
				decimal profit = 0m;
				if (orderInformation == null)
				{
					strategy.TrailSl = null;
					model.Slow.Volume = 0m;
					lock (randomizedCloseLock)
					{
						closeDelayStateByOrderId.Clear();
					}
				}
				else
				{
					profit = ((orderInformation.Side == OrderSide.Buy) ? (slowBid - orderInformation.OpenPrice) : (orderInformation.OpenPrice - slowAsk));
					model.Slow.Volume = orderInformation.Volume * (decimal)orders.Count;
				}
				model.Fast.Balance = fastConnector.Equity;
				model.Slow.Balance = slowConnector.Equity;
				model.Fast.PingMs = fastConnector.PingMs;
				model.Slow.PingMs = slowConnector.PingMs;
				model.DashCurrentTime = DateTime.UtcNow;
				model.DashSchedulerAction = model.CurrentSchedulerAction;
				if (slowConnector != null && slowConnector.Equity.HasValue)
				{
					model.DashLiveEquity = (double)slowConnector.Equity.Value;
				}
				if (strategy.StopEquity)
				{
					if (flag)
					{
						model.LogError("Equity drawdown reached. Trading stopped.", DateTime.UtcNow);
					}
					flag = false;
				}
				if (orderInformation == null)
				{
					int tradeDirection = signalsControl.GetTradeDirection();
					if (tradeDirection == 0 && (!((DateTime.UtcNow - lastOpenCloseTime).TotalMilliseconds >= 1500.0) || !OpenOrderSettingsModelBase.IsInStartEndSpan(DateTime.UtcNow, strategy.StartTime, strategy.EndTime)))
					{
						continue;
					}
					decimal lot = model.Open.Lot;
					if (model.Open.RiskPercent > 0m && slowConnector.Equity.HasValue)
					{
						lot = OpenOrderSettingsModelBase.CalculateDynamicLot(slowConnector.Equity.Value, model.Open.RiskPercent, model.Slow.MinLot, model.Slow.LotStep);
					}
					bool flag2 = true;
					if (tradeDirection == 0 && (!(model.Fast.TpsCalculator.IsAbove(model.Open.MinimumTPS) & flag2) || !executionControl.CanOpen()))
					{
						continue;
					}
					int num3 = ((tradeDirection != 0) ? tradeDirection : strategy.GetTradeDirection(model.AllowOpenLong, model.AllowOpenShort));
					if (num3 > 0)
					{
						model.DashSignals++;
						if (model.Open.NTrades > 1)
						{
							MyParallel.Invoke(model.Open.NTrades, () =>
							{
								OnBuySignal(strategy.FastSpread, model.Slow.Symbol, lot, slowAsk, strategy.GapBuy);
							});
						}
						else
						{
							OnBuySignal(strategy.FastSpread, model.Slow.Symbol, lot, slowAsk, strategy.GapBuy);
						}
					}
					else
					{
						if (num3 >= 0)
						{
							continue;
						}
						model.DashSignals++;
						if (model.Open.NTrades > 1)
						{
							MyParallel.Invoke(model.Open.NTrades, () =>
							{
								OnSellSignal(strategy.FastSpread, model.Slow.Symbol, lot, slowBid, strategy.GapSell);
							});
						}
						else
						{
							OnSellSignal(strategy.FastSpread, model.Slow.Symbol, lot, slowBid, strategy.GapSell);
						}
					}
					continue;
				}
				DateTime slowCurrentTime = slowConnector.CurrentTime();
				bool closeSignal = signalsControl.GetCloseSignal();
				bool closeByCondition = closeSignal || strategy.CheckCloseConditions(orderInformation.Side == OrderSide.Buy, slowCurrentTime, orderInformation.OpenTime, orderInformation.OpenPrice, profit, slippageAtOpenPt);
				string text3 = (closeSignal ? "Manual" : strategy.CloseSignal);
				bool flag3 = false;
				if (!closeByCondition)
				{
					lock (randomizedCloseLock)
					{
						flag3 = orders.Any((OrderInformation x) => x != null && !string.IsNullOrEmpty(x.Id) && closeDelayStateByOrderId.TryGetValue(x.Id, out var value) && !string.IsNullOrEmpty(value.PendingCloseSignal));
					}
				}
				string closeSignal2;
				if (orders.Count > 1)
				{
					string requestedCloseSignal = (closeByCondition ? (text3 + " multi") : string.Empty);
					decimal requestedCloseGap = ((orderInformation.Side == OrderSide.Buy) ? strategy.GapBuy : strategy.GapSell);
					MyParallel.For(0, orders.Count, (int no) =>
					{
						OrderInformation orderInformation2 = orders[no];
						if (TryGetCloseSignalAfterDelay(orderInformation2, slowCurrentTime, closeByCondition, requestedCloseSignal, out var closeSignal3))
						{
							decimal gap2 = (closeByCondition ? requestedCloseGap : ((orderInformation2.Side == OrderSide.Buy) ? strategy.GapBuy : strategy.GapSell));
							OnCloseSignal(strategy.FastSpread, orderInformation2, slowBid, gap2, closeSignal3);
						}
					});
				}
				else if (TryGetCloseSignalAfterDelay(orderInformation, slowCurrentTime, closeByCondition, text3, out closeSignal2))
				{
					decimal gap = ((orderInformation.Side == OrderSide.Buy) ? strategy.GapBuy : strategy.GapSell);
					OnCloseSignal(strategy.FastSpread, orderInformation, slowBid, gap, closeSignal2);
				}
				if (closeByCondition || flag3)
				{
					continue;
				}
				bool flag4 = false;
				decimal num4 = 0m;
				if (model.Close.RealTp)
				{
					num4 = strategy.RealTakeProfitPrice;
					if (num4 != orderInformation.TakeProfit)
					{
						flag4 = true;
					}
				}
				decimal num5 = 0m;
				if (model.Close.RealSl)
				{
					num5 = strategy.RealStopLossPrice;
					if (num5 != orderInformation.StopLoss)
					{
						flag4 = true;
					}
				}
				if (flag4)
				{
					slowConnector.Modify(new OrderModifyRequest
					{
						Fill = slowConnectorFill,
						CancelToken = threadStop,
						Symbol = orderInformation.Symbol,
						OrderId = orderInformation.Id,
						Side = orderInformation.Side,
						SlPrice = num5,
						TpPrice = num4
					});
				}
			}
			slowConnector.Tick -= SlowConnector_Tick;
			fastConnector.Tick -= FastConnector_Tick;
			slowConnector.LoggedIn -= SlowConnector_LoggedIn;
			fastConnector.LoggedIn -= FastConnector_LoggedIn;
			if (stopOrders.CloseRequested)
			{
				StrategyStopOrders.Close(stopOrders, slowConnector, model.Slow.Symbol, model.Magic, 1, model.Slow.Bid, model.Slow.Ask, slowConnectorFill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, openedIds);
			}
			ConnectorsFactory.Current.Release(slowConnector, model.Slow.CacheKey, LogMessage);
			ConnectorsFactory.Current.Release(fastConnector, model.Fast.CacheKey, LogMessage);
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

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private void OnSlowLogin()
	{
		slowConnectorFill = model.Open.Fill.FromBase();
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

	protected void OnBuySignal(decimal fastSpread, string symbol, decimal lot, decimal price, decimal gap)
	{
		slippageAtOpenPt = 0m;
		DateTime utcNow = DateTime.UtcNow;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		string text = "BUY " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price) + ", fastSpread=" + ToStr2(fastSpread);
		if (model.AllowEMail)
		{
			EMailSender.Push("Westernpips Private 7 " + model.Title + " signal", text, State.OptionsConfig.Smtp.Clone()).ConfigureAwait(continueOnCapturedContext: false);
		}
		model.LogInfo(text, DateTime.UtcNow);
		if (model.Open.OpenTimerMs > 0)
		{
			model.LogInfo("Wait " + model.Open.OpenTimerMs + " ms", DateTime.UtcNow);
			threadStop.WaitOne(model.Open.OpenTimerMs);
		}
		OrderOpenResult orderOpenResult = slowConnector.Open(new OrderOpenRequest
		{
			Fill = slowConnectorFill,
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
			decimal value = (slippageAtOpenPt = -(orderOpenResult.OpenPrice - price) / model.Point);
			model.LogInfo("BUY OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms; Execution2=" + GetMs(utcNow) + " ms", DateTime.UtcNow);
			executionControl.RegisterExecutionTime((int)orderOpenResult.ExecutionTime.TotalMilliseconds);
		}
		else
		{
			model.LogError(slowConnector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("BUY FAILED " + symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		}
		lastOpenCloseTime = DateTime.UtcNow;
	}

	protected void OnSellSignal(decimal fastSpread, string symbol, decimal lot, decimal price, decimal gap)
	{
		slippageAtOpenPt = 0m;
		DateTime utcNow = DateTime.UtcNow;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		string text = "SELL " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price) + ", fastSpread=" + ToStr2(fastSpread);
		model.LogInfo(text, DateTime.UtcNow);
		if (model.AllowEMail)
		{
			EMailSender.Push("Westernpips Private 7 " + model.Title + " signal", text, State.OptionsConfig.Smtp.Clone()).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (model.Open.OpenTimerMs > 0)
		{
			model.LogInfo("Wait " + model.Open.OpenTimerMs + " ms", DateTime.UtcNow);
			threadStop.WaitOne(model.Open.OpenTimerMs);
		}
		OrderOpenResult orderOpenResult = slowConnector.Open(new OrderOpenRequest
		{
			Fill = slowConnectorFill,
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
			decimal value = (slippageAtOpenPt = -(price - orderOpenResult.OpenPrice) / model.Point);
			model.LogInfo("SELL OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms; Execution2=" + GetMs(utcNow) + " ms", DateTime.UtcNow);
			executionControl.RegisterExecutionTime((int)orderOpenResult.ExecutionTime.TotalMilliseconds);
		}
		else
		{
			model.LogError(slowConnector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("SELL FAILED " + symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		}
		lastOpenCloseTime = DateTime.UtcNow;
	}

	public void OnCloseSignal(decimal fastSpread, OrderInformation order, decimal price, decimal gap, string closeSignal)
	{
		_ = DateTime.UtcNow;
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
		model.LogInfo("CLOSE " + order.Symbol + " " + ToStr2(order.Volume) + " signal received at " + model.FormatPrice(price) + ", fastSpread=" + ToStr2(fastSpread), DateTime.UtcNow);
		OrderCloseResult orderCloseResult = slowConnector.Close(new OrderCloseRequest
		{
			Fill = slowConnectorFill,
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
				model.LogInfo("CLOSE OK " + order.Symbol + " at " + model.FormatPrice(orderCloseResult.ClosePrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + " " + closeSignal + " ;Execution=" + ToStrMs(orderCloseResult.ExecutionTime) + " ms", DateTime.UtcNow);
				executionControl.RegisterExecutionTime((int)orderCloseResult.ExecutionTime.TotalMilliseconds);
			}
		}
		else
		{
			model.LogError(slowConnector.ViewId() + " " + orderCloseResult.Error, DateTime.UtcNow);
			model.LogError("CLOSE FAILED " + order.Symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + " " + closeSignal, DateTime.UtcNow);
		}
		lastOpenCloseTime = DateTime.UtcNow;
	}

	private bool TryGetCloseSignalAfterDelay(OrderInformation order, DateTime currentTime, bool closeRequested, string requestedCloseSignal, out string closeSignal)
	{
		closeSignal = string.Empty;
		if (order == null || string.IsNullOrEmpty(order.Id))
		{
			return false;
		}
		lock (randomizedCloseLock)
		{
			CloseDelayState value;
			if (closeRequested)
			{
				value = GetOrCreateCloseDelayState(order, currentTime);
				if (!string.IsNullOrEmpty(requestedCloseSignal) && string.IsNullOrEmpty(value.PendingCloseSignal))
				{
					value.PendingCloseSignal = requestedCloseSignal;
				}
			}
			else if (!closeDelayStateByOrderId.TryGetValue(order.Id, out value) || string.IsNullOrEmpty(value.PendingCloseSignal))
			{
				return false;
			}
			if (currentTime < value.AllowedCloseTime)
			{
				return false;
			}
			closeSignal = ((!string.IsNullOrEmpty(value.PendingCloseSignal)) ? value.PendingCloseSignal : value.TimeCloseSignal);
			return true;
		}
	}

	private CloseDelayState GetOrCreateCloseDelayState(OrderInformation order, DateTime currentTime)
	{
		if (!closeDelayStateByOrderId.TryGetValue(order.Id, out var value))
		{
			int num = Math.Max(0, model.Open.MinOrderTimeSec);
			int num2 = 0;
			bool randomizedClosure = model.Close.RandomizedClosure;
			if (randomizedClosure)
			{
				int num3 = Math.Max(0, model.Close.RandomizedClosureFromSec);
				int num4 = Math.Max(0, model.Close.RandomizedClosureToSec);
				if (num4 < num3)
				{
					int num5 = num3;
					num3 = num4;
					num4 = num5;
				}
				num2 = randomizedCloseRandom.Next(num3, num4 + 1);
			}
			value = new CloseDelayState
			{
				AllowedCloseTime = order.OpenTime.AddSeconds(num + num2),
				MinOrderTimeSec = num,
				RandomDelaySec = num2,
				RandomizedClosure = randomizedClosure
			};
			closeDelayStateByOrderId[order.Id] = value;
			model.LogInfo("Close time initialized for order " + order.Id + ": OpenTime=" + order.OpenTime.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "; MinOrderTime=" + value.MinOrderTimeSec + " sec; RandomDelay=" + value.RandomDelaySec + " sec; AllowedCloseTime=" + value.AllowedCloseTime.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "; CurrentTime=" + currentTime.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "; UtcNow=" + DateTime.UtcNow.ToString("yyyy.MM.dd HH:mm:ss.ffffff"), DateTime.UtcNow);
		}
		return value;
	}

	private void CleanupCloseTimeState(List<OrderInformation> orders)
	{
		lock (randomizedCloseLock)
		{
			HashSet<string> hashSet = (from x in orders
				where !string.IsNullOrEmpty(x.Id)
				select x.Id).ToHashSet();
			foreach (string item in closeDelayStateByOrderId.Keys.ToList())
			{
				if (!hashSet.Contains(item))
				{
					closeDelayStateByOrderId.Remove(item);
				}
			}
		}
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

	private void SaveData(byte[] data)
	{
		fsData.Write(data, 0, data.Length);
	}

	private static int GetMs(DateTime begin0)
	{
		return (int)(DateTime.UtcNow - begin0).TotalMilliseconds;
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

	private void BuClone_Click(object sender, RoutedEventArgs e)
	{
		eventsReceiver.OnTradeTabEvent(new TradeTabCloneEvent(model));
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		if (model.Slow == null || string.IsNullOrWhiteSpace(model.Slow.Name) || model.Slow.Name == "Unknown")
		{
			new MessageWindow("Provider is not selected.", MessageWindowType.Error).ShowDialog();
		}
		else
		{
			Start();
		}
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		stopOrders.CloseRequested = true;
		Stop(wait: false);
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
