using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using WP.MarketDataFeed.Dto.Enum;
using WP.MarketDataFeed.Dto.Models;
using WP.MarketDataFeed.Dto.Models.Response;
using WP.MarketDataFeed.Dto.Models.Streaming;
using WP.MarketDataFeed.TCP.Client;
using Westernpips.Private7;
using Sam.Connectors.Models;
using Sam.Services;

namespace Sam.Connectors.Clients;

public class FastFeedDataFeedClient : ConnectorBase
{
	private readonly FastFeedBaseConnectionModel _model;

	private readonly string _viewId;

	private long _isAuthorizd;

	private ITcpClient _client;

	private readonly ConcurrentDictionary<string, TickEventArgs> _idToTick = new ConcurrentDictionary<string, TickEventArgs>();

	private readonly DatafeedConnectionOptions _options;

	private readonly object _lifecycleSync = new object();

	private Task _lifecycleTask = Task.CompletedTask;

	private long _runState;

	public override bool ValidateConfig(out string erorrMessage)
	{
		if (string.IsNullOrWhiteSpace(_options.Password))
		{
			if (string.IsNullOrWhiteSpace(State.OptionsConfig.WPFeed.Password))
			{
				erorrMessage = "Fast feed can`t stast because of Datafeed password not set";
				return false;
			}
			_options.Password = State.OptionsConfig.WPFeed.Password;
		}
		if (string.IsNullOrWhiteSpace(_options.Login))
		{
			if (string.IsNullOrWhiteSpace(State.OptionsConfig.WPFeed.Login))
			{
				erorrMessage = "Fast feed can`t stast because of Datafeed username not set";
				return false;
			}
			_options.Login = State.OptionsConfig.WPFeed.Login;
		}
		erorrMessage = string.Empty;
		return true;
	}

	public FastFeedDataFeedClient(FastFeedBaseConnectionModel model, Guid clientId)
	{
		_options = new DatafeedConnectionOptions
		{
			Host = model.Host,
			Port = model.Port,
			Login = model.Login,
			Password = model.Password,
			HeartBeatIntervalMls = 5000L
		};
		_client = model.FastFeedConnectionType switch
		{
			FastFeedConnectionType.TcpV3 => TcpClientFactory.CreateTcpV3(_options, Logger), 
			FastFeedConnectionType.TcpV4 => TcpClientFactory.CreateTcpV4(_options, Logger, "https://id.westernpips.com"), 
			_ => TcpClientFactory.CreateTcpV4(_options, Logger, "https://id.westernpips.com"), 
		};
		_client.Events.OnNewTick += Events_OnNewTick;
		_client.Events.OnStarted += Events_OnStarted;
		_client.Events.OnStopped += Events_OnStopped;
		_client.Events.OnReconnected += Events_OnReconnected;
		_client.Events.OnNewAcknowledgement += Events_OnNewAcknowledgement;
		_client.Events.OnNewException += Events_OnNewException;
		_model = model;
		_viewId = model.UIShortName();
		PingEndpoint = _options.Host;
	}

	private void Events_OnNewAcknowledgement(MessageType arg1, ITcpBaseMessage arg2)
	{
		if (arg1 == MessageType.Logon)
		{
			Interlocked.Exchange(ref _isAuthorizd, 1L);
			OnLoggedIn();
			Logger.LogInformation("Connected fast feed");
		}
	}

	public override string ViewId()
	{
		return "WPFast Sources";
	}

	private async Task Events_OnReconnected(CancellationToken cancellationToken)
	{
		Logger.LogWarning("Reconnected");
		await _client.Subscribe(_idToTick.Keys.ToArray(), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private void Events_OnNewException(Error error, MessageType type, ITcpBaseMessage message)
	{
		if (!string.IsNullOrEmpty(error.Descriptions) && error.Descriptions.Contains("Maximum number of sessions exceeded", StringComparison.Ordinal))
		{
			OnLimitExceeded(string.IsNullOrWhiteSpace(_model.Name) ? _viewId : _model.Name);
		}
	}

	private void Events_OnStopped()
	{
		Interlocked.Exchange(ref _isAuthorizd, 0L);
		Logger.LogInformation("Stopped TCP Connector");
	}

	private void Events_OnStarted()
	{
		Logger.LogInformation("Started TCP Connector");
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

	public override bool IsLoggedIn()
	{
		return Interlocked.Read(in _isAuthorizd) == 1;
	}

	public override void Start()
	{
		lock (_lifecycleSync)
		{
			if (Interlocked.CompareExchange(ref _runState, 1L, 0L) == 0L)
			{
				_lifecycleTask = StartCore(_lifecycleTask);
			}
		}
	}

	public override void Stop(bool wait)
	{
		Task lifecycleTask;
		lock (_lifecycleSync)
		{
			if (Interlocked.CompareExchange(ref _runState, 0L, 1L) == 1)
			{
				Task previousTask = _lifecycleTask;
				_lifecycleTask = Task.Run(() => StopCore(previousTask));
			}
			lifecycleTask = _lifecycleTask;
		}
		if (wait)
		{
			try
			{
				lifecycleTask.GetAwaiter().GetResult();
			}
			catch
			{
			}
		}
	}

	private async Task StartCore(Task previous)
	{
		try
		{
			await previous.ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
		if (Interlocked.Read(in _runState) != 1)
		{
			return;
		}
		try
		{
			await _client.Start(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Interlocked.CompareExchange(ref _runState, 0L, 1L);
			OnLogError(ViewId() + " error connected: " + ex.Message + ". Please check your credentials.");
		}
	}

	private async Task StopCore(Task previous)
	{
		try
		{
			await previous.ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
		Interlocked.Exchange(ref _isAuthorizd, 0L);
		try
		{
			await _client.Stop(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			OnLogError(ex.Message);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		if (!_idToTick.ContainsKey(symbol) && _client.Subscribe(new _003C_003Ez__ReadOnlySingleElementList<string>(symbol)))
		{
			_idToTick.TryAdd(symbol, new TickEventArgs
			{
				SymbolId = id,
				Symbol = symbol
			});
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		if (_client.Unsubscribe(new _003C_003Ez__ReadOnlySingleElementList<string>(symbol)))
		{
			_idToTick.Remove(symbol, out var _);
		}
	}

	private void Events_OnNewTick(TickData tick)
	{
		if (_idToTick.TryGetValue(tick.Symbol.Symbol, out var value))
		{
			value.Bid = tick.Bid.GetValueOrDefault();
			value.Ask = tick.Ask.GetValueOrDefault();
			OnTick(value);
		}
	}

	protected override void OnDisposed()
	{
		Stop(wait: true);
		_client.Dispose();
		_client.Events.OnNewTick -= Events_OnNewTick;
		_client.Events.OnStarted -= Events_OnStarted;
		_client.Events.OnStopped -= Events_OnStopped;
		_client.Events.OnReconnected -= Events_OnReconnected;
		_client.Events.OnNewAcknowledgement -= Events_OnNewAcknowledgement;
		_client.Events.OnNewException -= Events_OnNewException;
	}
}
