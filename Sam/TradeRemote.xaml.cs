using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using WatsonTcp;
using Westernpips.Private7;
using Westernpips.Shared.Concurrent;
using Westernpips.Shared.Extensions;
using Sam.Connectors;
using Sam.Logging;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Tabs.TradeTabs.Strategies.Remote;

namespace Sam;

public partial class TradeRemote : UserControl, ITradeTabInterface, IRemoteHubServiceCallback, IComponentConnector
{
	private record ClientTick(decimal Bid, decimal Ask);

	private record ClientConnectedMessage(string ClientId);

	private record ClientDisconnectedMessage;

	private readonly Guid _connectorId;

	private readonly Dictionary<string, (string Symbol, RemoteOpenCommand Command)> opened = new Dictionary<string, (string, RemoteOpenCommand)>();

	private readonly StrategyStopOrders stopOrders = new StrategyStopOrders();

	private TabModel model;

	private ManualResetEvent threadStop;

	private ManualResetEvent hubThreadStopped;

	private ManualResetEvent dealsThreadStopped;

	private decimal prevFastBid;

	private decimal prevFastAsk;

	private IConnector fastConnector;

	private WatsonTcpServer _server;

	private Guid _clientId;

	private ConcurrentQueue<object> hubQueue;

	private ConcurrentQueue<object> dealsQueue;

	public TradeRemote(Guid connectorId)
	{
		_connectorId = connectorId;
		InitializeComponent();
	}

	public void InitializeTab(ITradeTabEventsReceiver eventsReceiver)
	{
		model = DataContext as TabModel;
		remote.InitializeProviderControl(model.Fast, showInternalProviders: false);
		model.LogError = LogError;
		model.LogInfo = LogInfo;
		model.LogWarning = LogWarning;
		model.LogClear = LogClear;
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
		remote.RestoreNullCombo(cm);
	}

	private void LogMessage(object sender, LogEventArgs e)
	{
		if (e.EventType == LogEventType.Info)
		{
			LogInfo(e.Message, e.TimeUtc);
		}
		else if (e.EventType == LogEventType.Warning)
		{
			LogWarning(e.Message, e.TimeUtc);
		}
		else
		{
			LogError(e.Message, e.TimeUtc);
		}
	}

	private void LogInfo(string message, DateTime timeUtc)
	{
		Log(message, Colors.White, Color.FromRgb(0, 35, 68), timeUtc);
	}

	private void LogError(string message, DateTime timeUtc)
	{
		Log(message, Color.FromRgb(243, 86, 81), Color.FromRgb(243, 86, 81), timeUtc);
	}

	private void LogWarning(string message, DateTime timeUtc)
	{
		Log(message, Colors.LightBlue, Colors.Blue, timeUtc);
	}

	private void LogClear()
	{
		logBlock.Text = "";
	}

	private void Log(string _message, Color color, Color dashboardColor, DateTime timeUtc)
	{
		string message = timeUtc.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "> " + _message + "\r\n";
		RobotLog.Information(model.Title, _message);
		SafeInvoke(() =>
		{
			model.LastLog = _message;
			model.LastLogBrush = new SolidColorBrush(dashboardColor);
			Run run = new Run(message)
			{
				Tag = DateTime.UtcNow,
				Foreground = new SolidColorBrush(color)
			};
			try
			{
				while (logBlock.Inlines.Count > 250)
				{
					logBlock.Inlines.Remove(logBlock.Inlines.LastInline);
				}
			}
			catch
			{
			}
			if (logBlock.Inlines.Count == 0)
			{
				logBlock.Inlines.Add(run);
			}
			else
			{
				logBlock.Inlines.InsertBefore(logBlock.Inlines.FirstInline, run);
			}
		});
	}

