using System;
using System.Collections.Concurrent;
using System.Threading;
using Serilog;
using Westernpips.Private7;
using Sam.Connectors.Clients;
using Sam.Connectors.Models;

namespace Sam.Connectors;

public class ConnectorsFactory
{
	private readonly ConcurrentDictionary<string, ConnectorRefs> _connections = new ConcurrentDictionary<string, ConnectorRefs>();

	private long _isClosed;

	public static readonly ConnectorsFactory Current = new ConnectorsFactory();

	public static event Action<Guid, LogEventArgs> OnFactoryLogMessage;

	public IConnector CreateRemoteConnector(Guid id, string name, string symbolName)
	{
		return CreateCachedConnection(id, name, () => new RemoteClient(symbolName));
	}

	public IConnector CreateCTraderFix(Guid id, CTraderFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new CTraderFixClient(model.Login, model.Password, model.LoginTrade, model.PasswordTrade, extrapath, model.TradeSession, model.UseLogging, model.Netting));
	}

	public IConnector CreateGCexFix(Guid id, GCexFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new GCexFixClient(model.Account, model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateLMaxFix(Guid id, LMaxFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new LMaxFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateLMaxApi(Guid id, LMaxApiConnectionModel model)
	{
		model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new LMaxApiClient(model.Login, model.Password, model.Url));
	}

	public IConnector CreateRithmic(Guid id, RithmicConnectionModel model)
	{
		model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new RithmicClient(model, model.TradeSession, model.Logging));
	}

	public IConnector CreateActivFin(Guid id, ActivFinConnectionModel model)
	{
		model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new ActivFinClient(model.Login, model.Password, model.Url, model.ServiceId));
	}

	public IConnector CreateFastMatch(Guid id, FastMatchConnectionModel model)
	{
		model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new FastMatchClient(model.IP, model.Port, model.Login, model.Password, model.ConnectionType));
	}

	public IConnector CreateFxcmFix(Guid id, FxcmFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new FxcmFixClient(model.Login, model.Password, model.Account, model.TargetSubIdQuote, model.TargetSubIdTrade, extrapath));
	}

	public IConnector CreateFlexTradeFix(Guid id, FlexTradeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new FlexTradeFixClient(model.Login, model.Password, extrapath));
	}

	public IConnector CreateGoldIMatrixFix(Guid id, GoldIMatrixFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new GoldIMatrixFixClient(model.Login, model.Password, model.Account, extrapath));
	}

	public IConnector CreateFortexFix(Guid id, FortexFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new FortexFixClient(model, extrapath));
	}

	public IConnector CreateFxPigFix(Guid id, FxPigFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new FxPigFixClient(model.Login, model.Password, extrapath));
	}

	public IConnector CreateTraderMadeFix(Guid id, TraderMadeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new TraderMadeFixClient(model.Login, model.Password, extrapath));
	}

	public IConnector CreateXenFinFix(Guid id, XenFinFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new XenFinFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateCelerFix(Guid id, CelerFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new CelerFixClient(model.Login, model.Password, extrapath));
	}

	public IConnector CreateIntegralFix(Guid id, IntegralFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new IntegralFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateJust2tradeFix(Guid id, Just2tradeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new Just2tradeFixClient(model.Login, model.Password, model.LoginTrade, model.PasswordTrade, extrapath, model.TradeSession, model.UseLogging, model.Netting));
	}

	public IConnector CreateDukasFix(Guid id, DukasFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new DukasFixClient(model.Login, model.Password, extrapath));
	}

	public IConnector CreatePrimeXmFix(Guid id, PrimeXMFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new PrimeXmFixClient(model.Account, model.LoginTrade, model.PasswordTrade, model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateMatchTradeFix(Guid id, MatchTradeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new MatchTradeFixClient(model.Account, model.LoginTrade, model.PasswordTrade, model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateSolidFxFix(Guid id, SolidFxFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new SolidFxFixClient(model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateMaxxTraderFix(Guid id, MaxxTraderFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new MaxxTraderFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateSpotexFix(Guid id, SpotexFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new SpotexFixClient(model.Login, model.Password, model.LoginTrade, model.PasswordTrade, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateRoeFix(Guid id, RoeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new RoeFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateOgmFix(Guid id, OgmFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new OgmFixClient(model.Login, model.Password, model.Account, extrapath));
	}

	public IConnector CreateDxFeedFix(Guid id, DxFeedFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new DxFeedFixClient(extrapath, model.UseLogging));
	}

	public IConnector CreateCboeFix(Guid id, CboeFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new CboeFixClient(extrapath, model.Login, model.Password, model.UseLogging));
	}

	public IConnector CreateCboeItchFix(Guid id, CboeItchFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new CboeItchFixClient(model, extrapath));
	}

	public IConnector CreateEuronextFix(Guid id, EuronextFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new EuronextFixClient(extrapath));
	}

	public IConnector CreateExchange24Fix(Guid id, Exchange24FixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new Exchange24FixClient(extrapath, model.Login, model.Password, model.UseLogging));
	}

	public IConnector CreateOneZeroFix(Guid id, OneZeroFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new OneZeroFixClient(model.Login, model.Password, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateCfhFix(Guid id, CfhFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new CfhFixClient(model.Login, model.Password, model.Account, extrapath, model.TradeSession));
	}

	public IConnector CreateExanteFix(Guid id, ExanteFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new ExanteFixClient(model.Login, model.Password, model.Account, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateSaxoFix(Guid id, SaxoFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new SaxoFixClient(model.LoginTrade, model.PasswordTrade, model.Login, model.Password, model.Account, extrapath, model.TradeSession, model.UseLogging));
	}

	public IConnector CreateXtrdFix(Guid id, XtrdFixConnectionModel model)
	{
		string extrapath = model.SaveConfig();
		return CreateCachedConnection(id, model.Name, () => new XtrdFixClient(extrapath, model));
	}

	public IConnector CreateMetatrader4(Guid id, MT4ConnectionModel model, bool hiddenLogs)
	{
		string text = model.Server;
		if (string.IsNullOrEmpty(text))
		{
			text = "127.0.0.1:8080";
		}
		bool ipAddress = text.Contains(':');
		string extrapath = (ipAddress ? text : model.SaveConfig());
		return CreateCachedConnection(id, model.Name, () => new Metatrader4Client(model.Login, model.Password, extrapath, hiddenLogs, ipAddress));
	}

	public IConnector CreateMetatrader4EA(Guid id, MT4EAConnectionModel model, bool hiddenLogs)
	{
		return CreateCachedConnection(id, model.Name, () => new Metatrader4EAClient(model.Port, hiddenLogs));
	}

	public IConnector CreateMetatrader5(Guid id, MT5ConnectionModel model, bool hiddenLogs)
	{
		return CreateCachedConnection(id, model.Name, () => new Metatrader5Client(model.Login, model.Password, model.Srv, hiddenLogs));
	}

	public IConnector CreateMetatrader5EA(Guid id, MT5EAConnectionModel model, bool hiddenLogs)
	{
		return CreateCachedConnection(id, model.Name, () => new Metatrader5EAClient(model.Port, hiddenLogs));
	}

	public IConnector CreateCcxt(Guid id, CcxtConnectionModel model)
	{
		return CreateCachedConnection(id, model.Name, () => new CcxtCryptoClient(model));
	}

	public IConnector CreateTcpV3Connection(Guid id, FastFeedBaseConnectionModel model)
	{
		FastFeedBaseConnectionModel model2 = model.CreateForClient();
		return CreateCachedConnection(id, model.Name, () => new FastFeedDataFeedClient(model2, id));
	}

	public IConnector CreateBJFFeed(Guid tabId, BJFFeedBaseConnectionModel model)
	{
		return CreateCachedConnection(tabId, model.Name, () => new BJFFeedClient(model));
	}

	private IConnector CreateCachedConnection(Guid tabId, string name, Func<IConnector> connectionFactory)
	{
		if (Interlocked.Read(in _isClosed) == 1)
		{
			return null;
		}
		if (connectionFactory == null)
		{
			throw new ArgumentNullException("connectionFactory");
		}
		ConnectorRefs orAdd = _connections.GetOrAdd(name, (string _) =>
		{
			IConnector connector2;
			try
			{
				connector2 = connectionFactory();
			}
			catch (Exception ex2)
			{
				OnFactoryLogMessage?.Invoke(tabId, new LogEventArgs(LogEventType.Error, "Can't start " + name + ": " + ex2.Message));
				Log.Error(ex2, "Can't start {Name}: {Message}", name, ex2.Message);
				return (ConnectorRefs)null;
			}
			if (!connector2.ValidateConfig(out var erorrMessage2))
			{
				OnFactoryLogMessage?.Invoke(tabId, new LogEventArgs(LogEventType.Error, "Can't start " + name + ": " + erorrMessage2));
				connector2.Dispose();
				return (ConnectorRefs)null;
			}
			connector2.Start();
			return new ConnectorRefs
			{
				Connector = connector2,
				RefsCounter = 0
			};
		});
		if (orAdd == null)
		{
			_connections.TryRemove(name, out var _);
			return null;
		}
		lock (orAdd.Sync)
		{
			if (orAdd.Connector.IsDisposed)
			{
				SafeStopAndDispose(orAdd.Connector);
				IConnector connector;
				try
				{
					connector = connectionFactory();
				}
				catch (Exception ex)
				{
					OnFactoryLogMessage?.Invoke(tabId, new LogEventArgs(LogEventType.Error, "Can't start " + name + ": " + ex.Message));
					Log.Error(ex, "Can't start {Name}: {Message}", name, ex.Message);
					return null;
				}
				if (!connector.ValidateConfig(out var erorrMessage))
				{
					OnFactoryLogMessage?.Invoke(tabId, new LogEventArgs(LogEventType.Error, "Can't start " + name + ": " + erorrMessage));
					connector.Dispose();
					return null;
				}
				connector.Start();
				orAdd.Connector = connector;
			}
			orAdd.RefsCounter++;
			return orAdd.Connector;
		}
	}

	public bool TryCloseConnector(string name)
	{
		if (Interlocked.Read(in _isClosed) == 1)
		{
			return true;
		}
		if (!_connections.TryGetValue(name, out var value))
		{
			return false;
		}
		lock (value.Sync)
		{
			if (value.RefsCounter <= 0)
			{
				return false;
			}
			value.RefsCounter--;
			if (value.RefsCounter > 0)
			{
				return false;
			}
			if (_connections.TryRemove(name, out var value2))
			{
				SafeStopAndDispose(value2.Connector);
			}
			return true;
		}
	}

	public bool Release(IConnector connector, string cacheKey, EventHandler<LogEventArgs> logMessage)
	{
		if (connector != null && logMessage != null)
		{
			try
			{
				connector.LogMessage -= logMessage;
			}
			catch
			{
			}
		}
		if (!string.IsNullOrEmpty(cacheKey))
		{
			if (TryCloseConnector(cacheKey))
			{
				return true;
			}
			if (_connections.ContainsKey(cacheKey))
			{
				return false;
			}
		}
		SafeDispose(connector);
		return connector != null;
	}

	public void CloseAll()
	{
		if (Interlocked.Exchange(ref _isClosed, 1L) == 1)
		{
			return;
		}
		foreach (ConnectorRefs value in _connections.Values)
		{
			lock (value.Sync)
			{
				try
				{
					value.RefsCounter = 0;
					SafeStopAndDispose(value.Connector);
				}
				catch
				{
				}
			}
		}
		_connections.Clear();
	}

	private static void SafeStopAndDispose(IConnector connector)
	{
		if (connector != null)
		{
			try
			{
				connector.Stop(wait: true);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.Message);
			}
			SafeDispose(connector);
		}
	}

	private static void SafeDispose(IConnector connector)
	{
		if (connector == null)
		{
			return;
		}
		try
		{
			connector.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, ex.Message);
		}
	}
}
