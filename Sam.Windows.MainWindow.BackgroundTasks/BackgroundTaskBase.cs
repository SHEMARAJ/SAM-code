#define TRACE
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Sam.Windows.MainWindow.BackgroundTasks;

public abstract class BackgroundTaskBase
{
	private CancellationTokenSource _cts;

	private Task _task;

	private readonly TimeSpan _interval;

	protected BackgroundTaskBase(TimeSpan interval)
	{
		_interval = interval;
	}

	public void Start()
	{
		if (_cts == null)
		{
			_cts = new CancellationTokenSource();
			_task = ExecuteLoopAsync(_cts.Token);
		}
	}

	public void Stop()
	{
		if (_cts != null)
		{
			_cts.Cancel();
			_cts.Dispose();
			_cts = null;
			_task = null;
		}
	}

	private async Task ExecuteLoopAsync(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				await ExecuteAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				if (!token.IsCancellationRequested)
				{
					await Task.Delay(_interval, token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception ex2)
			{
				Trace.TraceError("[" + GetType().Name + "] Ошибка: " + ex2.Message);
			}
		}
	}

	protected abstract Task ExecuteAsync(CancellationToken token);
}
