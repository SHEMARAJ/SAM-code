using System;
using System.Threading;
using Westernpips.Private7.Cloud.Abstractions;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Shared;

namespace Sam.Services;

public class FactoryClient(string featureCode, TradeModelBase model)
{
	private readonly string featureCode = featureCode;

	private readonly TradeModelBase model = model;

	public bool IncompatibleVersion { get; private set; }

	private byte[] GetRaw()
	{
		try
		{
			using RestClient restClient = new RestClient(Global.ServerStrategiesAddress);
			return Convert.FromBase64String(restClient.Post<string>("api/strategies", Json.ToBase64(model), CancellationToken.None).Response);
		}
		catch
		{
			return Array.Empty<byte>();
		}
	}

	public T CreateStrategy<T>(Func<ICloudStrategyFactory, T> strategyCreator, Action<string, DateTime> logError) where T : class
	{
		T val = null;
		using Runner runner = new Runner(GetRaw());
		if (runner.Factory != null)
		{
			val = strategyCreator(runner.Factory);
		}
		if (val == null)
		{
			logError("Strategy initialization error.", DateTime.UtcNow);
			if (IncompatibleVersion)
			{
				logError("Please update the software to latest version.", DateTime.UtcNow);
			}
		}
		return val;
	}

	public ICloudStrategyFactory CreateStrategyFactory(byte[] rawasm)
	{
		using Runner runner = new Runner(GetRaw());
		if (runner.Factory != null)
		{
			return runner.Factory;
		}
		return null;
	}
}
