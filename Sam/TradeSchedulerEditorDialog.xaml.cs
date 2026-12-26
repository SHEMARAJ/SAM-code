using System;
using System.CodeDom.Compiler;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class TradeSchedulerEditorDialog : Window, IComponentConnector
{
	private readonly TabModel model;

	public TradeSchedulerEditorDialog(TabModel tm)
	{
		InitializeComponent();
		model = tm;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		cbEnabled.IsChecked = !string.IsNullOrEmpty(model.SchedulerGuid);
		cbAutostart.IsChecked = model.SchedulerAutoStart;
		if (State.SchedulersConfig != null && State.SchedulersConfig.Schedulers != null)
		{
			dgSchedulers.ItemsSource = State.SchedulersConfig.Schedulers;
			ICollectionView defaultView = CollectionViewSource.GetDefaultView(dgSchedulers.ItemsSource);
			((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
			((Collection<SortDescription>)(object)defaultView.SortDescriptions).Add(new SortDescription("Name", ListSortDirection.Ascending));
			SchedulerModel schedulerModel = State.SchedulersConfig.Schedulers.FirstOrDefault((SchedulerModel x) => x.Guid == model.SchedulerGuid);
			if (schedulerModel != null)
			{
				dgSchedulers.SelectedValue = schedulerModel;
			}
		}
		SetEnabled();
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		if (cbEnabled.IsChecked == true && dgSchedulers.SelectedValue is SchedulerModel schedulerModel)
		{
			model.SchedulerGuid = schedulerModel.Guid;
		}
		else
		{
			model.SchedulerGuid = string.Empty;
		}
		model.SchedulerAutoStart = cbAutostart.IsChecked == true;
		model.RestoreScheduler();
		State.TabsConfig.Save();
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void SetEnabled()
	{
		dgSchedulers.IsEnabled = cbEnabled.IsChecked == true;
		cbAutostart.IsEnabled = cbEnabled.IsChecked == true;
	}

	private void Enabled_Checked(object sender, RoutedEventArgs e)
	{
		SetEnabled();
		if (!(dgSchedulers.SelectedValue is SchedulerModel) && State.SchedulersConfig.Schedulers.Count > 0)
		{
			dgSchedulers.SelectedIndex = 0;
		}
	}

	private void Enabled_Unchecked(object sender, RoutedEventArgs e)
	{
		SetEnabled();
	}}
