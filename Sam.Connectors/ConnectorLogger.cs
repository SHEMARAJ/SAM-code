using System;
using Microsoft.Extensions.Logging;

namespace Sam.Connectors;

internal sealed class ConnectorLogger : ILogger
{
	private class NullScope : IDisposable
	{
		public static NullScope Instance { get; } = new NullScope();

		public void Dispose()
		{
		}
	}

	private readonly Action<string, DateTime> _onError;

	private readonly Action<string, DateTime> _onWarnong;

	private readonly Action<string, DateTime> _onInformation;

	public ConnectorLogger(Action<string, DateTime> onError, Action<string, DateTime> onWarnong, Action<string, DateTime> onInformation)
	{
		_onError = onError;
		_onWarnong = onWarnong;
		_onInformation = onInformation;
	}

	public IDisposable BeginScope<TState>(TState state) where TState : notnull
	{
		return NullScope.Instance;
	}

	public bool IsEnabled(LogLevel logLevel)
	{
		if (logLevel != LogLevel.Information && logLevel != LogLevel.Warning)
		{
			return logLevel == LogLevel.Error;
		}
		return true;
	}

	public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
	{
		try
		{
			if (IsEnabled(logLevel) && !(exception is OperationCanceledException))
			{
				string text = formatter(state, exception);
				if (exception != null)
				{
					text = text + Environment.NewLine + exception;
				}
				switch (logLevel)
				{
				case LogLevel.Trace:
				case LogLevel.Debug:
				case LogLevel.Information:
					_onInformation?.Invoke(text, DateTime.UtcNow);
					break;
				case LogLevel.Error:
				case LogLevel.Critical:
					_onError?.Invoke(text, DateTime.UtcNow);
					break;
				default:
					_onWarnong?.Invoke(text, DateTime.UtcNow);
					break;
				}
			}
		}
		catch
		{
		}
	}
}
