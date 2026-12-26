using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Extensions.Logging;
using Westernpips.Private7;

namespace Sam.Connectors;

public abstract class ConnectorBase : IConnector, IDisposable
{
	protected readonly ILogger Logger;

	private long _disposed;

	private TimeSpan pingInterval = TimeSpan.FromSeconds(5L);

	private ConnectorPingTask pingTask;

	public int? Leverage { get; protected set; }

	public decimal? Balance { get; protected set; }

	public decimal? Equity { get; protected set; }

	public string PingMs { get; set; }

	public string PingEndpoint { get; protected set; }

	public bool IsDisposed => Interlocked.Read(in _disposed) == 1;

	public event EventHandler LoggedIn;

	public event EventHandler<TickEventArgs> Tick;

	public event EventHandler<LogEventArgs> LogMessage;

	public event EventHandler LoggedOut;

	public event EventHandler<LimitExceededEventArgs> LimitExceeded;

	protected ConnectorBase()
	{
		Logger = new ConnectorLogger(OnLogError, OnLogWarning, OnLogInfo);
	}

	public abstract bool ValidateConfig(out string erorrMessage);

	public virtual bool IsLoggedIn()
	{
		return false;
	}

	public virtual DateTime CurrentTime()
	{
		return DateTime.UtcNow;
	}

	public virtual string ViewId()
	{
		return string.Empty;
	}

	public abstract void Start();

	public abstract void Stop(bool wait);

	public abstract void Subscribe(string symbol, string id);

	public abstract void Unsubscribe(string symbol, string id);

	public abstract List<OrderInformation> GetOrders(string symbol, int magic, int track);

	public abstract OrderOpenResult Open(OrderOpenRequest request);

	public abstract OrderModifyResult Modify(OrderModifyRequest request);

	public abstract OrderCloseResult Close(OrderCloseRequest request);

	public abstract bool OrderDelete(OrderDeleteRequest request);

	public virtual OrderCloseResult VirtualClose(VirtualCloseRequest request)
	{
		return new OrderCloseResult
		{
			Error = "Not implemented"
		};
	}

	protected void OnLoggedIn()
	{
		StartPingIfNeeded();
		LoggedIn?.Invoke(this, EventArgs.Empty);
	}

	private void StartPingIfNeeded()
	{
		if (!string.IsNullOrEmpty(PingEndpoint))
		{
			pingTask = new ConnectorPingTask(pingInterval, this);
			pingTask.Start();
		}
	}

	protected void OnLoggedOut()
	{
		StopPing();
		LoggedOut?.Invoke(this, EventArgs.Empty);
	}

	private void StopPing()
	{
		if (pingTask != null)
		{
			pingTask.Stop();
			pingTask = null;
		}
	}

	protected void OnLimitExceeded(string feedName)
	{
		string text = (string.IsNullOrWhiteSpace(feedName) ? ViewId() : feedName);
		OnLogError("The connection limit for the current user has been reached on fast feed '" + text + "'.");
		LimitExceeded?.Invoke(this, new LimitExceededEventArgs(text));
	}

	protected void OnTick(TickEventArgs e)
	{
		Tick?.Invoke(this, e);
	}

	protected void OnLogInfo(string message)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Info, message));
	}

	protected void OnLogInfo(string message, DateTime timeUtc)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Info, message, timeUtc));
	}

	protected void OnLogWarning(string message)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Warning, message));
	}

	protected void OnLogWarning(string message, DateTime timeUtc)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Warning, message, timeUtc));
	}

	protected void OnLogError(string message)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Error, message));
	}

	protected void OnLogError(string message, DateTime timeUtc)
	{
		LogMessage?.Invoke(this, new LogEventArgs(LogEventType.Error, message, timeUtc));
	}

	public void Dispose()
	{
		if (Interlocked.Exchange(ref _disposed, 1L) != 1)
		{
			StopPing();
			OnDisposed();
		}
	}

	protected virtual void OnDisposed()
	{
		try
		{
			Stop(wait: true);
		}
		catch
		{
		}
	}
}
