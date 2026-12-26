using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class SchedulerDayModel : BaseModel
{
	private SchedulerAction _Action;

	private ObservableCollection<SchedulerPeriodModel> _Periods = new ObservableCollection<SchedulerPeriodModel>();

	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(SchedulerDayModel));

	public SchedulerAction Action
	{
		get
		{
			return _Action;
		}
		set
		{
			if (_Action != value)
			{
				_Action = value;
				OnPropertyChanged("Action");
			}
		}
	}

	public ObservableCollection<SchedulerPeriodModel> Periods
	{
		get
		{
			return _Periods;
		}
		set
		{
			if (_Periods != value)
			{
				_Periods = value;
				OnPropertyChanged("Periods");
			}
		}
	}

	private static XmlSerializer Serializer => _serializer;

	public void From(SchedulerDayModel m)
	{
		Action = m.Action;
		Periods.Clear();
		foreach (SchedulerPeriodModel period in m.Periods)
		{
			SchedulerPeriodModel schedulerPeriodModel = new SchedulerPeriodModel();
			schedulerPeriodModel.From(period);
			Periods.Add(schedulerPeriodModel);
		}
	}

	private static string ConfigPathname()
	{
		return Path.Combine(Path.Combine(AppContext.BaseDirectory, ".cfg"), "options.xml");
	}

	public static SchedulerDayModel Load(string filename)
	{
		SchedulerDayModel schedulerDayModel = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			schedulerDayModel = Serializer.Deserialize(stream) as SchedulerDayModel;
		}
		catch
		{
		}
		if (schedulerDayModel == null)
		{
			schedulerDayModel = new SchedulerDayModel();
		}
		SchedulerDayModel schedulerDayModel2 = schedulerDayModel;
		if (schedulerDayModel2.Periods == null)
		{
			ObservableCollection<SchedulerPeriodModel> observableCollection = (schedulerDayModel2.Periods = new ObservableCollection<SchedulerPeriodModel>());
		}
		return schedulerDayModel;
	}

	public void Save(string filename)
	{
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Create);
			Serializer.Serialize(stream, this);
		}
		catch
		{
		}
	}
}
