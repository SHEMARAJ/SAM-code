using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class StrategiesControl : UserControl, IComponentConnector, IStyleConnector
{
	private bool wasFirstLoad;

	public StrategiesControl()
	{
		InitializeComponent();
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		if (!wasFirstLoad)
		{
			wasFirstLoad = true;
			State.RefreshStrategiesDataContext += Model_RefreshStrategiesDataContext;
			RefreshStrategiesDataContext();
		}
	}

	private void Model_RefreshStrategiesDataContext(object sender, EventArgs e)
	{
		RefreshStrategiesDataContext();
	}

	private void RefreshStrategiesDataContext()
	{
		dgStrategies.ItemsSource = null;
		dgStrategies.ItemsSource = State.TabsConfig?.Tabs;
		if (dgStrategies.ItemsSource != null)
		{
			ICollectionView defaultView = CollectionViewSource.GetDefaultView(dgStrategies.ItemsSource);
			((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
			defaultView.Filter = RowFilter;
		}
	}

	private static bool RowFilter(object o)
	{
		if (o is TabModel tabModel)
		{
			return tabModel.TabMode.IsStandard();
		}
		return false;
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		Button button = sender as Button;
		State.TabsConfig.Save();
		(Application.Current.MainWindow as MainWindow).StartOne(button.DataContext as TabModel);
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		Button button = sender as Button;
		State.TabsConfig.Save();
		(Application.Current.MainWindow as MainWindow).StopOne(button.DataContext as TabModel, wait: true);
	}

	private void BuChart_Click(object sender, RoutedEventArgs e)
	{
		string initialDirectory = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".data");
		string text = Global.OpenFileDialog("1-leg|*.1leg;2-legs simple hedge|*.2legsh;2-legs lock|*.2legl", initialDirectory);
		if (!string.IsNullOrEmpty(text))
		{
			Analyzer analyzer = new Analyzer(text);
			analyzer.Owner = Application.Current.MainWindow;
			analyzer.ShowDialog();
		}
	}
}
