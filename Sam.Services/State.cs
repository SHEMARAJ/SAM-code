using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Westernpips.Api.Client.Dto;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Models;

namespace Sam.Services;

public static class State
{
	public static ObservableCollection<ConnectionModelBase> FastFeeds;

	public static TabsConfig TabsConfig { get; set; }

	public static ConnectionsConfig ConnectionsConfig { get; set; }

	public static OptionsConfig OptionsConfig { get; set; }

	public static SchedulersConfig SchedulersConfig { get; set; }

	public static List<TradeAlgorithms> StrategyAvailability { get; private set; }

	public static List<ConnectorLicense> ConnectorLicenses { get; private set; }

	public static Dictionary<ConnectorType, List<Type>> ConnectorTypesLicensing { get; private set; }

	public static bool Closing { get; set; }

	public static event EventHandler RefreshStrategiesDataContext;

	static State()
	{
		FastFeeds = new ObservableCollection<ConnectionModelBase>();
		StrategyAvailability = new List<TradeAlgorithms>();
		ConnectorLicenses = new List<ConnectorLicense>();
		ConnectorTypesLicensing = new Dictionary<ConnectorType, List<Type>>();
		Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, ".tmp"));
		Directory.CreateDirectory(Global.PathLogs);
		Directory.CreateDirectory(Global.PathLogsFix);
	}

	public static bool IsBrokerPresent(string brokerCode)
	{
		return ConnectorLicenses.Any((ConnectorLicense b) => b.BrokerCode == brokerCode);
	}

	public static string GetBrokerDisplayName(string brokerCode)
	{
		return ConnectorLicenses.FirstOrDefault((ConnectorLicense b) => b.BrokerCode == brokerCode)?.DisplayName ?? brokerCode;
	}

	public static List<AllowedInstrument> GetAllowedInstruments(string brokerCode)
	{
		return ConnectorLicenses.FirstOrDefault((ConnectorLicense b) => b.BrokerCode == brokerCode)?.Instruments ?? new List<AllowedInstrument>();
	}

	public static bool IsStrategySupported(string algo)
	{
		return StrategyAvailability.Any((TradeAlgorithms strategy) => strategy.ToString() == algo);
	}

	public static void InitializeLicense()
	{
		SetStrategiesAvailable();
		ParseBrokers();
	}

	private static void SetStrategiesAvailable()
	{
		if (Global.Subscription != null && Global.Subscription.SubscriptionFeatures != null)
		{
			StrategyAvailability = (from sf in Global.Subscription.SubscriptionFeatures
				select sf.Feature.Code.Replace("Private7.", "") into code
				select code.Replace("1Leg", "OneLeg").Replace("2Leg", "TwoLeg") into code
				where Enum.TryParse<TradeAlgorithms>(code, out var _)
				select Enum.Parse<TradeAlgorithms>(code)).ToList();
		}
	}

	private static void ParseBrokers()
	{
		if (Global.Subscription == null || Global.Subscription.Brokers == null)
		{
			return;
		}
		ConnectorLicenses = (from b in Global.Subscription.Brokers
			select new ConnectorLicense
			{
				BrokerCode = b.Broker.Code,
				DisplayName = b.Broker.DisplayName,
				Type = ConnectionsConfig.ConnectorsSupported.FirstOrDefault((Type t) => t.GetCustomAttribute<BrokerCodeAttribute>()?.Code == b.Broker.Code),
				Instruments = b.Instruments.Select((InstrumentDto i) => new AllowedInstrument
				{
					Id = i.Code,
					Name = i.DisplayName
				}).ToList()
			} into b
			where b.Type != null
			select b).ToList();
		BuildConnectionsTypesLicensingConfig();
	}

	private static void BuildConnectionsTypesLicensingConfig()
	{
		HashSet<Type> hashSet = (from license in ConnectorLicenses
			select license.Type into type
			where type != null
			select type).ToHashSet();
		List<Type> list = SortTypes(hashSet.Where((Type t) => typeof(MT4ConnectionModel).IsAssignableFrom(t) || typeof(MT5ConnectionModel).IsAssignableFrom(t) || typeof(MT4EAConnectionModel).IsAssignableFrom(t) || typeof(MT5EAConnectionModel).IsAssignableFrom(t)));
		List<Type> list2 = SortTypes(hashSet.Where((Type t) => typeof(FastFeedBaseConnectionModel).IsAssignableFrom(t) || typeof(BJFFeedBaseConnectionModel).IsAssignableFrom(t)));
		List<Type> list3 = SortTypes(hashSet.Where((Type t) => typeof(FixBaseConnectionModel).IsAssignableFrom(t)));
		List<Type> list4 = SortTypes(hashSet.Where((Type t) => typeof(CcxtConnectionModel).IsAssignableFrom(t)));
		ConnectorTypesLicensing = new Dictionary<ConnectorType, List<Type>>
		{
			[ConnectorType.Metatrader] = list,
			[ConnectorType.FastFeed] = list2,
			[ConnectorType.FIX] = list3,
			[ConnectorType.Crypto] = list4,
			[ConnectorType.Others] = SortTypes(hashSet.Except(list).Except(list2).Except(list3)
				.Except(list4))
		};
	}

	private static List<Type> SortTypes(IEnumerable<Type> types)
	{
		return types.OrderBy((Type t) => t.Name).ToList();
	}

	public static void ResetState()
	{
		TabsConfig = null;
		ConnectionsConfig = null;
		OptionsConfig = null;
		SchedulersConfig = null;
		StrategyAvailability.Clear();
		ConnectorLicenses.Clear();
		Closing = false;
	}

	public static void OnRefreshStrategiesDataContext()
	{
		if (!Closing)
		{
			RefreshStrategiesDataContext?.Invoke(null, EventArgs.Empty);
		}
	}
}
