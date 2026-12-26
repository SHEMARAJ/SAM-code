using System;
using Westernpips.Private7;
using Sam.Connectors;

namespace Sam.Models;

internal sealed class Item
{
	public IConnector Connector;

	public string CacheKey;

	public EventHandler<LogEventArgs> Log;

	public EventHandler<TickEventArgs> Tick;

	public EventHandler LoggedIn;
}
