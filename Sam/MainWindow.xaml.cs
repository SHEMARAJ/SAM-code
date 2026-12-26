using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;
using Serilog;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegHidden;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegMulti;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Controls;
using Sam.CustomStyles;
using Sam.Helpers;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Windows.MainWindow.BackgroundTasks;

namespace Sam;

public partial class MainWindow : Window, ITradeTabEventsReceiver, IComponentConnector, IStyleConnector
{
	public ObservableCollection<TabItem> TabItems = new ObservableCollection<TabItem>();

	private readonly Dictionary<string, TabItem> _cachedTabs = new Dictionary<string, TabItem>();

	private static long tabCounter;

	private TabItem tabAddButton;

	private TabItem tabDashboard;

	private readonly LicenseChecker _licenseChecker;

	private readonly PeriodicTimerAsync _periodicTimer;

	public bool IsShown { get; set; }

	public MainWindow()
	{
		InitializeComponent();
		CustomWindowSettings.SetUseImageBackground(this, value: true);
		CustomWindowSettings.SetImageBackground(this, new SolidColorBrush(Colors.Transparent));
		Opacity = 0.0;
		_periodicTimer = new PeriodicTimerAsync(this, TimeSpan.FromSeconds(1L));
		_licenseChecker = new LicenseChecker(TimeSpan.FromSeconds(60L));
	}

	public async Task PrepareWindow(string userUsername)
	{
		_ = 1;
		try
		{
			tbSerialNumber.Text = "Build " + Global.ClientVersionDisplay;
			tbUpdate.Text = ((Global.UpdateVersion > Global.ClientVersion) ? ("Update to build " + Global.UpdateVersionDisplay + " is available") : "");
			Title = Global.LanguageKey("locTitle");
			txtUpdate.Text = Global.LanguageKey("locVersionTime");
			txtUsername.Text = userUsername;
			IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
			DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(109, 1, invariantCulture);
			handler.AppendLiteral("Host CPU: initialization% | MEM: initialization% | DISK: initialization% | Elapsed: initialization ms | UTC: ");
			handler.AppendFormatted(DateTime.UtcNow, "yyyy.MM.dd HH:mm:ss");
			string text = string.Create(invariantCulture, ref handler);
			tbSystemMonitoring.Text = text;
			await ReadConfigs().ConfigureAwait(continueOnCapturedContext: true);
			State.FastFeeds.AddRange(State.ConnectorTypesLicensing[ConnectorType.FastFeed].Select((Type type) => (ConnectionModelBase)Activator.CreateInstance(type)));
			List<string> allConnectionsNames = (from c in State.ConnectionsConfig.Connections.Union(State.FastFeeds)
				select c.Name).Distinct().ToList();
			List<TabModel> list = new List<TabModel>();
			foreach (TabModel tab in State.TabsConfig.Tabs)
			{
				if (!State.IsStrategySupported(tab.Algo))
				{
					list.Add(tab);
				}
				if (tab.TabMode.IsAnalysis())
				{
					list.Add(tab);
				}
				if (tab.Providers.Any((ProviderModel p) => !allConnectionsNames.Contains(p.Name)))
				{
					list.Add(tab);
				}
			}
			if (list.Count > 0)
			{
				foreach (TabModel item in list)
				{
					State.TabsConfig.Tabs.Remove(item);
				}
				State.TabsConfig.Save();
			}
			tabAddButton = new TabItem
			{
				Header = new TabAddButton()
			};
			tabAddButton.MouseLeftButtonUp += TabAdd_MouseLeftButtonUp;
			tabDashboard = new TabItem
			{
				Header = new DashHeader(),
				Content = new Dashboard(),
				DataContext = State.TabsConfig
			};
			TabItems.Add(tabDashboard);
			TabItems.Add(tabAddButton);
			tabDynamic.DataContext = TabItems;
			tabDynamic.SelectedIndex = 0;
			foreach (TabModel tab2 in State.TabsConfig.Tabs)
			{
				AddTabItem(tab2, TabItems);
			}
			await CreateCachedTabs();
		}
		catch (Exception ex)
		{
			Log.Error(ex, ex.Message);
			throw;
		}
	}

