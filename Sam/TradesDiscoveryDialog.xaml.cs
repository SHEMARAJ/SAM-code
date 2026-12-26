using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using TradingAPI.MT4Server;
using Westernpips.Private7;
using Sam.Connectors;
using Sam.Connectors.Clients;
using Sam.Connectors.Models;
using mtapi.mt5;

namespace Sam;

public partial class TradesDiscoveryDialog : Window, IComponentConnector
{
	private class OrderDiscovery
	{
		public DateTime OpenTime;

		public DateTime CloseTime;

		public double MsInMarket;
	}

	private bool closing;

	private readonly ConnectionModelBase cm;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	public static bool Supported(ConnectionModelBase cm)
	{
		if (cm is MT4ConnectionModel)
		{
			return true;
		}
		if (cm is MT5ConnectionModel)
		{
			return true;
		}
		return false;
	}

	public TradesDiscoveryDialog(ConnectionModelBase cm)
	{
		InitializeComponent();
		this.cm = cm;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		string text = "";
		if (cm is MT4ConnectionModel mT4ConnectionModel)
		{
			text = mT4ConnectionModel.Login;
		}
		if (cm is MT5ConnectionModel mT5ConnectionModel)
		{
			text = mT5ConnectionModel.Login;
		}
		if (!string.IsNullOrEmpty(text))
		{
			new Thread(Processing).Start();
		}
		title1.Text = text;
		buOk.IsCancel = true;
		buCancel.IsCancel = false;
		buCancel.Visibility = Visibility.Collapsed;
		title1.Foreground = new SolidColorBrush(Color.FromRgb(253, 234, 55));
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		closing = true;
		threadStop.Set();
	}

	private void Processing()
	{
		IConnector connector = null;
		LogInfo("Logging in " + cm.Login + ".", DateTime.UtcNow);
		if (cm is MT4ConnectionModel mT4ConnectionModel)
		{
			bool flag = mT4ConnectionModel.Server.Contains(':');
			string server = (flag ? mT4ConnectionModel.Server : mT4ConnectionModel.SaveConfig());
			connector = new Metatrader4Client(mT4ConnectionModel.Login, mT4ConnectionModel.Password, server, hiddenLogs: false, flag);
			connector.LogMessage += Connector_LogMessage;
			connector.Start();
		}
		if (cm is MT5ConnectionModel mT5ConnectionModel)
		{
			connector = new Metatrader5Client(mT5ConnectionModel.Login, mT5ConnectionModel.Password, mT5ConnectionModel.Srv, hiddenLogs: false);
			connector.LogMessage += Connector_LogMessage;
			connector.Start();
		}
		if (connector != null)
		{
			while (!threadStop.WaitOne(250) && !connector.IsLoggedIn())
			{
			}
		}
		LogInfo("Logged in " + cm.Login + ".", DateTime.UtcNow);
		LogInfo("Process history request " + cm.Login + ".", DateTime.UtcNow);
		List<OrderDiscovery> list = new List<OrderDiscovery>();
		if (!threadStop.WaitOne(0))
		{
			if (connector is Metatrader4Client metatrader4Client)
			{
				foreach (TradingAPI.MT4Server.Order item in metatrader4Client.GetAllHistory())
				{
					list.Add(new OrderDiscovery
					{
						OpenTime = item.OpenTime,
						CloseTime = item.CloseTime,
						MsInMarket = (item.CloseTime - item.OpenTime).TotalMilliseconds
					});
				}
			}
			if (connector is Metatrader5Client metatrader5Client)
			{
				foreach (mtapi.mt5.Order item2 in metatrader5Client.GetAllHistory())
				{
					list.Add(new OrderDiscovery
					{
						OpenTime = item2.OpenTime,
						CloseTime = item2.CloseTime,
						MsInMarket = (item2.CloseTime - item2.OpenTime).TotalMilliseconds
					});
				}
			}
		}
		LogInfo($"Order total: {list.Count}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=1 sec: {OrdersCountWithOpenTimeLessOrEquals(list, 1000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=5 sec: {OrdersCountWithOpenTimeLessOrEquals(list, 5000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=10 sec: {OrdersCountWithOpenTimeLessOrEquals(list, 10000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=30 sec: {OrdersCountWithOpenTimeLessOrEquals(list, 30000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=1 min: {OrdersCountWithOpenTimeLessOrEquals(list, 60000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=2 min: {OrdersCountWithOpenTimeLessOrEquals(list, 120000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=5 min: {OrdersCountWithOpenTimeLessOrEquals(list, 300000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=10 min: {OrdersCountWithOpenTimeLessOrEquals(list, 600000)}.", DateTime.UtcNow);
		LogInfo($"Orders with duration <=30 min: {OrdersCountWithOpenTimeLessOrEquals(list, 1800000)}.", DateTime.UtcNow);
		connector?.Stop(wait: true);
	}

	private static int OrdersCountWithOpenTimeLessOrEquals(List<OrderDiscovery> orders, int msTimeout)
	{
		return Enumerable.Count(orders, (OrderDiscovery x) => x.MsInMarket <= (double)msTimeout);
	}

	private void BuOk_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void Connector_LogMessage(object sender, LogEventArgs e)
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
		Log(message, Colors.White, timeUtc);
	}

	private void LogError(string message, DateTime timeUtc)
	{
		Log(message, Color.FromRgb(243, 86, 81), timeUtc);
	}

	private void LogWarning(string message, DateTime timeUtc)
	{
		Log(message, Colors.LightBlue, timeUtc);
	}

	private void Log(string _message, Color color, DateTime timeUtc)
	{
		string message = timeUtc.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "> " + _message + "\r\n";
		SafeInvoke(() =>
		{
			Run run = new Run(message)
			{
				Tag = DateTime.UtcNow,
				Foreground = new SolidColorBrush(color)
			};
			try
			{
				while (logBlock.Inlines.Count > 500)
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
			if (!closing)
			{
				action();
			}
		}), Array.Empty<object>());
	}}
