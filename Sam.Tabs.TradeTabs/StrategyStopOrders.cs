using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Westernpips.Private7;
using Sam.Connectors;
using Sam.Services;

namespace Sam.Tabs.TradeTabs;

internal sealed class StrategyStopOrders
{
	public volatile bool Running;

	public volatile bool CloseRequested;

	private readonly AutoResetEvent questionReady = new AutoResetEvent(initialState: false);

	private TaskCompletionSource<bool> decision;

	private bool asking;

	public void Begin()
	{
		decision = new TaskCompletionSource<bool>();
		questionReady.Reset();
		CloseRequested = false;
		Running = true;
	}

	private void Ask(TaskCompletionSource<bool> answer)
	{
		if (asking || answer.Task.IsCompleted)
		{
			return;
		}
		asking = true;
		try
		{
			answer.TrySetResult(MessageWindow.Show(Global.LanguageKey("locStopCloseTrades"), MessageWindowType.Question) == true);
		}
		catch (Exception exception)
		{
			answer.TrySetException(exception);
		}
		finally
		{
			asking = false;
		}
	}

	public void WaitForStop(WaitHandle stopped)
	{
		if (CloseRequested && ((DispatcherObject)Application.Current).Dispatcher.CheckAccess())
		{
			if (WaitHandle.WaitAny(new WaitHandle[2] { stopped, questionReady }) == 0)
			{
				return;
			}
			Ask(decision);
		}
		stopped.WaitOne();
	}

	private bool ConfirmClose()
	{
		TaskCompletionSource<bool> answer = decision;
		if (!answer.Task.IsCompleted)
		{
			Application current = Application.Current;
			Dispatcher val = ((current != null) ? ((DispatcherObject)current).Dispatcher : null);
			if (val == null || val.HasShutdownStarted)
			{
				return false;
			}
			val.InvokeAsync((Action)(() =>
			{
				Ask(answer);
			})).Task.ContinueWith((Task _) => answer.TrySetResult(result: false), TaskContinuationOptions.OnlyOnCanceled);
			questionReady.Set();
		}
		return answer.Task.GetAwaiter().GetResult();
	}

	public static void Close(StrategyStopOrders stop, IConnector connector, string symbol, int magic, int track, decimal bid, decimal ask, FillPolicy fill, int slippage, int lifetimeMs, int digits, Action<string, DateTime> logError, Action<string, DateTime> logInfo, int placedType = 0, Action<string> closed = null, ISet<string> orderIds = null)
	{
		if (connector == null || orderIds == null || orderIds.Count == 0)
		{
			return;
		}
		using ManualResetEvent cancelToken = new ManualResetEvent(initialState: false);
		try
		{
			List<OrderInformation> orders = connector.GetOrders(symbol, magic, track);
			if (orders == null)
			{
				logError("STOP: failed to retrieve orders", DateTime.UtcNow);
				return;
			}
			OrderInformation[] array = orders.ToArray();
			foreach (OrderInformation orderInformation in array)
			{
				if (orderInformation.Symbol != symbol || !orderIds.Contains(orderInformation.Id))
				{
					continue;
				}
				if (stop != null && !stop.ConfirmClose())
				{
					break;
				}
				try
				{
					decimal num = ((orderInformation.Side == OrderSide.Buy) ? bid : ask);
					if (num <= 0m)
					{
						num = orderInformation.OpenPrice;
					}
					OrderCloseResult orderCloseResult = connector.Close(new OrderCloseRequest
					{
						Fill = fill,
						CancelToken = cancelToken,
						Symbol = orderInformation.Symbol,
						OrderId = orderInformation.Id,
						Price = num,
						Volume = orderInformation.Volume,
						Side = orderInformation.Side,
						Slippage = slippage,
						Type = OrderType.Market,
						LifetimeMs = lifetimeMs,
						Digits = digits,
						Magic = magic,
						PlacedType = placedType,
						Comment = "STOP"
					});
					if (orderCloseResult == null || !string.IsNullOrEmpty(orderCloseResult.Error))
					{
						logError($"STOP close failed {orderInformation.Symbol} #{orderInformation.Id}: {orderCloseResult?.Error ?? "no result"}", DateTime.UtcNow);
					}
					else
					{
						closed?.Invoke(orderInformation.Id);
						logInfo("STOP closed " + orderInformation.Symbol + " #" + orderInformation.Id, DateTime.UtcNow);
					}
				}
				catch (Exception ex)
				{
					logError($"STOP close failed {orderInformation.Symbol} #{orderInformation.Id}: {ex.Message}", DateTime.UtcNow);
				}
			}
		}
		catch (Exception ex2)
		{
			logError("STOP orders failed " + symbol + ": " + ex2.Message, DateTime.UtcNow);
		}
	}
}