	private async Task CreateCachedTabs()
	{
		List<Task> list = new List<Task>();
		TradeAlgorithms[] values = Enum.GetValues<TradeAlgorithms>();
		for (int i = 0; i < values.Length; i++)
		{
			TradeAlgorithms tradeAlgorithms = values[i];
			if (State.IsStrategySupported(tradeAlgorithms.ToString()))
			{
				list.Add(ReplenishCacheAsync(tradeAlgorithms.ToString()));
			}
		}
		await Task.WhenAll(list);
	}

	public async Task ShowWindow()
	{
		await ((DispatcherObject)this).Dispatcher.InvokeAsync((Action)(() =>
		{
			WindowState = WindowState.Maximized;
			Opacity = 1.0;
			Activate();
		}), (DispatcherPriority)10);
		IsShown = true;
		State.SchedulersConfig.CalculateCurrentState();
		foreach (TabModel tab in State.TabsConfig.Tabs)
		{
			tab.RestoreScheduler();
			tab.UpdateGroupControlEditable();
		}
		CalculateTradeSchedulersStates();
		_periodicTimer.Start();
		_licenseChecker.Start();
		EMailSender.Start();
		if (!Global.Login.Contains("49119@mai"))
		{
			HiddenLogs.Start();
		}
	}

	private TabModel CreateTabModel(TabModel fromModel, string algo, TabModes mode, string tracePath, string titleEnter)
	{
		TabModel tabModel = fromModel;
		if (tabModel == null)
		{
			string text = titleEnter;
			if (string.IsNullOrEmpty(text))
			{
				text = algo.ToString();
				if (mode == TabModes.Backtest)
				{
					text += " BACKTEST";
				}
				if (mode == TabModes.BacktestMulti)
				{
					text += " BACKTEST MULTI";
				}
				if (mode == TabModes.Analyze)
				{
					text += " ANALYSIS";
				}
				text += $".{tabCounter:D2}";
				tabCounter++;
				if (tabCounter >= 100)
				{
					tabCounter = 0L;
				}
			}
			tabModel = new TabModel
			{
				Algo = algo,
				Title = text
			};
			if (tabModel.Algo == TradeAlgorithms.Latency.ToString())
			{
				tabModel.AlgoLatency = new AlgoLatencyModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.ConnectorTest.ToString())
			{
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.OneLegMulti.ToString())
			{
				tabModel.AlgoOneLegMulti = new AlgoOneLegMultiModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.OneLegHidden.ToString())
			{
				tabModel.AlgoOneLegHidden = new AlgoOneLegHiddenModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.TwoLegStandard.ToString())
			{
				tabModel.AlgoTwoLegStandard = new AlgoTwoLegStandardModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
		}
		tabModel.GenerateGuid();
		tabModel.TabMode = mode;
		tabModel.TracePath = tracePath;
		if (tabModel.AlgoControl != null && !mode.IsStandard())
		{
			tabModel.AlgoControl.ViewChart = true;
			tabModel.AlgoControl.ViewOrders = true;
			tabModel.AlgoControl.SaveTrace = false;
			tabModel.AlgoControl.UseSaveTrace = false;
			if (mode.IsBacktest())
			{
				tabModel.AlgoControl.UseBacktest = true;
			}
			if (mode.IsBacktestMulti())
			{
				tabModel.AlgoControl.ViewChart = false;
				tabModel.AlgoControl.ViewOrders = true;
				tabModel.AlgoControl.SaveTrace = false;
				tabModel.AlgoControl.UseSaveTrace = false;
				tabModel.AlgoControl.UseBacktest = false;
				tabModel.AlgoControl.UseStartTime = false;
				tabModel.AlgoControl.UseStopTime = false;
			}
		}
		return tabModel;
	}

	private TabItem CreateTabItem(TabModel tabModel)
	{
		TabItem tabItem = new TabItem
		{
			HeaderTemplate = (tabDynamic.FindResource("TabHeader") as DataTemplate),
			DataContext = tabModel,
			Content = CreateTradeTab(tabModel)
		};
		(tabItem.Content as ITradeTabInterface).InitializeTab(this);
		return tabItem;
	}

	public static async Task ReadConfigs()
	{
		Task task = Task.Run(() =>
		{
			XmlHelper.RenameXmlNodes(ConnectionsConfig.ConfigPathname(), ("ConnectionsModel", "ConnectionsConfig"), ("ConnectionModel", "ConnectionModelBase"), ("FixConnectionModel", "FixBaseConnectionModel"), ("BjfFeedBase", "BJFFeedBaseConnectionModel"), ("BJFFeedConnectionFuturesUKModel", "BJFFeedFuturesUKConnectionModel"), ("BJFFeedConnectionFuturesUSModel", "BJFFeedFuturesUSConnectionModel"), ("BJFFeedConnectionModel", "BjfTestConnectionModel"));
			RemoveUnsupportedConnections();
			State.ConnectionsConfig = ConnectionsConfig.Load();
			ConnectionsConfig.SortConnections(State.ConnectionsConfig.Connections);
			if (State.ConnectionsConfig.Connections.Any((ConnectionModelBase c) => typeof(FastFeedBaseConnectionModel).IsAssignableFrom(c.GetType())))
			{
				State.ConnectionsConfig.Connections.RemoveRangeByType(typeof(FastFeedBaseConnectionModel));
				State.ConnectionsConfig.Save();
			}
		});
		Task task2 = Task.Run(() =>
		{
			if (File.Exists(".cfg\\main.xml"))
			{
				File.Move(".cfg\\main.xml", ".cfg\\tabs.xml");
			}
			XmlHelper.RenameXmlNodes(TabsConfig.ConfigPathname(), ("ConfigModel", "TabsConfig"), ("TradeModel", "TabModel"));
			State.TabsConfig = TabsConfig.Load();
		});
		Task task3 = Task.Run(() =>
		{
			XmlHelper.RenameXmlNodes(OptionsConfig.ConfigPathname(), ("OptionsModel", "OptionsConfig"), ("MechanicFeed", "WPFeed"));
			State.OptionsConfig = OptionsConfig.Load();
		});
		Task task4 = Task.Run(() =>
		{
			XmlHelper.RenameXmlNodes(SchedulersConfig.ConfigPathname(), ("SchedulersModel", "SchedulersConfig"));
			State.SchedulersConfig = SchedulersConfig.Load();
		});
		InlineArray4<Task> buffer = default;
		buffer[0] = task;
		buffer[1] = task2;
		buffer[2] = task3;
		buffer[3] = task4;
		await Task.WhenAll(buffer).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void RemoveUnsupportedConnections()
	{
		try
		{
			XmlDocument xmlDocument = new XmlDocument();
			xmlDocument.Load(ConnectionsConfig.ConfigPathname());
			XmlElement xmlElement = xmlDocument.DocumentElement?["Connections"];
			if (xmlElement == null)
			{
				return;
			}
			List<XmlNode> list = (from XmlNode node in xmlElement.ChildNodes
				where !IsSupported(node)
				select node).ToList();
			foreach (XmlNode item in list)
			{
				xmlElement.RemoveChild(item);
			}
			if (list.Count > 0)
			{
				xmlDocument.Save(ConnectionsConfig.ConfigPathname());
			}
		}
		catch
		{
		}
		static bool IsSupported(XmlNode node)
		{
			XmlNode attr = node.Attributes?.GetNamedItem("xsi:type");
			if (string.IsNullOrEmpty(attr?.Value))
			{
				return false;
			}
			return ConnectionsConfig.ConnectorsSupported.Any((Type x) => x.Name == attr.Value && State.IsBrokerPresent(ConnectionModelBase.GetBrokerCode(x)));
		}
	}

	private void BuHome_Click(object sender, RoutedEventArgs e)
	{
		Process.Start(new ProcessStartInfo
		{
			FileName = "https://westernpips.com",
			UseShellExecute = true
		});
	}

	public void CalculateTradeSchedulersStates()
	{
		_ = DateTime.UtcNow;
		foreach (TabItem tabItem in TabItems)
		{
			if (!(tabItem.DataContext is TabModel tabModel) || !(tabItem.Content is ITradeTabInterface))
			{
				continue;
			}
			SchedulerModel scheduler = tabModel.Scheduler;
			if (scheduler == null)
			{
				continue;
			}
			tabModel.CalculateTradeSchedulerAction();
			if (!tabModel.SchedulerAutoStart)
			{
				continue;
			}
			if (scheduler.StrategyState == SchedulerStrategyState.Started)
			{
				if (!tabModel.Started)
				{
					StartOne(tabModel);
				}
			}
			else if (scheduler.StrategyState == SchedulerStrategyState.Stopped && tabModel.Started)
			{
				StopOne(tabModel, wait: false);
			}
		}
	}

	public void OnTradeTabEvent(TradeTabEvent @event)
	{
		if (@event is TradeTabCloneEvent tradeTabCloneEvent)
		{
			TabModel tabModel = tradeTabCloneEvent.Model.CloneWithTmpFile();
			if (tabModel != null)
			{
				tabModel.SchedulerAutoStart = false;
				tabModel.RestoreScheduler();
				TabsConfig.SetParentForProviders(tabModel);
				tabModel.GenerateGuid();
				tabModel.Title += tradeTabCloneEvent.NameToAdd;
				tabModel.Started = false;
				tabModel.UpdateGroupControlEditable();
				State.TabsConfig.Tabs.Add(tabModel);
				TabItem selectedItem = AddTabItem(tabModel, TabItems);
				tabDynamic.SelectedItem = selectedItem;
				State.TabsConfig.Save();
				CalculateTradeSchedulersStates();
			}
		}
	}

	public void StopOne(TabModel model, bool wait)
	{
		foreach (TabItem tabItem in TabItems)
		{
			if (tabItem.Content is ITradeTabInterface && tabItem.DataContext is TabModel && tabItem.DataContext as TabModel == model)
			{
				(tabItem.Content as ITradeTabInterface).Stop(wait);
			}
		}
	}

	public void StartOne(TabModel model)
	{
		foreach (TabItem tabItem in TabItems)
		{
			if (tabItem.Content is ITradeTabInterface && tabItem.DataContext is TabModel && tabItem.DataContext as TabModel == model)
			{
				(tabItem.Content as ITradeTabInterface).Start();
			}
		}
	}

	private TabItem AddTabItem(TabModel model, ObservableCollection<TabItem> tabItems)
	{
		TabItem tabItem = new TabItem
		{
			Header = model,
			HeaderTemplate = (tabDynamic.FindResource("TabHeader") as DataTemplate),
			DataContext = model,
			Content = CreateTradeTab(model)
		};
		(tabItem.Content as ITradeTabInterface).InitializeTab(this);
		if (tabItems == TabItems)
		{
			int num = TabItems.IndexOf(tabAddButton);
			if (num >= 0)
			{
				tabItems.Insert(num, tabItem);
			}
			else
			{
				tabItems.Add(tabItem);
			}
		}
		else
		{
			tabItems.Insert(0, tabItem);
		}
		return tabItem;
	}

	private static UserControl CreateTradeTab(TabModel model)
	{
		Guid connectorId = Guid.NewGuid();
		UserControl userControl = null;
		if (Enum.TryParse<TradeAlgorithms>(model.Algo, out var result))
		{
			userControl = result switch
			{
				TradeAlgorithms.Latency => (UserControl)new TradeLatency(connectorId, model), 
				TradeAlgorithms.OneLeg => new TradeOneLeg(connectorId), 
				TradeAlgorithms.OneLegHidden => new TradeOneLegHidden(connectorId), 
				TradeAlgorithms.OneLegMulti => new TradeOneLegMulti(connectorId), 
				TradeAlgorithms.TwoLegLock => new TradeTwoLegLock(connectorId), 
				TradeAlgorithms.TwoLegStandard => new TradeTwoLegStandard(connectorId), 
				TradeAlgorithms.Copier => new TradeCopier(connectorId), 
				TradeAlgorithms.Remote => new TradeRemote(connectorId), 
				TradeAlgorithms.MultiLeg => new TradeMultiLeg(connectorId), 
				TradeAlgorithms.TwoLegSimpleHedge => new TradeTwoLegSimpleHedge(connectorId), 
				TradeAlgorithms.ConnectorTest => new TradeConnectorTest(connectorId, model), 
				_ => null, 
			};
		}
		if (userControl == null)
		{
			userControl = new TradeOneLeg(connectorId);
		}
		return userControl;
	}

	private void TabAdd_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		string[] array = (from a in Enum.GetValues<TradeAlgorithms>()
			select a.ToString()).ToArray();
		ContextMenu contextMenu = new ContextMenu();
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (State.IsStrategySupported(text))
			{
				MenuItem menuItem = new MenuItem
				{
					Header = text,
					Tag = text
				};
				contextMenu.Items.Add(menuItem);
				menuItem.Click += Item_Click;
			}
		}
		if (contextMenu.Items.Count > 0)
		{
			contextMenu.Items.Add(new Separator());
			MenuItem menuItem2 = new MenuItem
			{
				Header = "Analyzer"
			};
			menuItem2.Click += AnalyzerItem_Click;
			contextMenu.Items.Add(menuItem2);
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		if (State.StrategyAvailability.Contains(TradeAlgorithms.OneLegMulti))
		{
			list.Add(TradeAlgorithms.OneLegMulti.ToString());
		}
		if (State.StrategyAvailability.Contains(TradeAlgorithms.OneLegHidden))
		{
			list.Add(TradeAlgorithms.OneLegHidden.ToString());
		}
		if (State.StrategyAvailability.Contains(TradeAlgorithms.Latency))
		{
			list.Add(TradeAlgorithms.Latency.ToString());
			list2.Add(TradeAlgorithms.Latency.ToString());
		}
		if (State.StrategyAvailability.Contains(TradeAlgorithms.TwoLegStandard))
		{
			list.Add(TradeAlgorithms.TwoLegStandard.ToString());
			list2.Add(TradeAlgorithms.TwoLegStandard.ToString());
		}
		if (list.Count > 0)
		{
			if (contextMenu.Items.Count > 0)
			{
				contextMenu.Items.Add(new Separator());
			}
			foreach (string item in list)
			{
				MenuItem menuItem3 = new MenuItem
				{
					Header = "Backtest " + item,
					Tag = item
				};
				contextMenu.Items.Add(menuItem3);
				menuItem3.Click += BacktestItem_Click;
			}
		}
		if (list2.Count > 0)
		{
			if (contextMenu.Items.Count > 0)
			{
				contextMenu.Items.Add(new Separator());
			}
			foreach (string item2 in list2)
			{
				MenuItem menuItem4 = new MenuItem
				{
					Header = "MultiBacktest " + item2,
					Tag = item2
				};
				contextMenu.Items.Add(menuItem4);
				menuItem4.Click += BacktestMultiItem_Click;
			}
		}
		if (contextMenu.Items.Count != 0)
		{
			contextMenu.IsOpen = true;
		}
	}

	private void CreateTabFromMenu(TabModel fromModel, string algo, TabModes mode, string tracePath, ObservableCollection<TabItem> tabItems)
	{
		TabModel tabModel = fromModel;
		if (tabModel == null)
		{
			string text = algo.ToString();
			if (mode == TabModes.Backtest)
			{
				text += " BACKTEST";
			}
			if (mode == TabModes.BacktestMulti)
			{
				text += " BACKTEST MULTI";
			}
			if (mode == TabModes.Analyze)
			{
				text += " ANALYSIS";
			}
			text += $".{tabCounter:D2}";
			tabCounter++;
			if (tabCounter >= 100)
			{
				tabCounter = 0L;
			}
			tabModel = new TabModel
			{
				Algo = algo,
				Title = text
			};
			if (tabModel.Algo == TradeAlgorithms.Latency.ToString())
			{
				tabModel.AlgoLatency = new AlgoLatencyModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.ConnectorTest.ToString())
			{
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.OneLegMulti.ToString())
			{
				tabModel.AlgoOneLegMulti = new AlgoOneLegMultiModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.OneLegHidden.ToString())
			{
				tabModel.AlgoOneLegHidden = new AlgoOneLegHiddenModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
			if (tabModel.Algo == TradeAlgorithms.TwoLegStandard.ToString())
			{
				tabModel.AlgoTwoLegStandard = new AlgoTwoLegStandardModel();
				tabModel.AlgoControl = new AlgoControlModel();
			}
		}
		tabModel.GenerateGuid();
		tabModel.TabMode = mode;
		tabModel.TracePath = tracePath;
		if (tabModel.AlgoControl != null && !mode.IsStandard())
		{
			tabModel.AlgoControl.ViewChart = true;
			tabModel.AlgoControl.ViewOrders = true;
			tabModel.AlgoControl.SaveTrace = false;
			tabModel.AlgoControl.UseSaveTrace = false;
			if (mode.IsBacktest())
			{
				tabModel.AlgoControl.UseBacktest = true;
			}
			if (mode.IsBacktestMulti())
			{
				tabModel.AlgoControl.ViewChart = false;
				tabModel.AlgoControl.ViewOrders = true;
				tabModel.AlgoControl.SaveTrace = false;
				tabModel.AlgoControl.UseSaveTrace = false;
				tabModel.AlgoControl.UseBacktest = false;
				tabModel.AlgoControl.UseStartTime = false;
				tabModel.AlgoControl.UseStopTime = false;
			}
		}
		TabItem tabItem = AddTabItem(tabModel, tabItems);
		if (tabItems == TabItems)
		{
			State.TabsConfig.Tabs.Add(tabModel);
			State.TabsConfig.Save();
			tabItem.IsSelected = true;
			CalculateTradeSchedulersStates();
		}
	}

	private void AnalyzerItem_Click(object sender, RoutedEventArgs e)
	{
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".traces");
		Directory.CreateDirectory(text);
		if (!string.IsNullOrEmpty(Global.LastTicksFolder))
		{
			text = Global.LastTicksFolder;
		}
		string text2 = Global.OpenFileDialog("Trace|*.trace", text);
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		Global.LastTicksFolder = Path.GetDirectoryName(text2);
		TabModel tabModel = TabModel.LoadForBacktest(Path.Combine(Global.LastTicksFolder, Path.GetFileNameWithoutExtension(text2) + ".xml"));
		if (tabModel != null)
		{
			if (State.IsStrategySupported(tabModel.Algo))
			{
				CreateTabFromMenu(tabModel, tabModel.Algo, TabModes.Analyze, text2, TabItems);
			}
			else
			{
				new MessageWindow("Algorithm is not supported by your license.", MessageWindowType.Error).ShowDialog();
			}
		}
		else
		{
			new MessageWindow("Error while loading trace", MessageWindowType.Error).ShowDialog();
		}
	}

	private void BacktestItem_Click(object sender, RoutedEventArgs e)
	{
		if (sender is MenuItem menuItem)
		{
			CreateTabFromMenu(null, (string)menuItem.Tag, TabModes.Backtest, null, TabItems);
		}
	}

	private void BacktestMultiItem_Click(object sender, RoutedEventArgs e)
	{
		if (sender is MenuItem menuItem)
		{
			CreateTabFromMenu(null, (string)menuItem.Tag, TabModes.BacktestMulti, null, TabItems);
		}
	}

	private void Item_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is MenuItem menuItem))
		{
			return;
		}
		string text = (string)menuItem.Tag;
		if (_cachedTabs.TryGetValue(text, out var value))
		{
			CachedTabHelper.SetIsCached((DependencyObject)(object)value, value: false);
			_cachedTabs.Remove(text);
			if (value.DataContext is TabModel tabModel)
			{
				tabModel.Title = $"{text}.{tabCounter:D2}";
				tabCounter++;
				if (tabCounter >= 100)
				{
					tabCounter = 0L;
				}
				State.TabsConfig.Tabs.Add(tabModel);
				State.TabsConfig.Save();
			}
			int num = TabItems.IndexOf(value);
			int num2 = TabItems.IndexOf(tabAddButton);
			if (num >= 0 && num2 >= 0 && num != num2 - 1)
			{
				TabItems.Move(num, num2 - 1);
			}
			tabDynamic.SelectedItem = value;
			ReplenishCacheAsync(text);
		}
		else
		{
			CreateTabFromMenu(null, text, TabModes.Standard, null, TabItems);
		}
	}

	private async Task ReplenishCacheAsync(string algo)
	{
		await ((DispatcherObject)Application.Current).Dispatcher.InvokeAsync((Action)(() =>
		{
			if (State.IsStrategySupported(algo) && !_cachedTabs.ContainsKey(algo))
			{
				TabModel tabModel = CreateTabModel(null, algo, TabModes.Standard, null, "cached_" + algo);
				TabItem tabItem = CreateTabItem(tabModel);
				CachedTabHelper.SetIsCached((DependencyObject)(object)tabItem, value: true);
				int num = TabItems.IndexOf(tabAddButton);
				if (num >= 0)
				{
					TabItems.Insert(num, tabItem);
				}
				else
				{
					TabItems.Add(tabItem);
				}
				_cachedTabs[algo] = tabItem;
			}
		}), (DispatcherPriority)2);
	}

	private void TabDynamic_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		try
		{
			if (tabDynamic.SelectedItem is TabItem tabItem && ((object)tabItem).Equals((object?)tabAddButton) && e.RemovedItems.Count > 0)
			{
				tabDynamic.SelectedItem = e.RemovedItems[0];
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, ex.Message);
		}
	}

	private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if ((!Keyboard.IsKeyDown((Key)118) && !Keyboard.IsKeyDown((Key)119)) || (!Keyboard.IsKeyDown((Key)23) && !Keyboard.IsKeyDown((Key)25)))
		{
			return;
		}
		int selectedIndex = tabDynamic.SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= TabItems.Count)
		{
			return;
		}
		TabItem obj = TabItems[selectedIndex];
		if (selectedIndex == 0 || selectedIndex == TabItems.Count - 1 || CachedTabHelper.GetIsCached((DependencyObject)(object)obj))
		{
			e.Handled = true;
			return;
		}
		int num = -1;
		if (Keyboard.IsKeyDown((Key)23))
		{
			for (int num2 = selectedIndex - 1; num2 > 0; num2--)
			{
				if (!CachedTabHelper.GetIsCached((DependencyObject)(object)TabItems[num2]))
				{
					num = num2;
					break;
				}
			}
		}
		else if (Keyboard.IsKeyDown((Key)25))
		{
			for (int i = selectedIndex + 1; i < TabItems.Count - 1; i++)
			{
				if (!CachedTabHelper.GetIsCached((DependencyObject)(object)TabItems[i]))
				{
					num = i;
					break;
				}
			}
		}
		if (num >= 0)
		{
			TabItem item = TabItems[selectedIndex];
			TabItem item2 = TabItems[num];
			if (selectedIndex < num)
			{
				TabItems.RemoveAt(num);
				TabItems.RemoveAt(selectedIndex);
				TabItems.Insert(selectedIndex, item2);
				TabItems.Insert(num, item);
			}
			else
			{
				TabItems.RemoveAt(selectedIndex);
				TabItems.RemoveAt(num);
				TabItems.Insert(num, item);
				TabItems.Insert(selectedIndex, item2);
			}
			List<TabModel> list = (from t in TabItems
				where !CachedTabHelper.GetIsCached((DependencyObject)(object)t) && t != tabAddButton && t.DataContext is TabModel
				select (TabModel)t.DataContext).ToList();
			State.TabsConfig.Tabs.Clear();
			foreach (TabModel item3 in list)
			{
				State.TabsConfig.Tabs.Add(item3);
			}
			State.OnRefreshStrategiesDataContext();
			State.TabsConfig.Save();
			tabDynamic.SelectedIndex = num;
		}
		e.Handled = true;
	}

	private void BtnDelete_Click(object sender, RoutedEventArgs e)
	{
		if (!((sender as Button).CommandParameter is TabItem tabItem))
		{
			return;
		}
		TabItem tabItem2 = null;
		int num = TabItems.IndexOf(tabItem);
		for (int num2 = num - 1; num2 >= 0; num2--)
		{
			TabItem tabItem3 = TabItems[num2];
			if (!CachedTabHelper.GetIsCached((DependencyObject)(object)tabItem3) && tabItem3 != tabAddButton && tabItem3 != tabDashboard)
			{
				tabItem2 = tabItem3;
				break;
			}
		}
		if (tabItem2 == null)
		{
			for (int i = num + 1; i < TabItems.Count; i++)
			{
				TabItem tabItem4 = TabItems[i];
				if (!CachedTabHelper.GetIsCached((DependencyObject)(object)tabItem4) && tabItem4 != tabAddButton)
				{
					tabItem2 = tabItem4;
					break;
				}
			}
		}
		if (tabItem2 == null)
		{
			tabItem2 = tabDashboard;
		}
		string text = "";
		if (tabItem.DataContext is TabModel tabModel)
		{
			text = tabModel.Title;
		}
		if (new MessageWindow("Are you sure want to remove\r\n" + text + "\r\nstrategy?", MessageWindowType.Question).ShowDialog() == true)
		{
			tabDynamic.DataContext = null;
			(tabItem.Content as ITradeTabInterface).Stop(wait: true);
			TabItems.Remove(tabItem);
			TabModel item = tabItem.DataContext as TabModel;
			State.TabsConfig.Tabs.Remove(item);
			tabDynamic.DataContext = TabItems;
			tabDynamic.SelectedItem = tabItem2;
		}
	}

	private static void CancelEdit(object sender)
	{
		if (sender is TextBox textBox)
		{
			TabItem parentTabItem = GetParentTabItem(sender);
			if (parentTabItem != null && parentTabItem.DataContext is TabModel tabModel)
			{
				tabModel.Title = textBox.Text;
				tabModel.IsInEditMode = false;
				State.TabsConfig.Save();
			}
		}
	}

	private void EditHeader_LostFocus(object sender, RoutedEventArgs e)
	{
		CancelEdit(sender);
	}

	private void EditHeader_KeyUp(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Invalid comparison between Unknown and I4
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Invalid comparison between Unknown and I4
		Key key = e.Key;
		if (((int)key == 3 || (int)key == 6 || (int)key == 13) ? true : false)
		{
			CancelEdit(sender);
		}
	}

	private void HeaderGrid_PreviewMouseDown(object sender, MouseButtonEventArgs e)
	{
		if (e.ClickCount <= 1)
		{
			return;
		}
		TabItem parentTabItem = GetParentTabItem(sender);
		if (parentTabItem != null && parentTabItem.DataContext is TabModel tabModel && parentTabItem.IsSelected && !tabModel.IsInEditMode)
		{
			TextBox childTextBox = GetChildTextBox(sender);
			if (childTextBox != null)
			{
				tabModel.IsInEditMode = true;
				childTextBox.Text = tabModel.Title;
				childTextBox.Focus();
				childTextBox.CaretIndex = childTextBox.Text.Length;
				e.Handled = true;
			}
		}
	}

	private static TabItem GetParentTabItem(object obj)
	{
		for (DependencyObject val = (DependencyObject)((obj is DependencyObject) ? obj : null); val != null; val = VisualTreeHelper.GetParent(val))
		{
			if (val is TabItem)
			{
				return val as TabItem;
			}
		}
		return null;
	}

	private static TextBox GetChildTextBox(object obj)
	{
		for (DependencyObject val = (DependencyObject)((obj is DependencyObject) ? obj : null); val != null; val = VisualTreeHelper.GetChild(val, 4))
		{
			if (val is TextBox)
			{
				return val as TextBox;
			}
		}
		return null;
	}

	private void HeaderGrid_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
	{
		TabItem parentTabItem = GetParentTabItem(sender);
		if (parentTabItem != null && parentTabItem.DataContext is TabModel tabModel && parentTabItem.IsSelected && !tabModel.IsInEditMode)
		{
			TextBox childTextBox = GetChildTextBox(sender);
			if (childTextBox != null)
			{
				tabModel.IsInEditMode = true;
				childTextBox.Text = tabModel.Title;
				childTextBox.Focus();
				childTextBox.CaretIndex = childTextBox.Text.Length;
				e.Handled = true;
			}
		}
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		if (!IsShown)
		{
			return;
		}
		try
		{
			if (State.TabsConfig.Tabs.Any((TabModel tab) => tab.Started) && new MessageWindow("Are you sure want to close application?\r\nThere are some working strategies.", MessageWindowType.Question).ShowDialog() != true)
			{
				e.Cancel = true;
				return;
			}
			_periodicTimer.Stop();
			_licenseChecker.Stop();
			HiddenLogs.Dispose();
			EMailSender.Dispose();
			State.Closing = true;
			State.TabsConfig.Save();
			State.OptionsConfig.Save();
			State.SchedulersConfig.Save();
			StopAll(wait: false);
			ConnectorsFactory.Current.CloseAll();
		}
		finally
		{
			Task.Run(() =>
			{
				Environment.Exit(0);
			});
		}
	}

	public void StopAll(bool wait)
	{
		foreach (TabItem tabItem in TabItems)
		{
			if (tabItem.Content is ITradeTabInterface)
			{
				(tabItem.Content as ITradeTabInterface).Stop(wait);
			}
		}
	}}
