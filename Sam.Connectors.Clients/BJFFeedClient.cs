using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BJFFeed;
using Westernpips.Private7;
using Westernpips.Shared;
using Sam.Connectors.Models;

namespace Sam.Connectors.Clients;

public class BJFFeedClient : ConnectorBase
{
	private record ConnectionStatusChanged(ConnectionStatus Status);

	private readonly string server;

	private readonly int port;

	private readonly object sync = new object();

	private readonly string viewId;

	private bool loggedIn;

	private readonly string _bjfLogin;

	private TaskPool backgroundTasks;

	private readonly List<object> commands = new List<object>();

	private DateTime currentTime;

	private readonly Dictionary<string, TickEventArgs> idToTick = new Dictionary<string, TickEventArgs>(StringComparer.OrdinalIgnoreCase);

	public override string ViewId()
	{
		return viewId;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public BJFFeedClient(BJFFeedBaseConnectionModel model)
	{
		string text = model.Server ?? string.Empty;
		int num = text.LastIndexOf(':');
		if (num > 0 && int.TryParse(text.Substring(num + 1), out var result))
		{
			server = text.Substring(0, num);
			port = result;
			sync = new object();
			viewId = model.UIShortName();
			_bjfLogin = model.GetBjfLogin();
			return;
		}
		throw new ArgumentException("Wrong BJF connection string");
	}

	public override void Start()
	{
		Stop(wait: true);
		commands.Clear();
		backgroundTasks = new TaskPool();
		backgroundTasks.Run(ClientThread);
	}

	private async Task ClientThread(ITaskPool pool)
	{
		BJFFeedConnector client = new BJFFeedConnector(server, port, _bjfLogin);
		client.onNewQuote += Client_onNewQuote;
		client.onConnectionStatusChanged += Client_onConnectionStatusChanged;
		await client.connect().ConfigureAwait(continueOnCapturedContext: false);
		while (pool.Active)
		{
			List<object> list = null;
			lock (commands)
			{
				if (commands.Count > 0)
				{
					list = commands.ToList();
					commands.Clear();
				}
			}
			if (list != null)
			{
				foreach (object item in list)
				{
					if (!(item is ConnectionStatusChanged connectionStatusChanged))
					{
						continue;
					}
					if (connectionStatusChanged.Status == ConnectionStatus.CONNECTED)
					{
						lock (sync)
						{
							loggedIn = true;
							OnLoggedIn();
						}
						continue;
					}
					ConnectionStatus status = connectionStatusChanged.Status;
					if ((status == ConnectionStatus.DISCONNECTED || status == ConnectionStatus.BROKEN) ? true : false)
					{
						lock (sync)
						{
							loggedIn = false;
							OnLoggedOut();
						}
					}
				}
			}
			await pool.DelayAsync(100).ConfigureAwait(continueOnCapturedContext: false);
		}
		client.onConnectionStatusChanged -= Client_onConnectionStatusChanged;
		client.onNewQuote -= Client_onNewQuote;
		await client.disconnect().ConfigureAwait(continueOnCapturedContext: false);
	}

	private void Client_onConnectionStatusChanged(object sender, ConnectionStatus _Status)
	{
		lock (commands)
		{
			commands.Add(new ConnectionStatusChanged(_Status));
		}
	}

	private void Client_onNewQuote(object sender, string symbol, double bid, double ask)
	{
		TickEventArgs value = null;
		lock (sync)
		{
			if (!idToTick.TryGetValue(symbol, out value))
			{
				return;
			}
		}
		value.Bid = (decimal)bid;
		value.Ask = (decimal)ask;
		currentTime = DateTime.UtcNow;
		OnTick(value);
	}

	public override void Stop(bool wait)
	{
		backgroundTasks?.Dispose();
		backgroundTasks = null;
	}

	public override bool IsLoggedIn()
	{
		lock (sync)
		{
			return loggedIn;
		}
	}

	public override DateTime CurrentTime()
	{
		return currentTime;
	}

	public override void Subscribe(string symbol, string id)
	{
		TickEventArgs value = new TickEventArgs
		{
			Symbol = (string.IsNullOrWhiteSpace(symbol) ? id : symbol),
			SymbolId = id
		};
		lock (sync)
		{
			if (!string.IsNullOrWhiteSpace(symbol))
			{
				idToTick[symbol] = value;
			}
			if (!string.IsNullOrWhiteSpace(id))
			{
				idToTick[id] = value;
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (sync)
		{
			idToTick.Remove(id);
		}
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		return new OrderCloseResult
		{
			Error = "Not implemented."
		};
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		return new List<OrderInformation>();
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented."
		};
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		return new OrderOpenResult
		{
			Error = "Not implemented."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
