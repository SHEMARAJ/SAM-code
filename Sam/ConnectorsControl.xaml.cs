using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;

namespace Sam;

public partial class ConnectorsControl : UserControl, IComponentConnector, IStyleConnector
{
	private static long connectionModelNameCounter;

	private bool wasFirstLoad;

	private static string GetName(ConnectionModelBase model)
	{
		string text;
		if (model is CcxtConnectionModel ccxtConnectionModel)
		{
			text = CcxtExchangeList.DisplayName(ccxtConnectionModel.ExchangeId);
		}
		else
		{
			string name = model.GetType().Name;
			int num = name.IndexOf("ConnectionModel");
			text = ((num > 0) ? name.Substring(0, num) : name);
			if (text.Contains("MT5"))
			{
				text = text.Replace("MT5", "M5");
			}
			if (text.Contains("MT4"))
			{
				text = text.Replace("MT4", "M4");
			}
		}
		text += $".{connectionModelNameCounter:D2}";
		connectionModelNameCounter++;
		if (connectionModelNameCounter >= 100)
		{
			connectionModelNameCounter = 0L;
		}
		return text;
	}

	private static void RestoreNullCombo(ConnectionModelBase cm)
	{
		if (cm == null)
		{
			return;
		}
		foreach (TabItem tabItem in (Application.Current.MainWindow as MainWindow).TabItems)
		{
			if (tabItem.Content is ITradeTabInterface tradeTabInterface)
			{
				tradeTabInterface.RestoreNullCombo(cm);
			}
		}
	}

	public ConnectorsControl()
	{
		InitializeComponent();
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (!wasFirstLoad)
		{
			wasFirstLoad = true;
			if (State.ConnectionsConfig != null && State.ConnectionsConfig.Connections != null)
			{
				dgConnections.ItemsSource = State.ConnectionsConfig.Connections;
				ICollectionView defaultView = CollectionViewSource.GetDefaultView(dgConnections.ItemsSource);
				((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
				((Collection<SortDescription>)(object)defaultView.SortDescriptions).Add(new SortDescription("Name", ListSortDirection.Ascending));
				defaultView.Filter = RowFilter;
			}
		}
	}

	private bool RowFilter(object o)
	{
		if (o is ConnectionModelBase connectionModelBase)
		{
			try
			{
				bool flag = true;
				if (!string.IsNullOrEmpty(tbNameFilter.Text))
				{
					flag = connectionModelBase.Name.Contains(tbNameFilter.Text, StringComparison.InvariantCultureIgnoreCase);
				}
				if (flag && !string.IsNullOrEmpty(tbTypeFilter.Text))
				{
					flag = connectionModelBase.BrokerDisplayName.Contains(tbTypeFilter.Text, StringComparison.InvariantCultureIgnoreCase);
				}
				return flag;
			}
			catch
			{
			}
		}
		return false;
	}

	private void UpdateCView()
	{
		CollectionViewSource.GetDefaultView(dgConnections.ItemsSource).Refresh();
	}

	private void ShowConnectionEditor(bool add, ConnectionModelBase source)
	{
		Type connectionEditor = ConnectionModelBase.GetConnectionEditor(source);
		if (connectionEditor != null)
		{
			if (add)
			{
				source.Name = GetName(source);
			}
			Window window = Activator.CreateInstance(connectionEditor) as Window;
			window.Owner = Application.Current.MainWindow;
			connectionEditor.InvokeMember("Construct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, window, new object[1] { source });
			if (window.ShowDialog() == true)
			{
				ConnectionModelBase connectionModelBase = connectionEditor.GetProperty("Model").GetValue(window) as ConnectionModelBase;
				if (add)
				{
					if (string.IsNullOrEmpty(connectionModelBase.Name))
					{
						connectionModelBase.Name = GetName(source);
					}
					State.ConnectionsConfig.Connections.Add(connectionModelBase);
				}
				else
				{
					source.From(connectionModelBase);
					RestoreNullCombo(source);
				}
			}
		}
		else if (add)
		{
			ConnectionModelBase connectionModelBase2 = Activator.CreateInstance(source.GetType()) as ConnectionModelBase;
			connectionModelBase2.Name = GetName(connectionModelBase2);
			State.ConnectionsConfig.Connections.Add(connectionModelBase2);
		}
		State.ConnectionsConfig.Save();
		UpdateCView();
	}

	private void AddNewConnector_Click(object sender, RoutedEventArgs e)
	{
		SelectConnectorDialog selectConnectorDialog = new SelectConnectorDialog
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (selectConnectorDialog.ShowDialog() == true)
		{
			ConnectionModelBase selectedConnector = selectConnectorDialog.SelectedConnector;
			if (selectedConnector != null)
			{
				ShowConnectionEditor(add: true, selectedConnector);
			}
		}
	}

	private void EditConnector_Click(object sender, RoutedEventArgs e)
	{
		if (dgConnections.SelectedValue is ConnectionModelBase source)
		{
			ShowConnectionEditor(add: false, source);
		}
	}

	private void DeleteConnector_Click(object sender, RoutedEventArgs e)
	{
		if (dgConnections.SelectedValue is ConnectionModelBase connectionModelBase && new MessageWindow("Are you sure want to remove\r\n" + connectionModelBase.Name + "\r\nconnector?", MessageWindowType.Question).ShowDialog() == true)
		{
			State.ConnectionsConfig.Connections.Remove(connectionModelBase);
			State.ConnectionsConfig.Save();
			UpdateCView();
		}
	}

	private void DiscoveryConnector_Click(object sender, RoutedEventArgs e)
	{
		if (dgConnections.SelectedValue is ConnectionModelBase cm && TradesDiscoveryDialog.Supported(cm))
		{
			TradesDiscoveryDialog tradesDiscoveryDialog = new TradesDiscoveryDialog(cm);
			tradesDiscoveryDialog.Owner = Application.Current.MainWindow;
			tradesDiscoveryDialog.ShowDialog();
		}
	}

	private void ApplyFilters_Click(object sender, RoutedEventArgs e)
	{
		UpdateCView();
	}
}
