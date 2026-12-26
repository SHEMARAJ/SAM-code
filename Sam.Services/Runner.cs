using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Serilog;
using Westernpips.Private7.Cloud.Abstractions;

namespace Sam.Services;

public class Runner : IDisposable
{
	private readonly AssemblyLoadContext context;

	public ICloudStrategyFactory Factory { get; }

	public bool IncompatibleVersion { get; }

	public Runner(byte[] data)
	{
		try
		{
			context = new AssemblyLoadContext(Guid.NewGuid().ToString("N"), isCollectible: true);
			using MemoryStream assembly = new MemoryStream(data);
			Type[] types = context.LoadFromStream(assembly).GetTypes();
			foreach (Type type in types)
			{
				if (type.Name.StartsWith("StrategyCore"))
				{
					CloudStrategyAttribute customAttribute = type.GetCustomAttribute<CloudStrategyAttribute>();
					CloudStrategyAttribute customAttribute2 = typeof(ICloudStrategyFactory).GetCustomAttribute<CloudStrategyAttribute>();
					if (customAttribute != null && customAttribute2 != null && customAttribute.Version == customAttribute2.Version)
					{
						Factory = Activator.CreateInstance(type) as ICloudStrategyFactory;
					}
					else
					{
						IncompatibleVersion = true;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, ex.Message);
		}
	}

	public void Dispose()
	{
		context?.Unload();
		GC.SuppressFinalize(this);
	}
}