	public void SafeInvoke(Action action)
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			if (!State.Closing)
			{
				action();
			}
		}), Array.Empty<object>());
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		Start();
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		stopOrders.CloseRequested = true;
		Stop(wait: true);
	}

	private void LogClear_Click(object sender, RoutedEventArgs e)
	{
		LogClear();
	}

	private void LogCopy_Click(object sender, MouseButtonEventArgs e)
	{
		Clipboard.SetText(logBlock.Text);
	}

	public void Start()
	{
		if (model.Started)
		{
			return;
		}
		ManualResetEvent manualResetEvent = hubThreadStopped;
		if (manualResetEvent != null && !manualResetEvent.WaitOne(0))
		{
			return;
		}
		ManualResetEvent manualResetEvent2 = dealsThreadStopped;
		if (manualResetEvent2 == null || manualResetEvent2.WaitOne(0))
		{
			opened.Clear();
			stopOrders.Begin();
			LogClear();
			LogInfo(model.Title + " started", DateTime.UtcNow);
			try
			{
				_server = new WatsonTcpServer("0.0.0.0", model.RemotePort);
				_server.Events.ClientConnected += OnClientConnected;
				_server.Events.ClientDisconnected += OnClientDisconnected;
				_server.Events.MessageReceived += OnMessageReceived;
				_server.Start();
			}
			catch (Exception ex)
			{
				model.LogError($"Can't start server at {model.RemotePort} port: {ex.Message}", DateTime.UtcNow);
				return;
			}
			RemoteHubService.Register(model.RemotePort, this);
			model.Started = true;
			model.FeederOk = true;
			model.LogInfo($"Remote connector started at {model.RemotePort} port", DateTime.UtcNow);
			hubQueue = new ConcurrentQueue<object>();
			dealsQueue = new ConcurrentQueue<object>();
			threadStop = new ManualResetEvent(initialState: false);
			hubThreadStopped = new ManualResetEvent(initialState: false);
			dealsThreadStopped = new ManualResetEvent(initialState: false);
			Task.Run((Func<Task?>)HubThreadProc).ConfigureAwait(continueOnCapturedContext: false);
			Task.Run((Func<Task?>)DealsThreadProc).ConfigureAwait(continueOnCapturedContext: false);
			State.TabsConfig.Save();
		}
	}

	public void Stop(bool wait)
	{
		if (model.Started)
		{
			threadStop.Set();
			if (wait)
			{
				stopOrders.WaitForStop(hubThreadStopped);
				dealsThreadStopped.WaitOne();
				threadStop.Dispose();
				hubThreadStopped.Dispose();
				dealsThreadStopped.Dispose();
				hubThreadStopped = (dealsThreadStopped = null);
			}
			model.Started = false;
			model.FeederOk = false;
			_server?.Stop();
			_server = null;
			if (hubQueue != null)
			{
				hubQueue.Dispose();
				hubQueue = null;
			}
			if (dealsQueue != null)
			{
				dealsQueue.Dispose();
				dealsQueue = null;
			}
			State.TabsConfig.Save();
		}
	}

	private void OnClientConnected(object sender, ConnectionEventArgs e)
	{
		_clientId = e.Client.Guid;
		model.LogInfo($"Client connected: {_clientId}", DateTime.UtcNow);
		hubQueue.Enqueue(new ClientConnectedMessage(_clientId.ToString()));
	}

	private void OnClientDisconnected(object sender, DisconnectionEventArgs e)
	{
		model.LogInfo($"Client disconnected: {e.Client.Guid}, Reason: {e.Reason}", DateTime.UtcNow);
		_clientId = Guid.Empty;
		hubQueue.Enqueue(new ClientDisconnectedMessage());
	}

	private void OnMessageReceived(object sender, MessageReceivedEventArgs e)
	{
		string text = null;
		try
		{
			if (e.Data == null || e.Data.Length == 0)
			{
				return;
			}
			text = Encoding.UTF8.GetString(e.Data);
			if (string.IsNullOrWhiteSpace(text))
			{
				return;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(text);
			JsonElement rootElement = jsonDocument.RootElement;
			if (!rootElement.TryGetProperty("Type", out var value))
			{
				return;
			}
			switch (value.GetString())
			{
			case "RegisterRemote":
			{
				if (rootElement.TryGetProperty("Port", out var value2))
				{
					RemoteHubService.ClientConnected(value2.GetInt32(), _clientId.ToString());
				}
				break;
			}
			case "Open":
			{
				RemoteOpenCommand remoteOpenCommand = JsonSerializer.Deserialize<RemoteOpenCommand>(rootElement.GetProperty("Data").GetRawText());
				model.LogInfo($"RECV OPEN: Type={remoteOpenCommand.Type} Fill={remoteOpenCommand.Fill} Side={remoteOpenCommand.Side} Price={remoteOpenCommand.Price} Lot={remoteOpenCommand.Lot} Slippage={remoteOpenCommand.Slippage} LifetimeMs={remoteOpenCommand.LifetimeMs} Digits={remoteOpenCommand.Digits} Magic={remoteOpenCommand.Magic} PlacedType={remoteOpenCommand.PlacedType} Comment={remoteOpenCommand.Comment} QuoteId={remoteOpenCommand.QuoteId} Track={remoteOpenCommand.Track}", DateTime.UtcNow);
				RemoteHubService.ClientOpen(_clientId.ToString(), remoteOpenCommand);
				break;
			}
			case "Close":
			{
				RemoteCloseCommand remoteCloseCommand = JsonSerializer.Deserialize<RemoteCloseCommand>(rootElement.GetProperty("Data").GetRawText());
				model.LogInfo($"RECV CLOSE: Type={remoteCloseCommand.Type} Fill={remoteCloseCommand.Fill} Side={remoteCloseCommand.Side} Price={remoteCloseCommand.Price} Volume={remoteCloseCommand.Volume} Slippage={remoteCloseCommand.Slippage} LifetimeMs={remoteCloseCommand.LifetimeMs} Digits={remoteCloseCommand.Digits} Magic={remoteCloseCommand.Magic} PlacedType={remoteCloseCommand.PlacedType} Comment={remoteCloseCommand.Comment} QuoteId={remoteCloseCommand.QuoteId}", DateTime.UtcNow);
				RemoteHubService.ClientClose(_clientId.ToString(), remoteCloseCommand);
				break;
			}
			}
		}
		catch (JsonException)
		{
			model.LogWarning($"Invalid JSON from client {_clientId}: {text ?? "<null>"}", DateTime.UtcNow);
		}
		catch (Exception ex2)
		{
			model.LogError("Message error: " + ex2.Message, DateTime.UtcNow);
		}
	}

	private async Task HubThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			model.Fast.Parent = model;
			model.Fast.InitView();
			model.GapBuy = 0m;
			model.GapSell = 0m;
			prevFastAsk = 0m;
			prevFastBid = 0m;
			using ConnectorStartScope startScope = new ConnectorStartScope();
			fastConnector = startScope.Open(model.Fast, _connectorId, LogMessage);
			if (fastConnector == null)
			{
				model.LogError("Fast connector not found or not started", DateTime.UtcNow);
				ManualResetEvent failedRun = threadStop;
				failedRun.Set();
				((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
				{
					if (threadStop == failedRun)
					{
						model.Started = false;
						model.FeederOk = false;
						State.TabsConfig.Save();
					}
				}), Array.Empty<object>());
				return;
			}
			fastConnector.Tick += FastConnector_Tick;
			fastConnector.LoggedIn += FastConnector_LoggedIn;
			startScope.RememberEvents(fastConnector, FastConnector_Tick, FastConnector_LoggedIn);
			startScope.Commit();
			model.LogInfo(model.Title + " logging in...", DateTime.UtcNow);
			while (!threadStop.WaitOne(100))
			{
				if (fastConnector.IsLoggedIn())
				{
					model.LogInfo(model.Title + " logged in OK.", DateTime.UtcNow);
					break;
				}
			}
			if (!threadStop.WaitOne(0) && fastConnector.IsLoggedIn())
			{
				OnFastLogin();
			}
			while (!threadStop.WaitOne(0))
			{
				object obj = hubQueue.TryDequeue(100);
				if (obj is ClientTick tick)
				{
					List<OrderInformation> orders = PrepareOrdersForHub();
					try
					{
						if (_server != null && _clientId != Guid.Empty)
						{
							RemoteHubTick data = new RemoteHubTick(tick.Bid, tick.Ask, fastConnector.Equity, orders);
							string data2 = JsonSerializer.Serialize(new
							{
								Type = "Tick",
								Data = data
							});
							await _server.SendAsync(_clientId, data2).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch
					{
					}
					decimal ask = tick.Ask;
					decimal bid = tick.Bid;
					if (bid == 0m || ask == 0m)
					{
						continue;
					}
					bool flag = true;
					if (bid != prevFastBid)
					{
						flag = false;
					}
					if (ask != prevFastAsk)
					{
						flag = false;
					}
					decimal num = (decimal)(DateTime.UtcNow - model.Fast.Time).TotalMilliseconds;
					model.FeederOk = fastConnector.IsLoggedIn() && num < 200000m;
					if (!model.FeederOk)
					{
						flag = true;
					}
					if (bid > ask || ask <= 0m)
					{
						flag = true;
					}
					if (!flag)
					{
						model.Fast.CalculateViewSpread(model.Point);
						prevFastBid = bid;
						prevFastAsk = ask;
						OrderInformation orderInformation = orders.FirstOrDefault();
						if (orderInformation == null)
						{
							model.Fast.Volume = 0m;
						}
						else
						{
							model.Fast.Volume = orderInformation.Volume * (decimal)orders.Count;
						}
						model.Fast.Balance = fastConnector.Equity;
						model.Fast.PingMs = fastConnector.PingMs;
					}
				}
				else if (obj is OrderOpenResult res)
				{
					try
					{
						if (_server != null && _clientId != Guid.Empty)
						{
							List<OrderInformation> orders2 = PrepareOrdersForHub();
							RemoteHubOpenResult data3 = new RemoteHubOpenResult(res, orders2);
							string data4 = JsonSerializer.Serialize(new
							{
								Type = "OpenResult",
								Data = data3
							});
							await _server.SendAsync(_clientId, data4).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch
					{
					}
				}
				else if (obj is OrderCloseResult res2)
				{
					try
					{
						if (_server != null && _clientId != Guid.Empty)
						{
							RemoteHubCloseResult data5 = new RemoteHubCloseResult(res2, PrepareOrdersForHub());
							string data6 = JsonSerializer.Serialize(new
							{
								Type = "CloseResult",
								Data = data5
							});
							await _server.SendAsync(_clientId, data6).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch
					{
					}
				}
				else if (obj is ClientConnectedMessage clientConnectedMessage)
				{
					if (Guid.TryParse(clientConnectedMessage.ClientId, out var result))
					{
						_clientId = result;
					}
				}
				else if (obj is ClientDisconnectedMessage)
				{
					_clientId = Guid.Empty;
				}
			}
			dealsThreadStopped.WaitOne();
			if (stopOrders.CloseRequested)
			{
				foreach (IGrouping<(string, int, int, FillPolicy, int, int, int, int), KeyValuePair<string, (string, RemoteOpenCommand)>> item in from p in opened
					group p by (Symbol: p.Value.Symbol, Magic: p.Value.Command.Magic, Track: p.Value.Command.Track, Fill: p.Value.Command.Fill, Slippage: p.Value.Command.Slippage, LifetimeMs: p.Value.Command.LifetimeMs, Digits: p.Value.Command.Digits, PlacedType: p.Value.Command.PlacedType))
				{
					(string, int, int, FillPolicy, int, int, int, int) key = item.Key;
					StrategyStopOrders.Close(stopOrders, fastConnector, key.Item1, key.Item2, key.Item3, model.Fast.Bid, model.Fast.Ask, key.Item4, key.Item5, key.Item6, key.Item7, model.LogError, model.LogInfo, key.Item8, null, item.Select((KeyValuePair<string, (string Symbol, RemoteOpenCommand Command)> p) => p.Key).ToHashSet());
				}
			}
			RemoteHubService.Free(model.RemotePort);
			_server?.Stop();
			_server?.Dispose();
			_server = null;
			fastConnector.Tick -= FastConnector_Tick;
			fastConnector.LoggedIn -= FastConnector_LoggedIn;
			ConnectorsFactory.Current.Release(fastConnector, model.Fast.CacheKey, LogMessage);
		}
		finally
		{
			ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			stopOrders.Running = false;
			hubThreadStopped.Set();
		}
	}

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private async Task DealsThreadProc()
	{
		try
		{
			await ProcessDeals().ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			dealsThreadStopped.Set();
		}
	}

	private async Task ProcessDeals()
	{
		await CancellationToken.None.DelayAsync(5).ConfigureAwait(continueOnCapturedContext: false);
		while (!threadStop.WaitOne(0))
		{
			object obj = dealsQueue.TryDequeue(100);
			if (obj is RemoteOpenCommand remoteOpenCommand)
			{
				model.LogInfo($"OPEN CMD: Type={remoteOpenCommand.Type} Fill={remoteOpenCommand.Fill} Side={remoteOpenCommand.Side} Price={remoteOpenCommand.Price} Lot={remoteOpenCommand.Lot} Slippage={remoteOpenCommand.Slippage} LifetimeMs={remoteOpenCommand.LifetimeMs} Digits={remoteOpenCommand.Digits} Magic={remoteOpenCommand.Magic} PlacedType={remoteOpenCommand.PlacedType} Comment={remoteOpenCommand.Comment} QuoteId={remoteOpenCommand.QuoteId} Track={remoteOpenCommand.Track}", DateTime.UtcNow);
				string symbol = model.Fast.Symbol;
				OrderOpenResult orderOpenResult = fastConnector.Open(new OrderOpenRequest
				{
					Fill = remoteOpenCommand.Fill,
					CancelToken = threadStop,
					Symbol = symbol,
					Price = remoteOpenCommand.Price,
					Lot = remoteOpenCommand.Lot,
					Side = remoteOpenCommand.Side,
					Slippage = remoteOpenCommand.Slippage,
					Type = remoteOpenCommand.Type,
					LifeTimeMs = remoteOpenCommand.LifetimeMs,
					Digits = remoteOpenCommand.Digits,
					Magic = remoteOpenCommand.Magic,
					PlacedType = remoteOpenCommand.PlacedType,
					Comment = remoteOpenCommand.Comment,
					QuoteId = remoteOpenCommand.QuoteId,
					Track = remoteOpenCommand.Track
				});
				if (orderOpenResult != null && string.IsNullOrEmpty(orderOpenResult.Error) && !string.IsNullOrEmpty(orderOpenResult.Id))
				{
					opened[orderOpenResult.Id] = (symbol, remoteOpenCommand);
				}
				hubQueue.Enqueue(orderOpenResult);
			}
			else if (obj is RemoteCloseCommand remoteCloseCommand)
			{
				model.LogInfo($"CLOSE CMD: Type={remoteCloseCommand.Type} Fill={remoteCloseCommand.Fill} Side={remoteCloseCommand.Side} Price={remoteCloseCommand.Price} Volume={remoteCloseCommand.Volume} Slippage={remoteCloseCommand.Slippage} LifetimeMs={remoteCloseCommand.LifetimeMs} Digits={remoteCloseCommand.Digits} Magic={remoteCloseCommand.Magic} PlacedType={remoteCloseCommand.PlacedType} Comment={remoteCloseCommand.Comment} QuoteId={remoteCloseCommand.QuoteId}", DateTime.UtcNow);
				OrderCloseResult item = fastConnector.Close(new OrderCloseRequest
				{
					Fill = remoteCloseCommand.Fill,
					CancelToken = threadStop,
					Symbol = model.Fast.Symbol,
					OrderId = remoteCloseCommand.OrderId,
					Price = remoteCloseCommand.Price,
					Volume = remoteCloseCommand.Volume,
					Side = remoteCloseCommand.Side,
					Slippage = remoteCloseCommand.Slippage,
					Type = remoteCloseCommand.Type,
					LifetimeMs = remoteCloseCommand.LifetimeMs,
					Digits = remoteCloseCommand.Digits,
					Magic = remoteCloseCommand.Magic,
					PlacedType = remoteCloseCommand.PlacedType,
					Comment = remoteCloseCommand.Comment,
					QuoteId = remoteCloseCommand.QuoteId
				});
				hubQueue.Enqueue(item);
			}
		}
	}

	private void OnFastLogin()
	{
		fastConnector.Subscribe(model.Fast.Symbol, model.Fast.GetSymbolId());
	}

	private void FastConnector_LoggedIn(object sender, EventArgs e)
	{
		OnFastLogin();
	}

	private List<OrderInformation> PrepareOrdersForHub()
	{
		try
		{
			if (fastConnector != null)
			{
				return fastConnector.GetOrders(model.Fast.Symbol, 0, 0);
			}
		}
		catch
		{
		}
		return new List<OrderInformation>();
	}

	private void FastConnector_Tick(object sender, TickEventArgs e)
	{
		if (e.Symbol == model.Fast.Symbol)
		{
			model.Fast.CalculateTpsForNewTick();
			model.Fast.Bid = e.Bid;
			model.Fast.Ask = e.Ask;
			model.Fast.Time = DateTime.UtcNow;
			hubQueue.Enqueue(new ClientTick(e.Bid, e.Ask));
		}
	}

	public void ClientConnected(string clientId)
	{
		model.LogInfo("Client connected", DateTime.UtcNow);
		hubQueue.Enqueue(new ClientConnectedMessage(clientId));
	}

	public void ClientDisconnected()
	{
		model.LogInfo("Client disconnected", DateTime.UtcNow);
		hubQueue.Enqueue(new ClientDisconnectedMessage());
	}

	public void ClientOpen(RemoteOpenCommand cmd)
	{
		dealsQueue.Enqueue(cmd);
	}

	public void ClientClose(RemoteCloseCommand cmd)
	{
		dealsQueue.Enqueue(cmd);
	}}
