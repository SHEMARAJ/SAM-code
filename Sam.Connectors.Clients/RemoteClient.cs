using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WatsonTcp;
using Westernpips.Private7;
using Westernpips.Shared.Concurrent;
using Sam.Tabs.TradeTabs.Strategies.Remote;

namespace Sam.Connectors.Clients;

public class RemoteClient(string symbolName) : ConnectorBase
{
	private record SubscribeCommand(string Symbol, string Id);

	private record UnsubscribeCommand(string Symbol, string Id);

	private ConcurrentQueue<object> queue;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: true);

	private readonly object sync = new object();

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderOpenResult openResult;

	private OrderCloseResult closeResult;

	private TickEventArgs tickEventArgs;

	private WatsonTcpClient _client;

	private bool _connected;

	private bool _isLoggedIn;

	private DateTime currentTime;

	private List<OrderInformation> orders = new List<OrderInformation>();

	public override string ViewId()
	{
		return "Remote ";
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void Start()
	{
		Stop(wait: true);
		queue = new ConcurrentQueue<object>();
		threadStop.Reset();
		threadStopped.Reset();
		Task.Run((Func<Task?>)Thread).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override void Stop(bool wait)
	{
		threadStop.Set();
		if (wait)
		{
			threadStopped.WaitOne();
		}
		_client?.Disconnect();
		_client = null;
		queue?.Dispose();
		queue = null;
	}

	public override bool IsLoggedIn()
	{
		lock (sync)
		{
			return _isLoggedIn;
		}
	}

	public void IsLoggedIn(bool li)
	{
		lock (sync)
		{
			_isLoggedIn = li;
		}
	}

	public override DateTime CurrentTime()
	{
		return currentTime;
	}

	private async Task Thread()
	{
		int result = 40128;
		string serverIp = "127.0.0.1";
		string text = "127.0.0.1:8080";
		string[] array = symbolName.Split('@');
		if (array.Length > 1)
		{
			text = array[1].Trim();
		}
		array = text.Split(':');
		if (array.Length > 1)
		{
			serverIp = array[0];
			int.TryParse(array[1], out result);
		}
		try
		{
			_client = new WatsonTcpClient(serverIp, result);
			_client.Events.ServerConnected += OnConnected;
			_client.Events.ServerDisconnected += OnDisconnected;
			_client.Events.MessageReceived += OnMessageReceived;
			_client.Connect();
		}
		catch (Exception ex)
		{
			OnLogError("Failed to connect: " + ex.Message);
		}
		for (int i = 0; i < 50; i++)
		{
			if (threadStop.WaitOne(100))
			{
				break;
			}
			if (_connected)
			{
				await SendRegister(result).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
		}
		while (!threadStop.WaitOne(0))
		{
			object obj = queue.TryDequeue(100);
			if (obj is SubscribeCommand subscribeCommand)
			{
				lock (sync)
				{
					tickEventArgs = new TickEventArgs
					{
						Symbol = subscribeCommand.Symbol,
						SymbolId = subscribeCommand.Id
					};
				}
			}
			else if (obj is UnsubscribeCommand)
			{
				lock (sync)
				{
					tickEventArgs = null;
				}
			}
			else if (obj is RemoteOpenCommand cmd)
			{
				await SendOpen(cmd).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (obj is RemoteCloseCommand cmd2)
			{
				await SendClose(cmd2).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		_client?.Disconnect();
		threadStopped.Set();
	}

	private void OnConnected(object sender, ConnectionEventArgs e)
	{
		_connected = true;
	}

	private void OnDisconnected(object sender, DisconnectionEventArgs e)
	{
		lock (sync)
		{
			_connected = false;
			_isLoggedIn = false;
			OnLoggedOut();
		}
		OnLogWarning("Remote connection closed");
	}

	private void OnMessageReceived(object sender, MessageReceivedEventArgs e)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(Encoding.UTF8.GetString(e.Data));
			JsonElement rootElement = jsonDocument.RootElement;
			if (!rootElement.TryGetProperty("Type", out var value))
			{
				return;
			}
			switch (value.GetString())
			{
			case "Tick":
			{
				if (rootElement.TryGetProperty("Data", out var value3))
				{
					RemoteHubTick tick = JsonSerializer.Deserialize<RemoteHubTick>(value3.GetRawText());
					HandleTick(tick);
				}
				break;
			}
			case "OpenResult":
			{
				if (rootElement.TryGetProperty("Data", out var value4))
				{
					RemoteHubOpenResult result2 = JsonSerializer.Deserialize<RemoteHubOpenResult>(value4.GetRawText());
					HandleOpenResult(result2);
				}
				break;
			}
			case "CloseResult":
			{
				if (rootElement.TryGetProperty("Data", out var value2))
				{
					RemoteHubCloseResult result = JsonSerializer.Deserialize<RemoteHubCloseResult>(value2.GetRawText());
					HandleCloseResult(result);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			OnLogError("Message parse error: " + ex.Message);
		}
	}

	private void HandleTick(RemoteHubTick tick)
	{
		lock (sync)
		{
			if (!_isLoggedIn)
			{
				_isLoggedIn = true;
				OnLoggedIn();
			}
			Equity = tick.Equity;
			orders = tick.Orders;
			if (tickEventArgs != null)
			{
				tickEventArgs.Bid = tick.Bid;
				tickEventArgs.Ask = tick.Ask;
				currentTime = DateTime.UtcNow;
				OnTick(tickEventArgs);
			}
		}
	}

	private void HandleOpenResult(RemoteHubOpenResult result)
	{
		lock (sync)
		{
			orders = result.Orders;
		}
		openResult = result.Res;
		tradeResultReceived.Set();
	}

	private void HandleCloseResult(RemoteHubCloseResult result)
	{
		lock (sync)
		{
			orders = result.Orders;
		}
		closeResult = result.Res;
		tradeResultReceived.Set();
	}

	private async Task SendRegister(int port)
	{
		if (_client != null && _connected)
		{
			string data = JsonSerializer.Serialize(new
			{
				Type = "RegisterRemote",
				Port = port
			});
			await _client.SendAsync(data).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private async Task SendOpen(RemoteOpenCommand cmd)
	{
		if (_client != null && _connected)
		{
			string data = JsonSerializer.Serialize(new
			{
				Type = "Open",
				Data = cmd
			});
			await _client.SendAsync(data).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private async Task SendClose(RemoteCloseCommand cmd)
	{
		if (_client != null && _connected)
		{
			string data = JsonSerializer.Serialize(new
			{
				Type = "Close",
				Data = cmd
			});
			await _client.SendAsync(data).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		queue.Enqueue(new SubscribeCommand(symbol, id));
	}

	public override void Unsubscribe(string symbol, string id)
	{
		queue.Enqueue(new UnsubscribeCommand(symbol, id));
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		List<OrderInformation> list = new List<OrderInformation>();
		lock (sync)
		{
			try
			{
				foreach (OrderInformation order in orders)
				{
					order.Symbol = symbol;
					list.Add(order);
				}
			}
			catch
			{
			}
		}
		return list;
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		OnLogInfo($"REMOTE CLIENT SEND OPEN: Type={request.Type} Fill={request.Fill} Side={request.Side} Price={request.Price} Lot={request.Lot} Slippage={request.Slippage} LifeTimeMs={request.LifeTimeMs} Digits={request.Digits} Magic={request.Magic} PlacedType={request.PlacedType} Comment={request.Comment} QuoteId={request.QuoteId} Track={request.Track}");
		lock (tradeLock)
		{
			openResult = null;
			tradeResultReceived.Reset();
			queue.Enqueue(new RemoteOpenCommand(request.Fill, request.Price, request.Lot, request.Side, request.Slippage, request.Type, request.LifeTimeMs, request.Digits, request.Magic, request.PlacedType, request.Comment, request.QuoteId, request.Track));
			int num = 25000;
			while (!tradeResultReceived.WaitOne(100) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
			{
				num -= 100;
				if (num < 0)
				{
					break;
				}
			}
			if (tradeResultReceived.WaitOne(0) && openResult != null)
			{
				openResult.ExecutionTime = DateTime.UtcNow - utcNow;
				return openResult;
			}
		}
		return new OrderOpenResult
		{
			Error = "Timeout error."
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		OnLogInfo($"REMOTE CLIENT SEND CLOSE: Type={request.Type} Fill={request.Fill} Side={request.Side} Price={request.Price} Volume={request.Volume} Slippage={request.Slippage} LifetimeMs={request.LifetimeMs} Digits={request.Digits} Magic={request.Magic} PlacedType={request.PlacedType} Comment={request.Comment} QuoteId={request.QuoteId}");
		lock (tradeLock)
		{
			closeResult = null;
			tradeResultReceived.Reset();
			queue.Enqueue(new RemoteCloseCommand(request.Fill, request.OrderId, request.Price, request.Volume, request.Side, request.Slippage, request.Type, request.LifetimeMs, request.Digits, request.Magic, request.PlacedType, request.Comment, request.QuoteId));
			int num = 25000;
			while (!tradeResultReceived.WaitOne(100) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
			{
				num -= 100;
				if (num < 0)
				{
					break;
				}
			}
			if (tradeResultReceived.WaitOne(0) && closeResult != null)
			{
				closeResult.ExecutionTime = DateTime.UtcNow - utcNow;
				return closeResult;
			}
		}
		return new OrderCloseResult
		{
			Error = "Timeout error."
		};
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not Implemented."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
