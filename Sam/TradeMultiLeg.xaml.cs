using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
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

public partial class TradeMultiLeg : UserControl, ITradeTabInterface, IComponentConnector
{
	public enum TradingState
	{
		Initial,
		WaitOpenGap,
		OpeningGap,
		WaitCloseGap,
		ClosingGap
	}

	public class ConnectorInfo
	{
		internal readonly ConcurrentBag<(int Track, string Id)> OpenedTickets = new ConcurrentBag<(int, string)>();

		public IConnector Connector { get; set; }

		public ProviderModel Info { get; set; }

		public OrdersStatistic Stat { get; set; }
	}

	private Guid _connectorId;

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private readonly List<ConnectorInfo> connectors = new List<ConnectorInfo>();

	private readonly List<ConnectorInfo> positions = new List<ConnectorInfo>();

	private readonly List<TradingState> states = new List<TradingState>();

	private readonly List<DateTime> times = new List<DateTime>();

	private TabModel model;

	private ManualResetEvent threadStop;

	private ManualResetEvent threadStopped;

	private TradingState mode;

	private readonly object quoteLock = new object();

	private int viewCounter;

	private ITradeTabEventsReceiver eventsReceiver;

	public TradeMultiLeg(Guid connectorId)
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
		model.LogError = LogError;
		model.LogInfo = LogInfo;
		model.LogWarning = LogWarning;
		model.LogClear = LogClear;
		EnableAddRemoveButtons();
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
		fast.RestoreNullCombo(cm);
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

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			mode = TradingState.Initial;
			model.Fast.Bid = 0m;
			model.Fast.Ask = 0m;
			model.Fast.Time = DateTime.MinValue;
			model.Fast.Volume = 0m;
			model.Fast.Balance = null;
			model.Fast.PingMs = null;
			model.Slow.Bid = 0m;
			model.Slow.Ask = 0m;
			model.Slow.Time = DateTime.MinValue;
			model.Slow.Volume = 0m;
			model.Slow.Balance = null;
			model.Slow.PingMs = null;
			model.GapBuy = 0m;
			model.GapSell = 0m;
			connectors.Clear();
			positions.Clear();
			using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
			foreach (ProviderModel provider in model.Providers)
			{
				provider.Parent = model;
				ConnectorInfo connectorInfo = new ConnectorInfo
				{
					Info = provider,
					Connector = connectorStartScope.Open(provider, _connectorId, LogMessage)
				};
				if (connectorInfo.Connector == null)
				{
					model.LogError("Connector not found or not started", DateTime.UtcNow);
					return;
				}
				connectorInfo.Connector.Tick += Connector_Tick;
				connectorInfo.Connector.LoggedIn += Connector_LoggedIn;
				connectorStartScope.RememberEvents(connectorInfo.Connector, Connector_Tick, Connector_LoggedIn);
				connectors.Add(connectorInfo);
			}
			connectorStartScope.Commit();
			model.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
			while (!threadStop.WaitOne(100))
			{
				bool flag = true;
				foreach (ConnectorInfo connector in connectors)
				{
					if (!connector.Connector.IsLoggedIn())
					{
						flag = false;
					}
				}
				if (flag)
				{
					model.LogInfo(model.Title + " logged in OK.", DateTime.UtcNow);
					break;
				}
			}
			if (!threadStop.WaitOne(0))
			{
				foreach (ConnectorInfo connector2 in connectors)
				{
					if (connector2.Connector.IsLoggedIn())
					{
						OnConnectorLogin(connector2.Connector);
					}
				}
			}
			if (connectors.Count < 2)
			{
				model.LogError("Please, Add more brokers (minimum 2) for trade Multi Leg Spread Arbitrage Algorithm", DateTime.UtcNow);
			}
			TimeSpan start = model.Open.StartTimeSpan();
			TimeSpan stop = model.Open.EndTimeSpan();
			while (!threadStop.WaitOne(model.SleepMs))
			{
				bool feederOk = true;
				foreach (ConnectorInfo connector3 in connectors)
				{
					connector3.Info.MaxMinState = ProviderMaxMinState.None;
					connector3.Info.MultiLegProfit = 0m;
					connector3.Info.MultiLegGap = 0m;
					decimal num = (decimal)(DateTime.UtcNow - connector3.Info.Time).TotalMilliseconds;
					if (!connector3.Connector.IsLoggedIn() || num > 200000m)
					{
						feederOk = false;
					}
					if (connector3.Info.Bid == 0m || connector3.Info.Ask == 0m)
					{
						feederOk = false;
					}
				}
				model.FeederOk = feederOk;
				if (!model.FeederOk)
				{
					continue;
				}
				int num2 = -1;
				int num3 = -1;
				lock (quoteLock)
				{
					decimal num4 = -1m;
					for (int i = 0; i < connectors.Count; i++)
					{
						if (connectors[i].Info.Bid > num4 && !positions.Contains(connectors[i]))
						{
							num4 = connectors[i].Info.Bid;
							num2 = i;
						}
					}
					if (num2 >= 0)
					{
						connectors[num2].Info.MaxMinState = ProviderMaxMinState.Max;
						decimal num5 = decimal.MaxValue;
						for (int j = 0; j < connectors.Count; j++)
						{
							if (j != num2 && connectors[j].Info.Ask < num5 && !positions.Contains(connectors[j]))
							{
								num5 = connectors[j].Info.Ask;
								num3 = j;
							}
						}
						if (num3 >= 0)
						{
							connectors[num3].Info.MaxMinState = ProviderMaxMinState.Min;
						}
					}
				}
				bool flag2 = false;
				for (int k = 0; k < connectors.Count; k++)
				{
					connectors[k].Stat = new OrdersStatistic(connectors[k].Connector.GetOrders(connectors[k].Info.Symbol, model.Magic, k + 1), connectors[k].Info.Bid, connectors[k].Info.Ask);
					connectors[k].Info.Volume = connectors[k].Stat.Volume;
					if (connectors[k].Stat.OrdersCount > 0)
					{
						flag2 = true;
					}
					if (k == 0)
					{
						model.Fast.Ask = connectors[k].Info.Ask;
						model.Fast.Bid = connectors[k].Info.Bid;
						model.Fast.Volume = connectors[k].Info.Volume;
						model.Fast.Time = connectors[k].Info.Time;
						model.Fast.Balance = connectors[k].Info.Balance;
						model.Fast.PingMs = connectors[k].Info.PingMs;
					}
					if (k == 1)
					{
						model.Slow.Ask = connectors[k].Info.Ask;
						model.Slow.Bid = connectors[k].Info.Bid;
						model.Slow.Volume = connectors[k].Info.Volume;
						model.Slow.Time = connectors[k].Info.Time;
						model.Slow.Balance = connectors[k].Info.Balance;
						model.Slow.PingMs = connectors[k].Info.PingMs;
					}
				}
				decimal minimumLevel = model.Open.MinimumLevel;
				decimal minimumLevelClose = model.Close.MinimumLevelClose;
				decimal fixTP = model.Close.FixTP;
				decimal fixSL = model.Close.FixSL;
				if (mode == TradingState.Initial)
				{
					if (!flag2)
					{
						mode = TradingState.WaitOpenGap;
						positions.Clear();
						continue;
					}
					MyParallel.For(0, connectors.Count, (int index3) =>
					{
						if (connectors[index3].Stat.OrdersCount > 0)
						{
							Close(connectors[index3].Connector, connectors[index3].Stat.Orders[0], (connectors[index3].Stat.Orders[0].Side == OrderSide.Buy) ? connectors[index3].Info.Bid : connectors[index3].Info.Ask, 0m, "initial close");
						}
					});
					continue;
				}
				decimal num6 = 0m;
				if (num3 >= 0 && num2 >= 0)
				{
					num6 = (connectors[num2].Info.Bid - connectors[num3].Info.Ask) / model.Point;
					connectors[num3].Info.MultiLegGap = num6;
					connectors[num2].Info.MultiLegGap = num6;
					if ((model.AllowOpenLong || model.AllowOpenShort) && num6 >= minimumLevel && OpenOrderSettingsModelBase.IsInStartEndSpan(DateTime.UtcNow, start, stop))
					{
						positions.Add(connectors[num3]);
						positions.Add(connectors[num2]);
						states.Add(TradingState.OpeningGap);
						states.Add(TradingState.OpeningGap);
						times.Add(DateTime.UtcNow);
						times.Add(DateTime.UtcNow);
						connectors[num3].Info.MultiLegOperationGap = num6;
						connectors[num2].Info.MultiLegOperationGap = num6;
						model.LogInfo("Open signal received gap=" + ToStr2(num6) + "; buy on " + connectors[num3].Info.Name + " vs sell on " + connectors[num2].Info.Name, DateTime.UtcNow);
					}
				}
				model.GapBuy = num6;
				model.GapSell = num6;
				int i2;
				for (i2 = 0; i2 < positions.Count; i2 += 2)
				{
					int num7 = positions[i2].Stat.OrdersCount + positions[i2 + 1].Stat.OrdersCount;
					decimal num8 = positions[i2].Stat.Profit + positions[i2 + 1].Stat.Profit;
					decimal num9 = (positions[i2].Info.Ask - positions[i2].Info.Bid + positions[i2 + 1].Info.Ask - positions[i2 + 1].Info.Bid) / model.Point;
					num6 = (positions[i2 + 1].Info.Bid - positions[i2].Info.Ask) / model.Point;
					positions[i2].Info.MultiLegGap = num6;
					positions[i2 + 1].Info.MultiLegGap = num6;
					ProviderModel info = positions[i2].Info;
					decimal multiLegProfit = (positions[i2 + 1].Info.MultiLegProfit = num8 / model.Point);
					info.MultiLegProfit = multiLegProfit;
					if (states[i2] == TradingState.OpeningGap)
					{
						if (num7 >= 2)
						{
							List<TradingState> list = states;
							int index = i2;
							TradingState value = (states[i2 + 1] = TradingState.WaitCloseGap);
							list[index] = value;
							List<DateTime> list2 = times;
							int index2 = i2;
							DateTime value2 = (times[i2 + 1] = DateTime.UtcNow);
							list2[index2] = value2;
							continue;
						}
						MyParallel.Invoke(() =>
						{
							if (positions[i2 + 1].Stat.OrdersCount == 0)
							{
								Sell(positions[i2 + 1], positions[i2 + 1].Info.Symbol, positions[i2 + 1].Info.MultiLegOpenVolume, positions[i2 + 1].Info.Bid, positions[i2 + 1].Info.MultiLegOperationGap, i2 + 2);
							}
						}, () =>
						{
							if (positions[i2].Stat.OrdersCount == 0)
							{
								Buy(positions[i2], positions[i2].Info.Symbol, positions[i2].Info.MultiLegOpenVolume, positions[i2].Info.Ask, positions[i2].Info.MultiLegOperationGap, i2 + 1);
							}
						});
					}
					else if (states[i2] == TradingState.WaitCloseGap)
					{
						bool flag3 = (DateTime.UtcNow - times[i2]).TotalSeconds >= (double)model.Open.MinOrderTimeSec;
						if (model.Close.CloseTimerSec > 0 && (DateTime.UtcNow - times[i2]).TotalSeconds >= (double)model.Close.CloseTimerSec)
						{
							states[i2] = TradingState.ClosingGap;
							model.LogInfo("Close signal received by TIMER  on " + positions[i2].Info.Name + " vs " + positions[i2 + 1].Info.Name, DateTime.UtcNow);
						}
						if (states[i2] != TradingState.ClosingGap && model.Close.MinimumLevelClose != 0m && ((num6 <= -minimumLevelClose) & flag3))
						{
							states[i2] = TradingState.ClosingGap;
							model.LogInfo("Close signal received gap=" + ToStr2(num6) + " on " + positions[i2].Info.Name + " vs " + positions[i2 + 1].Info.Name, DateTime.UtcNow);
						}
						if (states[i2] != TradingState.ClosingGap)
						{
							if ((num8 >= fixTP * model.Point) & flag3)
							{
								states[i2] = TradingState.ClosingGap;
								model.LogInfo("Close signal received by TP on " + positions[i2].Info.Name + " vs " + positions[i2 + 1].Info.Name, DateTime.UtcNow);
							}
							else if (num8 <= (-fixSL - num9) * model.Point)
							{
								states[i2] = TradingState.ClosingGap;
								model.LogInfo("Close signal received by SL on " + positions[i2].Info.Name + " vs " + positions[i2 + 1].Info.Name, DateTime.UtcNow);
							}
						}
						if (states[i2] == TradingState.ClosingGap)
						{
							positions[i2].Info.MultiLegOperationGap = num6;
							positions[i2 + 1].Info.MultiLegOperationGap = num6;
						}
					}
					else
					{
						if (states[i2] != TradingState.ClosingGap)
						{
							continue;
						}
						if (num7 == 0)
						{
							positions.RemoveAt(i2 + 1);
							positions.RemoveAt(i2);
							states.RemoveAt(i2 + 1);
							states.RemoveAt(i2);
							times.RemoveAt(i2 + 1);
							times.RemoveAt(i2);
							break;
						}
						MyParallel.For(i2, 2, (int pos) =>
						{
							if (positions[pos].Stat.OrdersCount > 0)
							{
								Close(positions[pos].Connector, positions[pos].Stat.Orders[0], (positions[pos].Stat.Orders[0].Side == OrderSide.Buy) ? positions[pos].Info.Bid : positions[pos].Info.Ask, positions[pos].Info.MultiLegOperationGap, "");
							}
						});
					}
				}
			}
			if (stopOrders.CloseRequested)
			{
				foreach (ConnectorInfo connector4 in connectors)
				{
					foreach (IGrouping<int, (int, string)> item in from ticket in connector4.OpenedTickets
						group ticket by ticket.Track)
					{
						StrategyStopOrders.Close(stopOrders, connector4.Connector, connector4.Info.Symbol, model.Magic, item.Key, connector4.Info.Bid, connector4.Info.Ask, (FillPolicy)model.Open.Fill, model.Slippage, model.Close.PendingLifeTimeMs, model.Digits, model.LogError, model.LogInfo, 0, null, item.Select(((int Track, string Id) ticket) => ticket.Id).ToHashSet());
					}
				}
			}
			foreach (ConnectorInfo connector5 in connectors)
			{
				connector5.Connector.Tick -= Connector_Tick;
				connector5.Connector.LoggedIn -= Connector_LoggedIn;
				ConnectorsFactory.Current.Release(connector5.Connector, connector5.Info.CacheKey, LogMessage);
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

	private void Connector_LoggedIn(object sender, EventArgs e)
	{
		OnConnectorLogin(sender as IConnector);
	}

	private void Connector_Tick(object sender, TickEventArgs e)
	{
		try
		{
			lock (quoteLock)
			{
				IConnector connector = sender as IConnector;
				if (connector != null)
				{
					ConnectorInfo connectorInfo = connectors.FirstOrDefault((ConnectorInfo x) => x.Connector == connector);
					if (connectorInfo != null && e.Symbol == connectorInfo.Info.Symbol)
					{
						connectorInfo.Info.Bid = e.Bid;
						connectorInfo.Info.Ask = e.Ask;
						connectorInfo.Info.Time = DateTime.UtcNow;
						connectorInfo.Info.Balance = connector.Balance;
						connectorInfo.Info.PingMs = connector.PingMs;
					}
				}
			}
		}
		catch
		{
		}
	}

	private void OnConnectorLogin(IConnector connector)
	{
		ConnectorInfo connectorInfo = connectors.FirstOrDefault((ConnectorInfo x) => x.Connector == connector);
		if (connectorInfo != null)
		{
			connector.Subscribe(connectorInfo.Info.Symbol, connectorInfo.Info.GetSymbolId());
		}
	}

	private void Buy(ConnectorInfo leg, string symbol, decimal lot, decimal price, decimal gap, int track)
	{
		IConnector connector = leg.Connector;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo("BUY " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId(), DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = (FillPolicy)model.Open.Fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Buy,
			Magic = model.Magic,
			Slippage = model.Slippage,
			Track = track,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			if (!string.IsNullOrWhiteSpace(orderOpenResult.Id))
			{
				leg.OpenedTickets.Add((track, orderOpenResult.Id));
			}
			decimal value = -(orderOpenResult.OpenPrice - price) / model.Point;
			model.LogInfo("BUY OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms", DateTime.UtcNow);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("BUY FAILED " + symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		}
	}

	private void Sell(ConnectorInfo leg, string symbol, decimal lot, decimal price, decimal gap, int track)
	{
		IConnector connector = leg.Connector;
		if (model.Open.OrderType == OrderTypeBase.Limit)
		{
			price += (decimal)model.Open.PendingDistance * model.Point;
		}
		else if (model.Open.OrderType == OrderTypeBase.Stop)
		{
			price -= (decimal)model.Open.PendingDistance * model.Point;
		}
		model.LogInfo("SELL " + symbol + " " + ToStr2(lot) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId(), DateTime.UtcNow);
		OrderOpenResult orderOpenResult = connector.Open(new OrderOpenRequest
		{
			Fill = (FillPolicy)model.Open.Fill,
			CancelToken = threadStop,
			Symbol = symbol,
			Price = price,
			Lot = lot,
			Side = OrderSide.Sell,
			Magic = model.Magic,
			Slippage = model.Slippage,
			Track = track,
			Type = model.Open.OrderType.FromBase(),
			LifeTimeMs = model.Open.PendingLifeTimeMs,
			Digits = model.Digits,
			QuoteId = null
		});
		if (string.IsNullOrEmpty(orderOpenResult.Error))
		{
			if (!string.IsNullOrWhiteSpace(orderOpenResult.Id))
			{
				leg.OpenedTickets.Add((track, orderOpenResult.Id));
			}
			decimal value = -(price - orderOpenResult.OpenPrice) / model.Point;
			model.LogInfo("SELL OK " + symbol + " at " + model.FormatPrice(orderOpenResult.OpenPrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + ";Execution=" + ToStrMs(orderOpenResult.ExecutionTime) + " ms", DateTime.UtcNow);
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderOpenResult.Error, DateTime.UtcNow);
			model.LogInfo("SELL FAILED " + symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price), DateTime.UtcNow);
		}
	}

	public void Close(IConnector connector, OrderInformation order, decimal price, decimal gap, string extraMessage)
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
		model.LogInfo("CLOSE " + order.Symbol + " " + ToStr2(order.Volume) + " signal received at " + model.FormatPrice(price) + " on " + connector.ViewId(), DateTime.UtcNow);
		OrderCloseResult orderCloseResult = connector.Close(new OrderCloseRequest
		{
			Fill = (FillPolicy)model.Open.Fill,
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
				model.LogInfo("CLOSE OK " + order.Symbol + " at " + model.FormatPrice(orderCloseResult.ClosePrice) + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + ";Slippage=" + ToStr1(value) + " " + extraMessage + " ;Execution=" + ToStrMs(orderCloseResult.ExecutionTime) + " ms", DateTime.UtcNow);
			}
		}
		else
		{
			model.LogError(connector.ViewId() + " " + orderCloseResult.Error, DateTime.UtcNow);
			model.LogError("CLOSE FAILED " + order.Symbol + ";Gap=" + ToStr2(gap) + ";Price=" + model.FormatPrice(price) + " " + extraMessage, DateTime.UtcNow);
		}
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

	private void Button_Click(object sender, RoutedEventArgs e)
	{
		ProviderModel item = new ProviderModel
		{
			Name = model.Fast.Name,
			Symbol = model.Fast.Symbol,
			Parent = model,
			ViewNumber = viewCounter++
		};
		model.Providers.Add(item);
		if (viewCounter > 100000)
		{
			viewCounter = 0;
		}
	}

	private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		EnableAddRemoveButtons();
	}

	private void EnableAddRemoveButtons()
	{
		removeBroker.IsEnabled = list.SelectedValue is ProviderModel;
		openLotText.Visibility = ((!removeBroker.IsEnabled) ? Visibility.Hidden : Visibility.Visible);
		openLotValue.Visibility = ((!removeBroker.IsEnabled) ? Visibility.Hidden : Visibility.Visible);
	}

	private void Button_Click_1(object sender, RoutedEventArgs e)
	{
		ProviderModel item = list.SelectedValue as ProviderModel;
		model.Providers.Remove(item);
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
