using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using Sam.Helpers;
using Sam.Services;

namespace Sam.Windows.MainWindow.BackgroundTasks;

public class PeriodicTimerAsync : BackgroundTaskBase
{
	private readonly Sam.MainWindow _mainWindow;

	private readonly Stopwatch _stopWatch = new Stopwatch();

	private DateTime _lastInvalidateTime = DateTime.UtcNow;

	private int _elapsedMonitoringUpdate;

	public PeriodicTimerAsync(Sam.MainWindow window, TimeSpan interval)
		: base(interval)
	{
		_mainWindow = window;
	}

	protected override async Task ExecuteAsync(CancellationToken token)
	{
		await Task.Run(() =>
		{
			_stopWatch.Restart();
			SystemMonitor.Update();
			_stopWatch.Stop();
			_elapsedMonitoringUpdate = (int)_stopWatch.ElapsedMilliseconds;
		}, token).ConfigureAwait(continueOnCapturedContext: false);
		await ((DispatcherObject)_mainWindow).Dispatcher.InvokeAsync((Action)(() =>
		{
			State.SchedulersConfig.CalculateCurrentState();
			_mainWindow.CalculateTradeSchedulersStates();
			_mainWindow.tbSystemMonitoring.Text = $"Host CPU: {SystemMonitor.CpuUsage:F2}% | MEM: {SystemMonitor.MemoryUsage:F2}% | DISK: {SystemMonitor.DiskUsage:F2}% | Elapsed: {_elapsedMonitoringUpdate} ms | UTC: {DateTime.UtcNow:yyyy.MM.dd HH:mm:ss}";
			if ((DateTime.UtcNow - _lastInvalidateTime).TotalSeconds >= 5.0)
			{
				CommandManager.InvalidateRequerySuggested();
				_lastInvalidateTime = DateTime.UtcNow;
			}
		}), (DispatcherPriority)4).Task.ConfigureAwait(continueOnCapturedContext: false);
	}
}
