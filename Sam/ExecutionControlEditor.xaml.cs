using System;
using System.CodeDom.Compiler;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class ExecutionControlEditor : Window, IComponentConnector
{
	private readonly TabModel tm;

	public ExecutionControlEditor(TabModel tm)
	{
		InitializeComponent();
		this.tm = tm;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		if (tm != null)
		{
			cbEnabled.IsChecked = tm.ExecutionControlEnabled;
			tbExecutionThreshold.Text = tm.ExecutionThresholdMs.ToString();
			tbMaxExecutionsCount.Text = tm.MaxExecutionsCountAboveThreshold.ToString();
			tbMaxConsecutiveExecutionsCount.Text = tm.MaxConsecutiveExecutionsCountAboveThreshold.ToString();
			comboProvider.DisplayMemberPath = "Name";
			ObservableCollection<ConnectionModelBase> connections = State.ConnectionsConfig.Connections;
			comboProvider.ItemsSource = connections;
			ConnectionModelBase connectionModelBase = connections.FirstOrDefault((ConnectionModelBase x) => x.Name == tm.ExecutionControlExternalProvider);
			if (connectionModelBase != null)
			{
				comboProvider.SelectedValue = connectionModelBase;
			}
			else
			{
				comboProvider.SelectedIndex = 0;
			}
			cbExternalProvider.IsChecked = tm.ExecutionControlExternal;
			tbExternalSymbol.Text = tm.ExecutionControlExternalSymbol;
			tbExternalPeriod.Text = tm.ExecutionControlExternalPeriod.ToString();
			tbExternalLot.Text = tm.ExecutionControlExternalLot.ToString(CultureInfo.InvariantCulture);
		}
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuOk_Click(object sender, RoutedEventArgs e)
	{
		if (tm != null)
		{
			tm.ExecutionControlEnabled = cbEnabled.IsChecked == true;
			try
			{
				tm.ExecutionThresholdMs = int.Parse(tbExecutionThreshold.Text);
			}
			catch
			{
			}
			try
			{
				tm.MaxExecutionsCountAboveThreshold = int.Parse(tbMaxExecutionsCount.Text);
			}
			catch
			{
			}
			try
			{
				tm.MaxConsecutiveExecutionsCountAboveThreshold = int.Parse(tbMaxConsecutiveExecutionsCount.Text);
			}
			catch
			{
			}
			tm.ExecutionControlExternal = cbExternalProvider.IsChecked == true;
			tm.ExecutionControlExternalProvider = (comboProvider.SelectedValue as ConnectionModelBase).Name;
			tm.ExecutionControlExternalSymbol = tbExternalSymbol.Text;
			try
			{
				tm.ExecutionControlExternalPeriod = int.Parse(tbExternalPeriod.Text);
			}
			catch
			{
			}
			try
			{
				tm.ExecutionControlExternalLot = double.Parse(tbExternalLot.Text, CultureInfo.InvariantCulture);
			}
			catch
			{
			}
		}
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
