using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Sam.Connectors.Clients;
using Sam.Services;

namespace Sam.Helpers;

public static class HiddenLogs
{
	private static Channel<T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83> _channel;

	private static CancellationTokenSource _cts;

	public static void Start()
	{
		_channel = Channel.CreateUnbounded<T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83>();
		_cts = new CancellationTokenSource();
		ProcessQueueAsync(_cts.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task PushAsync(T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83 data)
	{
		await _channel.Writer.WriteAsync(data).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task ProcessQueueAsync(CancellationToken cancellationToken)
	{
		_ = 1;
		try
		{
			await foreach (T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83 item in _channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (Global.ApiClient != null)
				{
					new T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB();
					T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB.Save(item);
				}
			}
		}
		catch
		{
		}
	}

	public static void Dispose()
	{
		if (_cts != null)
		{
			_channel.Writer.Complete();
			_cts.Cancel();
			_cts.Dispose();
			_cts = null;
			_channel = null;
		}
	}
}
