using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class DailyScheduleControl : UserControl, IComponentConnector, IStyleConnector
{
	private bool wasFirstLoad;

	private static readonly string fileFilter = "DailySchedule|*.dailyschedule";

	public DailyScheduleControl()
	{
		InitializeComponent();
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		if (!wasFirstLoad)
		{
			wasFirstLoad = true;
		}
	}

	private void UserControl_Unloaded(object sender, RoutedEventArgs e)
	{
		State.SchedulersConfig?.Save();
	}

	private void AddPeriod_Click(object sender, RoutedEventArgs e)
	{
		if (!(DataContext is SchedulerDayModel schedulerDayModel))
		{
			return;
		}
		SchedulerPeriodEditorDialog schedulerPeriodEditorDialog = new SchedulerPeriodEditorDialog(new SchedulerPeriodModel())
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (schedulerPeriodEditorDialog.ShowDialog() != true)
		{
			return;
		}
		List<SchedulerPeriodModel> list = schedulerDayModel.Periods.ToList();
		list.Add(schedulerPeriodEditorDialog.Period);
		list.Sort((SchedulerPeriodModel a, SchedulerPeriodModel b) => a.UtcTimeStart.CompareTo(b.UtcTimeStart));
		schedulerDayModel.Periods.Clear();
		foreach (SchedulerPeriodModel item in list)
		{
			schedulerDayModel.Periods.Add(item);
		}
		dgPeriods.SelectedValue = schedulerPeriodEditorDialog.Period;
		State.SchedulersConfig.Save();
	}

	private void EditPeriod_Click(object sender, RoutedEventArgs e)
	{
		if (!(dgPeriods.SelectedValue is SchedulerPeriodModel schedulerPeriodModel) || !(DataContext is SchedulerDayModel schedulerDayModel))
		{
			return;
		}
		SchedulerPeriodEditorDialog schedulerPeriodEditorDialog = new SchedulerPeriodEditorDialog(schedulerPeriodModel)
		{
			Owner = Application.Current.MainWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner
		};
		if (schedulerPeriodEditorDialog.ShowDialog() != true)
		{
			return;
		}
		schedulerPeriodModel.From(schedulerPeriodEditorDialog.Period);
		List<SchedulerPeriodModel> list = schedulerDayModel.Periods.ToList();
		list.Sort((SchedulerPeriodModel a, SchedulerPeriodModel b) => a.UtcTimeStart.CompareTo(b.UtcTimeStart));
		schedulerDayModel.Periods.Clear();
		foreach (SchedulerPeriodModel item in list)
		{
			schedulerDayModel.Periods.Add(item);
		}
		dgPeriods.SelectedValue = schedulerPeriodModel;
		State.SchedulersConfig.Save();
	}

	private void DeletePeriod_Click(object sender, RoutedEventArgs e)
	{
		if (dgPeriods.SelectedValue is SchedulerPeriodModel schedulerPeriodModel && DataContext is SchedulerDayModel schedulerDayModel && new MessageWindow($"Are you sure want to remove\r\n{schedulerPeriodModel.UtcTimeStart} - {schedulerPeriodModel.UtcTimeStop}?", MessageWindowType.Question).ShowDialog() == true)
		{
			schedulerDayModel.Periods.Remove(schedulerPeriodModel);
			State.SchedulersConfig.Save();
		}
	}

	private static string CreateDailyScheduleFolder()
	{
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".dailyschedules");
		try
		{
			Directory.CreateDirectory(text);
		}
		catch
		{
		}
		return text;
	}

	private void Load_Click(object sender, RoutedEventArgs e)
	{
		if (!(DataContext is SchedulerDayModel schedulerDayModel))
		{
			return;
		}
		string initialDirectory = CreateDailyScheduleFolder();
		string text = Global.OpenFileDialog(fileFilter, initialDirectory);
		if (!string.IsNullOrEmpty(text))
		{
			SchedulerDayModel schedulerDayModel2 = SchedulerDayModel.Load(text);
			if (schedulerDayModel2 != null)
			{
				schedulerDayModel.From(schedulerDayModel2);
			}
		}
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		if (DataContext is SchedulerDayModel schedulerDayModel)
		{
			string initialDirectory = CreateDailyScheduleFolder();
			string text = Global.SaveFileDialog(fileFilter, initialDirectory);
			if (!string.IsNullOrEmpty(text))
			{
				schedulerDayModel.Save(text);
			}
		}
	}
}
