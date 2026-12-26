using System;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using Sam.Helpers;

namespace Sam.Connectors;

internal class ConnectorPingTask : BackgroundTaskBase
{
	private readonly ConnectorBase connector;

	internal ConnectorPingTask(TimeSpan interval, ConnectorBase connector)
		: base(interval)
	{
		this.connector = connector;
	}

	protected override async Task ExecuteAsync(CancellationToken token)
	{
		if (token.IsCancellationRequested)
		{
			return;
		}
		string pingEndpoint = connector.PingEndpoint;
		try
		{
			using Ping ping = new Ping();
			PingReply pingReply = await ping.SendPingAsync(pingEndpoint).ConfigureAwait(continueOnCapturedContext: false);
			if (pingReply.Status == IPStatus.Success)
			{
				connector.PingMs = pingReply.RoundtripTime.ToString();
			}
		}
		catch
		{
		}
	}
}
