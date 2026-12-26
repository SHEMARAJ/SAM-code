using System;
using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Connectors;

public interface IConnector : IDisposable
{
	int? Leverage { get; }

	decimal? Balance { get; }

	decimal? Equity { get; }

	string PingMs { get; }

	bool IsDisposed { get; }

	event EventHandler LoggedIn;

	event EventHandler<TickEventArgs> Tick;

	event EventHandler<LogEventArgs> LogMessage;

	event EventHandler LoggedOut;

	event EventHandler<LimitExceededEventArgs> LimitExceeded;

	bool IsLoggedIn();

	DateTime CurrentTime();

	string ViewId();

	bool ValidateConfig(out string erorrMessage);

	void Start();

	void Stop(bool wait);

	void Subscribe(string symbol, string id);

	void Unsubscribe(string symbol, string id);

	List<OrderInformation> GetOrders(string symbol, int magic, int track);

	OrderOpenResult Open(OrderOpenRequest request);

	OrderModifyResult Modify(OrderModifyRequest request);

	OrderCloseResult Close(OrderCloseRequest request);

	bool OrderDelete(OrderDeleteRequest request);

	OrderCloseResult VirtualClose(VirtualCloseRequest request);
}
