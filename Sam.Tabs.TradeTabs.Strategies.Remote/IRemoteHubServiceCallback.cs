namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public interface IRemoteHubServiceCallback
{
	void ClientConnected(string clientId);

	void ClientDisconnected();

	void ClientOpen(RemoteOpenCommand cmd);

	void ClientClose(RemoteCloseCommand cmd);
}
