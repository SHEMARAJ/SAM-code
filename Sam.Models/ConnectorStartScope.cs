using System;
using System.Collections.Generic;
using Serilog;
using Westernpips.Private7;
using Sam.Connectors;

namespace Sam.Models;

public sealed class ConnectorStartScope : IDisposable
{
	private readonly List<Item> _items = new List<Item>();

	private bool _committed;

	public IConnector Open(ProviderModel provider, Guid tabId, EventHandler<LogEventArgs> log)
	{
		if (provider == null)
		{
			return null;
		}
		IConnector connector;
		try
		{
			connector = provider.CreateConnector(tabId, log);
		}
		catch (Exception ex)
		{
			log?.Invoke(this, new LogEventArgs(LogEventType.Error, "Can't start " + provider.Name + ": " + ex.Message));
			Log.Error(ex, "Can't start {Name}: {Message}", provider.Name, ex.Message);
			return null;
		}
		if (connector != null)
		{
			_items.Add(new Item
			{
				Connector = connector,
				CacheKey = provider.CacheKey,
				Log = log
			});
		}
		return connector;
	}

	public void RememberEvents(IConnector connector, EventHandler<TickEventArgs> tick, EventHandler loggedIn)
	{
		for (int num = _items.Count - 1; num >= 0; num--)
		{
			if (_items[num].Connector == connector && _items[num].Tick == null)
			{
				_items[num].Tick = tick;
				_items[num].LoggedIn = loggedIn;
				break;
			}
		}
	}

	public void Commit()
	{
		_committed = true;
	}

	public void Dispose()
	{
		if (_committed)
		{
			return;
		}
		for (int num = _items.Count - 1; num >= 0; num--)
		{
			Item item = _items[num];
			try
			{
				if (item.Tick != null)
				{
					item.Connector.Tick -= item.Tick;
				}
			}
			catch
			{
			}
			try
			{
				if (item.LoggedIn != null)
				{
					item.Connector.LoggedIn -= item.LoggedIn;
				}
			}
			catch
			{
			}
			ConnectorsFactory.Current.Release(item.Connector, item.CacheKey, item.Log);
		}
		_items.Clear();
	}
}
