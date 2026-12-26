using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Sam.Services;

namespace Sam.Windows.MainWindow.BackgroundTasks;

public class LicenseChecker(TimeSpan interval) : BackgroundTaskBase(interval)
{
	private bool isLicenseValid = true;

	protected override async Task ExecuteAsync(CancellationToken token)
	{
		using TcpClient client = new TcpClient();
		await client.ConnectAsync(Global.ServerWesternPips, 9005, token).ConfigureAwait(continueOnCapturedContext: false);
		using NetworkStream stream = client.GetStream();
		string text = "e2f1c7a2-8b3d-4c1a-9e2a-1b2c3d4e5f6a";
		byte[] bytes = Encoding.UTF8.GetBytes(Global.Login + ":" + text);
		await stream.WriteAsync(bytes, 0, bytes.Length, token).ConfigureAwait(continueOnCapturedContext: false);
		byte[] buffer = new byte[256];
		int count = await stream.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(continueOnCapturedContext: false);
		if (!(Encoding.UTF8.GetString(buffer, 0, count).Trim() == "ipold") || !isLicenseValid)
		{
			return;
		}
		isLicenseValid = false;
		Application current = Application.Current;
		Dispatcher dispatcher = ((current != null) ? ((DispatcherObject)current).Dispatcher : null);
		if (dispatcher == null)
		{
			return;
		}
		await dispatcher.InvokeAsync((Action)(() =>
		{
			Window window = Application.Current?.MainWindow;
			bool topmost = window?.Topmost ?? false;
			if (window != null)
			{
				window.Topmost = true;
			}
			try
			{
				MessageWindow.Show("Ip address error.", MessageWindowType.Error);
			}
			finally
			{
				if (window != null)
				{
					window.Topmost = topmost;
				}
			}
		})).Task.ConfigureAwait(continueOnCapturedContext: false);
		await dispatcher.InvokeAsync((Action)(() =>
		{
			Application.Current.Shutdown(0);
		})).Task.ConfigureAwait(continueOnCapturedContext: false);
	}
}
