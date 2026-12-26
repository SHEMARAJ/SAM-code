using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Serilog;
using Sam.Connectors.Models;
using ccxt;

namespace Sam.Connectors;

public static class CcxtExchangeList
{
	public record ExchangeInfo(string Id, string DisplayName, bool Password, bool Uid, bool Login);

	private static volatile ExchangeInfo[] exchanges = Array.Empty<ExchangeInfo>();

	private static Task<ExchangeInfo[]> prepareTask = Task.FromResult(exchanges);

	public static Task<ExchangeInfo[]> PrepareExchanges()
	{
		Task<ExchangeInfo[]> task = prepareTask;
		if (!task.IsCompleted || task.IsFaulted)
		{
			return task;
		}
		return prepareTask = Task.Run(() =>
		{
			try
			{
				exchanges = BuildExchanges();
				Log.Information("CcxtExchangeList prepared: {Count} exchanges", exchanges.Length);
			}
			catch (Exception exception)
			{
				Log.Error(exception, "CcxtExchangeList prepare failed");
			}
			return exchanges;
		});
	}

	private static ExchangeInfo[] BuildExchanges()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		Type typeFromHandle = typeof(Exchange);
		List<Type> list = new List<Type>();
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			Type[] array;
			try
			{
				array = assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				array = ex.Types.Where((Type t) => t != null).ToArray();
			}
			catch
			{
				continue;
			}
			Type[] array2 = array;
			foreach (Type type in array2)
			{
				if (type.IsClass && !type.IsAbstract && !type.IsGenericType && type.IsSubclassOf(typeFromHandle))
				{
					list.Add(type);
				}
			}
		}
		string[] source = new string[8] { "usdm", "coinm", "us", "futures", "eu", "international", "dm", "fipro" };
		HashSet<string> names = list.Select((Type t) => t.Name).ToHashSet(StringComparer.Ordinal);
		List<ExchangeInfo> list2 = new List<ExchangeInfo>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Type item in list)
		{
			string id = item.Name;
			if (hashSet.Add(id) && string.IsNullOrEmpty(source.FirstOrDefault((string s) =>
			{
				if (id.EndsWith(s, StringComparison.OrdinalIgnoreCase))
				{
					HashSet<string> source2 = names;
					string text2 = id;
					int length = s.Length;
					return source2.Contains(text2.Substring(0, text2.Length - length), StringComparer.OrdinalIgnoreCase);
				}
				return false;
			})))
			{
				try
				{
					Exchange exchange = (Exchange)Activator.CreateInstance(item, new object[1]);
					bool credential = GetCredential(exchange, "password");
					bool credential2 = GetCredential(exchange, "uid");
					bool credential3 = GetCredential(exchange, "login");
					string text = exchange.name as string;
					string displayName = Capitalize(string.IsNullOrEmpty(text) ? id : text);
					list2.Add(new ExchangeInfo(id.ToLowerInvariant(), displayName, credential, credential2, credential3));
				}
				catch
				{
				}
			}
		}
		stopwatch.Stop();
		Log.Debug("CcxtExchangeList built {Count} exchanges in {Elapsed} ms", list2.Count, stopwatch.ElapsedMilliseconds);
		return list2.OrderBy((ExchangeInfo e) => e.DisplayName, StringComparer.OrdinalIgnoreCase).ToArray();
	}

	private static bool GetCredential(Exchange instance, string key)
	{
		try
		{
			IDictionary<string, object> requiredCredentials = instance.requiredCredentials;
			if (requiredCredentials != null && requiredCredentials.TryGetValue(key, out var value) && value is bool)
			{
				return (bool)value;
			}
		}
		catch
		{
		}
		return false;
	}

	private static ExchangeInfo[] Snapshot()
	{
		ExchangeInfo[] array = exchanges;
		if (array.Length != 0)
		{
			return array;
		}
		Task<ExchangeInfo[]> task = prepareTask;
		if (task != null && task.IsCompleted)
		{
			return exchanges;
		}
		if (task != null && task.Wait(3000))
		{
			return exchanges;
		}
		return array;
	}

	public static List<ExchangeInfo> GetExchanges()
	{
		return Snapshot().ToList();
	}

	public static bool Exists(string id)
	{
		return Snapshot().Any((ExchangeInfo e) => e.Id == id);
	}

	public static string DisplayName(string id)
	{
		ExchangeInfo exchangeInfo = Snapshot().FirstOrDefault((ExchangeInfo e) => e.Id == id);
		if (!(exchangeInfo != null))
		{
			return Capitalize(id);
		}
		return exchangeInfo.DisplayName;
	}

	private static string Capitalize(string name)
	{
		if (string.IsNullOrEmpty(name) || !char.IsLower(name[0]))
		{
			return name;
		}
		return char.ToUpperInvariant(name[0]) + name.Substring(1);
	}

	public static bool RequiresPassword(string id)
	{
		return Snapshot().Any((ExchangeInfo e) => e.Id == id && e.Password);
	}

	public static bool RequiresUid(string id)
	{
		return Snapshot().Any((ExchangeInfo e) => e.Id == id && e.Uid);
	}

	public static bool RequiresLogin(string id)
	{
		return Snapshot().Any((ExchangeInfo e) => e.Id == id && e.Login);
	}

	public static Type FindExchangeType(string id)
	{
		Type type = typeof(CcxtConnectionModel).Assembly.GetType("ccxt." + id, throwOnError: false);
		if (type == null)
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				type = assemblies[i].GetType("ccxt." + id, throwOnError: false);
				if (type != null)
				{
					break;
				}
			}
		}
		return type;
	}
}
