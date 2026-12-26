using System.Collections.Generic;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public static class RemoteHubService
{
	private static readonly Dictionary<string, int> clientIdToPort = new Dictionary<string, int>();

	private static readonly Dictionary<int, IRemoteHubServiceCallback> tabs = new Dictionary<int, IRemoteHubServiceCallback>();

	public static void Register(int port, IRemoteHubServiceCallback callback)
	{
		lock (tabs)
		{
			tabs[port] = callback;
		}
	}

	public static void Free(int port)
	{
		lock (tabs)
		{
			tabs.Remove(port);
		}
	}

	public static void ClientConnected(int port, string clientId)
	{
		lock (tabs)
		{
			if (tabs.TryGetValue(port, out var value))
			{
				clientIdToPort[clientId] = port;
				value.ClientConnected(clientId);
			}
		}
	}

	public static void ClientDisconnected(string clientId)
	{
		lock (tabs)
		{
			if (clientIdToPort.TryGetValue(clientId, out var value))
			{
				if (tabs.TryGetValue(value, out var value2))
				{
					value2.ClientDisconnected();
				}
				clientIdToPort.Remove(clientId);
			}
		}
	}

	public static void ClientOpen(string clientId, RemoteOpenCommand cmd)
	{
		lock (tabs)
		{
			if (clientIdToPort.TryGetValue(clientId, out var value) && tabs.TryGetValue(value, out var value2))
			{
				value2.ClientOpen(cmd);
			}
		}
	}

	public static void ClientClose(string clientId, RemoteCloseCommand cmd)
	{
		lock (tabs)
		{
			if (clientIdToPort.TryGetValue(clientId, out var value) && tabs.TryGetValue(value, out var value2))
			{
				value2.ClientClose(cmd);
			}
		}
	}
}
