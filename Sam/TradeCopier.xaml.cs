using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Connectors;
using Sam.Helpers;
using Sam.Logging;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;

namespace Sam;

public partial class TradeCopier : UserControl, ITradeTabInterface, IComponentConnector
{
	private class MappingItem
	{
		public string DestinationId { get; set; } = string.Empty;

		public int ErrorsCounter { get; set; }

		public DateTime WaitUntil { get; set; } = DateTime.MinValue;
	}

	private readonly Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private ManualResetEvent threadStop;

	private ManualResetEvent threadStopped;

	private readonly object loglock = new object();

	private ITradeTabEventsReceiver eventsReceiver;

	private IConnector fastConnector;

	private IConnector slowConnector;

	private string swLogPath;

	private FillPolicy slowConnectorFill;

	public TradeCopier(Guid connectorId)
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
		fast.InitializeProviderControl(model.Fast, showInternalProviders: false);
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
			threadStop = new ManualResetEvent(initialState: false);
			threadStopped = new ManualResetEvent(initialState: false);
			stopOrders.Begin();
			new Thread(ThreadProc).Start();
			State.TabsConfig.Save();
		}
	}

	public void Stop(bool wait)
	{
		if (model.Started)
		{
			threadStop.Set();
			if (wait)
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
			model.Fast.Parent = model;
			model.Slow.Parent = model;
			model.Fast.InitView();
			model.Slow.InitView();
			model.GapBuy = 0m;
			model.GapSell = 0m;
			using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
			fastConnector = connectorStartScope.Open(model.Fast, _connectorId, LogMessage);
			if (fastConnector == null)
			{
				model.LogError("Fast connector not found or not started", DateTime.UtcNow);
				((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
				{
					model.Started = false;
					model.FeederOk = false;
					State.TabsConfig.Save();
				}));
				return;
			}
			slowConnector = connectorStartScope.Open(model.Slow, _connectorId, LogMessage);
			if (slowConnector == null)
			{
				model.LogError("Slow connector not found or not started", DateTime.UtcNow);
				((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
				{
					model.Started = false;
					model.FeederOk = false;
					State.TabsConfig.Save();
				}));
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
			Dictionary<string, MappingItem> dictionary = new Dictionary<string, MappingItem>();
			List<string> list = new List<string>();
			bool flag = false;
			DateTime dateTime = DateTime.MinValue;
			bool flag2 = false;
			while (!threadStop.WaitOne(model.SleepMs))
			{
				decimal num = (decimal)(DateTime.UtcNow - model.Fast.Time).TotalMilliseconds;
				decimal num2 = (decimal)(DateTime.UtcNow - model.Slow.Time).TotalMilliseconds;
				model.FeederOk = fastConnector.IsLoggedIn() && num < 200000m && slowConnector.IsLoggedIn() && num2 < 200000m;
				if (!fastConnector.IsLoggedIn() || !slowConnector.IsLoggedIn())
				{
					if (!flag)
					{
						flag = true;
						dateTime = DateTime.UtcNow;
						flag2 = false;
					}
					if (!flag2 && (decimal)(DateTime.UtcNow - dateTime).TotalMilliseconds >= 10000m)
					{
						flag2 = true;
						LogWarning("Connection lost for more than 10 seconds, closing copied orders", DateTime.UtcNow);
						StrategyStopOrders.Close(null, slowConnector, model.Slow.Symbol, 0, 1, model.Slow.Bid, model.Slow.Ask, slowConnectorFill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, (from x in dictionary.Values
							select x.DestinationId into id
							where !string.IsNullOrEmpty(id)
							select id).ToHashSet());
						foreach (MappingItem value2 in dictionary.Values)
						{
							value2.DestinationId = string.Empty;
							value2.ErrorsCounter = 0;
							value2.WaitUntil = DateTime.MinValue;
						}
					}
				}
				else if (flag)
				{
					flag = false;
					dateTime = DateTime.MinValue;
					flag2 = false;
					LogInfo("Connection restored", DateTime.UtcNow);
				}
				_ = model.Fast.Bid;
				_ = model.Fast.Ask;
				decimal bid = model.Slow.Bid;
				decimal ask = model.Slow.Ask;
				model.Fast.CalculateViewSpread(model.Point);
				model.Slow.CalculateViewSpread(model.Point);
				List<OrderInformation> orders = fastConnector.GetOrders(model.Fast.Symbol, 0, 1);
				List<OrderInformation> orders2 = slowConnector.GetOrders(model.Slow.Symbol, 0, 1);
				list = dictionary.Keys.ToList();
				foreach (OrderInformation item in orders)
				{
					if (!dictionary.TryGetValue(item.Id, out var value))
					{
						value = new MappingItem();
						dictionary[item.Id] = value;
					}
					if (string.IsNullOrEmpty(value.DestinationId))
					{
						decimal lot = (lot = OpenOrderSettingsModelBase.RoundLot(item.Volume * model.Open.Lot, model.Slow.MinLot, model.Slow.LotStep));
						string text = null;
						bool flag3 = true;
						if (value.ErrorsCounter >= 3)
						{
							flag3 = false;
							if (DateTime.UtcNow >= value.WaitUntil)
							{
								flag3 = true;
								value.ErrorsCounter = 0;
							}
						}
						if (flag3)
						{
							if (item.Side == OrderSide.Buy)
							{
								text = OnBuySignal(model.Slow.Symbol, lot, ask);
							}
							else if (item.Side == OrderSide.Sell)
							{
								text = OnSellSignal(model.Slow.Symbol, lot, bid);
							}
							if (text != null)
							{
								value.DestinationId = text;
								value.ErrorsCounter = 0;
							}
							else
							{
								value.ErrorsCounter++;
								value.WaitUntil = DateTime.UtcNow.AddSeconds(3.0);
							}
						}
					}
					list.Remove(item.Id);
				}
				foreach (string item2 in list)
				{
					if (!dictionary.TryGetValue(item2, out var dest))
					{
						continue;
					}
					bool flag4 = true;
					OrderInformation orderInformation = orders2.FirstOrDefault((OrderInformation x) => x.Id == dest.DestinationId);
					if (orderInformation != null)
					{
						flag4 = false;
						bool flag5 = true;
						if (dest.ErrorsCounter >= 3)
						{
							flag5 = false;
							if (DateTime.UtcNow >= dest.WaitUntil)
							{
								flag5 = true;
								dest.ErrorsCounter = 0;
							}
						}
						if (flag5)
						{
							if (OnCloseSignal(orderInformation, (orderInformation.Side == OrderSide.Buy) ? bid : ask))
							{
								flag4 = true;
							}
							else
							{
								dest.ErrorsCounter++;
								dest.WaitUntil = DateTime.UtcNow.AddSeconds(3.0);
							}
						}
					}
					if (flag4)
					{
						dictionary.Remove(item2);
					}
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
			}
			slowConnector.Tick -= SlowConnector_Tick;
			fastConnector.Tick -= FastConnector_Tick;
			slowConnector.LoggedIn -= SlowConnector_LoggedIn;
			fastConnector.LoggedIn -= FastConnector_LoggedIn;
			if (stopOrders.CloseRequested)
			{
				StrategyStopOrders.Close(stopOrders, slowConnector, model.Slow.Symbol, 0, 1, model.Slow.Bid, model.Slow.Ask, slowConnectorFill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, (from x in dictionary.Values
					select x.DestinationId into id
					where !string.IsNullOrEmpty(id)
					select id).ToHashSet());
			}
			ConnectorsFactory.Current.Release(slowConnector, model.Slow.CacheKey, LogMessage);
			ConnectorsFactory.Current.Release(fastConnector, model.Fast.CacheKey, LogMessage);
		}
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			threadStopped.Set();
			stopOrders.Running = false;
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

	private static int GetMs(DateTime begin0)
	{
		return (int)(DateTime.UtcNow - begin0).TotalMilliseconds;
	}

	protected string OnBuySignal(string symbol, decimal lot, decimal price)
	{
		DateTime utcNow = DateTime.UtcNow;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		string text = "BUY " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price);
		if (model.AllowEMail)
		{
			EMailSender.Push("Westernpips Private 7 " + model.Title + " signal", text, State.OptionsConfig.Smtp.Clone()).ConfigureAwait(continueOnCapturedContext: false);
		}
		model.LogInfo(text, DateTime.UtcNow);
		OrderOpenResult orderOpenResult = slowConnector.Open(new OrderOpenRequest
		{
			Fill = slowConnectorFill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Buy,
			Magic = 0,
			Slippage = model.Slippage,
			Track = 1,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			decimal value = -(orderOpenResult.OpenPrice - price) / model.Point;
			model.LogInfo("BUY OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms; Execution2=" + GetMs(utcNow) + " ms", DateTime.UtcNow);
			return orderOpenResult.Id;
		}
		model.LogError(slowConnector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
		model.LogInfo("BUY FAILED " + symbol + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		return null;
	}

	protected string OnSellSignal(string symbol, decimal lot, decimal price)
	{
		DateTime utcNow = DateTime.UtcNow;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		string text = "SELL " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price);
		model.LogInfo(text, DateTime.UtcNow);
		if (model.AllowEMail)
		{
			EMailSender.Push("Westernpips Private 7 " + model.Title + " signal", text, State.OptionsConfig.Smtp.Clone()).ConfigureAwait(continueOnCapturedContext: false);
		}
		OrderOpenResult orderOpenResult = slowConnector.Open(new OrderOpenRequest
		{
			Fill = slowConnectorFill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Sell,
			Magic = 0,
			Slippage = model.Slippage,
			Track = 1,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			decimal value = -(price - orderOpenResult.OpenPrice) / model.Point;
			model.LogInfo("SELL OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms; Execution2=" + GetMs(utcNow) + " ms", DateTime.UtcNow);
			return orderOpenResult.Id;
		}
		model.LogError(slowConnector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
		model.LogInfo("SELL FAILED " + symbol + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		return null;
	}

	public bool OnCloseSignal(OrderInformation order, decimal price)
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
		model.LogInfo("CLOSE " + order.Symbol + " " + ToStr2(order.Volume) + " signal received at " + model.FormatPrice(price), DateTime.UtcNow);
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
				model.LogInfo("CLOSE OK " + order.Symbol + " at " + model.FormatPrice(orderCloseResult.ClosePrice) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + " ;Execution=" + ToStrMs(orderCloseResult.ExecutionTime) + " ms", DateTime.UtcNow);
			}
			return true;
		}
		model.LogError(slowConnector.ViewId() + " " + orderCloseResult.Error, DateTime.UtcNow);
		model.LogError("CLOSE FAILED " + order.Symbol + ";Gap=;Price=" + model.FormatPrice(price), DateTime.UtcNow);
		return false;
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
	}}
