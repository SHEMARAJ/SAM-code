using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class SchedulersControl : UserControl, IComponentConnector, IStyleConnector
{
	private bool wasFirstLoad;

	public SchedulersControl()
	{
		InitializeComponent();
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		if (wasFirstLoad)
		{
			return;
		}
		wasFirstLoad = true;
		if (State.SchedulersConfig != null && State.SchedulersConfig.Schedulers != null)
		{
			dgSchedulers.ItemsSource = State.SchedulersConfig.Schedulers;
			ICollectionView defaultView = CollectionViewSource.GetDefaultView(dgSchedulers.ItemsSource);
			((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
			((Collection<SortDescription>)(object)defaultView.SortDescriptions).Add(new SortDescription("Name", ListSortDirection.Ascending));
			if (State.SchedulersConfig.Schedulers.Count > 0)
			{
				dgSchedulers.SelectedIndex = 0;
			}
		}
	}

	private void UserControl_Unloaded(object sender, RoutedEventArgs e)
	{
		State.SchedulersConfig?.Save();
	}

	private void AddNewScheduler_Click(object sender, RoutedEventArgs e)
	{
		SchedulerModel schedulerModel = new SchedulerModel
		{
			Name = "New Scheduler",
			Guid = Guid.NewGuid().ToString("N")
		};
		State.SchedulersConfig.Schedulers.Add(schedulerModel);
		dgSchedulers.SelectedValue = schedulerModel;
		State.SchedulersConfig.Save();
		UpdateCollectionViewForAllSchedulers();
	}

	private void DeleteScheduler_Click(object sender, RoutedEventArgs e)
	{
		if (!(dgSchedulers.SelectedValue is SchedulerModel schedulerModel))
		{
			return;
		}
		string text = string.Empty;
		foreach (TabModel tab in State.TabsConfig.Tabs)
		{
			if (tab.SchedulerGuid == schedulerModel.Guid)
			{
				text = tab.Title;
				break;
			}
		}
		if (!string.IsNullOrEmpty(text))
		{
			new MessageWindow("Scheduler is connected to\r\ntrading strategy\r\n" + text, MessageWindowType.Error).ShowDialog();
		}
		else if (new MessageWindow("Are you sure want to remove\r\n" + schedulerModel.Name + "\r\nscheduler?", MessageWindowType.Question).ShowDialog() == true)
		{
			State.SchedulersConfig.Schedulers.Remove(schedulerModel);
			State.SchedulersConfig.Save();
			UpdateCollectionViewForAllSchedulers();
		}
	}

	private void UpdateCollectionViewForAllSchedulers()
	{
		CollectionViewSource.GetDefaultView(dgSchedulers.ItemsSource).Refresh();
	}

	private void TextBox_LostFocus(object sender, RoutedEventArgs e)
	{
		UpdateCollectionViewForAllSchedulers();
	}

	private void DownloadNewsEvent_Click(object sender, RoutedEventArgs e)
	{
		if (!(dgSchedulers.SelectedValue is SchedulerModel schedulerModel))
		{
			return;
		}
		NewsLoaderDialog newsLoaderDialog = new NewsLoaderDialog
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (newsLoaderDialog.ShowDialog() != true)
		{
			return;
		}
		schedulerModel.News.Clear();
		List<NewsEventModel> list = newsLoaderDialog.SelectedEvents.ToList();
		list.Sort((NewsEventModel a, NewsEventModel b) => a.UtcTime.CompareTo(b.UtcTime));
		foreach (NewsEventModel item in list)
		{
			schedulerModel.News.Add(item);
		}
	}

	private void DeleteAllNewsEvents_Click(object sender, RoutedEventArgs e)
	{
		if (dgSchedulers.SelectedValue is SchedulerModel schedulerModel && new MessageWindow("Are you sure want to\r\nclear news for \r\n" + schedulerModel.Name + "?", MessageWindowType.Question).ShowDialog() == true)
		{
			schedulerModel.News.Clear();
		}
	}

	private void AddNewsEvent_Click(object sender, RoutedEventArgs e)
	{
		if (!(dgSchedulers.SelectedValue is SchedulerModel schedulerModel))
		{
			return;
		}
		NewsEventEditorDialog newsEventEditorDialog = new NewsEventEditorDialog(new NewsEventModel
		{
			Action = SchedulerAction.Trade,
			Currency = "USD",
			FinishAfterInSeconds = 900,
			CloseAllAfterInSeconds = 840,
			Impact = NewsImpact.High,
			StartBeforeInSeconds = 30,
			Title = "New Event",
			UtcDate = DateTime.UtcNow
		})
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (newsEventEditorDialog.ShowDialog() != true)
		{
			return;
		}
		List<NewsEventModel> list = schedulerModel.News.ToList();
		list.Add(newsEventEditorDialog.Event);
		list.Sort((NewsEventModel a, NewsEventModel b) => a.UtcTime.CompareTo(b.UtcTime));
		schedulerModel.News.Clear();
		foreach (NewsEventModel item in list)
		{
			schedulerModel.News.Add(item);
		}
		dgNews.SelectedValue = newsEventEditorDialog.Event;
		State.SchedulersConfig.Save();
	}

	private void EditNewsEvent_Click(object sender, RoutedEventArgs e)
	{
		if (!(dgSchedulers.SelectedValue is SchedulerModel schedulerModel) || !(dgNews.SelectedValue is NewsEventModel newsEventModel))
		{
			return;
		}
		NewsEventEditorDialog newsEventEditorDialog = new NewsEventEditorDialog(newsEventModel)
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (newsEventEditorDialog.ShowDialog() != true)
		{
			return;
		}
		newsEventModel.From(newsEventEditorDialog.Event);
		List<NewsEventModel> list = schedulerModel.News.ToList();
		list.Sort((NewsEventModel a, NewsEventModel b) => a.UtcTime.CompareTo(b.UtcTime));
		schedulerModel.News.Clear();
		foreach (NewsEventModel item in list)
		{
			schedulerModel.News.Add(item);
		}
		dgNews.SelectedValue = newsEventModel;
		State.SchedulersConfig.Save();
	}

	private void DeleteNewsEvent_Click(object sender, RoutedEventArgs e)
	{
		if (dgSchedulers.SelectedValue is SchedulerModel schedulerModel && dgNews.SelectedValue is NewsEventModel newsEventModel && new MessageWindow("Are you sure want to remove \r\n" + newsEventModel.Title + "?", MessageWindowType.Question).ShowDialog() == true)
		{
			schedulerModel.News.Remove(newsEventModel);
			State.SchedulersConfig.Save();
		}
	}}
