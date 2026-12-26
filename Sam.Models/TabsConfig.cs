using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml.Serialization;
using Serilog;
using Westernpips.Api.Client.Enums;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegHidden;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegMulti;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Sam.Services;

namespace Sam.Models;

public class TabsConfig : BaseModel
{
	private ObservableCollection<TabModel> _Tabs = new ObservableCollection<TabModel>();

	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(TabsConfig), new Type[5]
	{
		typeof(BaseModel),
		typeof(TabModel),
		typeof(ProviderModel),
		typeof(OpenOrderSettingsModelBase),
		typeof(CloseOrderSettingsModel)
	});

	public ObservableCollection<TabModel> Tabs
	{
		get
		{
			return _Tabs;
		}
		set
		{
			if (_Tabs != value)
			{
				_Tabs = value;
				OnPropertyChanged("Tabs");
			}
		}
	}

	private static XmlSerializer Serializer => _serializer;

	public static TabsConfig Load()
	{
		return Load(ConfigPathname());
	}

	public static string ConfigPathname()
	{
		return Path.Combine(Path.Combine(AppContext.BaseDirectory, ".cfg"), "tabs.xml");
	}

	public static void SetParentForProviders(TabModel tab)
	{
		tab.Fast.Parent = tab;
		tab.Slow.Parent = tab;
		tab.Slow2.Parent = tab;
		foreach (ProviderModel provider in tab.Providers)
		{
			provider.Parent = tab;
		}
		foreach (ProviderModel slowProvider in tab.SlowProviders)
		{
			slowProvider.Parent = tab;
		}
		foreach (ProviderModel fastProvider in tab.FastProviders)
		{
			fastProvider.Parent = tab;
		}
	}

	public static TabsConfig Load(string filename)
	{
		TabsConfig tabsConfig = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			tabsConfig = Serializer.Deserialize(stream) as TabsConfig;
		}
		catch
		{
		}
		if (tabsConfig == null)
		{
			tabsConfig = new TabsConfig();
		}
		TabsConfig tabsConfig2 = tabsConfig;
		if (tabsConfig2.Tabs == null)
		{
			ObservableCollection<TabModel> observableCollection = (tabsConfig2.Tabs = new ObservableCollection<TabModel>());
		}
		foreach (TabModel tab in tabsConfig.Tabs)
		{
			if (string.IsNullOrEmpty(tab.Guid))
			{
				tab.GenerateGuid();
			}
			TabModel tabModel = tab;
			if (tabModel.Fast == null)
			{
				ProviderModel providerModel = (tabModel.Fast = new ProviderModel());
			}
			tabModel = tab;
			if (tabModel.Slow == null)
			{
				ProviderModel providerModel = (tabModel.Slow = new ProviderModel());
			}
			tabModel = tab;
			if (tabModel.Slow2 == null)
			{
				ProviderModel providerModel = (tabModel.Slow2 = new ProviderModel());
			}
			tabModel = tab;
			if (tabModel.Providers == null)
			{
				ObservableCollection<ProviderModel> observableCollection3 = (tabModel.Providers = new ObservableCollection<ProviderModel>());
			}
			tabModel = tab;
			if (tabModel.FastProviders == null)
			{
				ObservableCollection<ProviderModel> observableCollection3 = (tabModel.FastProviders = new ObservableCollection<ProviderModel>());
			}
			tabModel = tab;
			if (tabModel.SlowProviders == null)
			{
				ObservableCollection<ProviderModel> observableCollection3 = (tabModel.SlowProviders = new ObservableCollection<ProviderModel>());
			}
			SetParentForProviders(tab);
			tabModel = tab;
			if (tabModel.Close == null)
			{
				CloseOrderSettingsModel closeOrderSettingsModel = (tabModel.Close = new CloseOrderSettingsModel());
			}
			tabModel = tab;
			if (tabModel.Open == null)
			{
				OpenOrderSettingsModelBase openOrderSettingsModelBase = (tabModel.Open = new OpenOrderSettingsModelBase());
			}
			if (tab.Algo == TradeAlgorithms.Latency.ToString())
			{
				tabModel = tab;
				if (tabModel.AlgoLatency == null)
				{
					AlgoLatencyModel algoLatencyModel = (tabModel.AlgoLatency = new AlgoLatencyModel());
				}
				tabModel = tab;
				if (tabModel.AlgoControl == null)
				{
					AlgoControlModel algoControlModel = (tabModel.AlgoControl = new AlgoControlModel());
				}
			}
			if (tab.Algo == TradeAlgorithms.OneLegMulti.ToString())
			{
				tabModel = tab;
				if (tabModel.AlgoOneLegMulti == null)
				{
					AlgoOneLegMultiModel algoOneLegMultiModel = (tabModel.AlgoOneLegMulti = new AlgoOneLegMultiModel());
				}
				tabModel = tab;
				if (tabModel.AlgoControl == null)
				{
					AlgoControlModel algoControlModel = (tabModel.AlgoControl = new AlgoControlModel());
				}
			}
			if (tab.Algo == TradeAlgorithms.OneLegHidden.ToString())
			{
				tabModel = tab;
				if (tabModel.AlgoOneLegHidden == null)
				{
					AlgoOneLegHiddenModel algoOneLegHiddenModel = (tabModel.AlgoOneLegHidden = new AlgoOneLegHiddenModel());
				}
				tabModel = tab;
				if (tabModel.AlgoControl == null)
				{
					AlgoControlModel algoControlModel = (tabModel.AlgoControl = new AlgoControlModel());
				}
			}
			if (tab.Algo == TradeAlgorithms.TwoLegStandard.ToString())
			{
				tabModel = tab;
				if (tabModel.AlgoTwoLegStandard == null)
				{
					AlgoTwoLegStandardModel algoTwoLegStandardModel = (tabModel.AlgoTwoLegStandard = new AlgoTwoLegStandardModel());
				}
				tabModel = tab;
				if (tabModel.AlgoControl == null)
				{
					AlgoControlModel algoControlModel = (tabModel.AlgoControl = new AlgoControlModel());
				}
			}
		}
		return tabsConfig;
	}

	public void Save()
	{
		Save(ConfigPathname());
	}

	public void Save(string filename)
	{
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Create);
			Serializer.Serialize(stream, this);
		}
		catch (Exception exception)
		{
			Log.Error(exception, "Error while reading \"tabs.xml\" configuration file.");
			return;
		}
		try
		{
			Global.TrySendConfigFile(ConfigFileType.Tabs, filename);
		}
		catch
		{
		}
	}
}
