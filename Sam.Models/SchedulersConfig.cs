using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class SchedulersConfig : BaseModel
{
	private ObservableCollection<SchedulerModel> _Schedulers = new ObservableCollection<SchedulerModel>();

	private static XmlSerializer _serilaizer = new XmlSerializer(typeof(SchedulersConfig));

	private static XmlSerializer Serializer = _serilaizer;

	public ObservableCollection<SchedulerModel> Schedulers
	{
		get
		{
			return _Schedulers;
		}
		set
		{
			if (_Schedulers != value)
			{
				_Schedulers = value;
				OnPropertyChanged("Schedulers");
			}
		}
	}

	public void CalculateCurrentState()
	{
		foreach (SchedulerModel scheduler in Schedulers)
		{
			scheduler.CalculateCurrentState();
		}
	}

	public static string ConfigPathname()
	{
		return Path.Combine(AppContext.BaseDirectory, ".cfg", "schedulers.xml");
	}

	public static SchedulersConfig Load()
	{
		return Load(ConfigPathname());
	}

	private static SchedulersConfig Load(string filename)
	{
		SchedulersConfig schedulersConfig = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			schedulersConfig = Serializer.Deserialize(stream) as SchedulersConfig;
		}
		catch
		{
		}
		if (schedulersConfig == null)
		{
			schedulersConfig = new SchedulersConfig();
		}
		SchedulersConfig schedulersConfig2 = schedulersConfig;
		if (schedulersConfig2.Schedulers == null)
		{
			ObservableCollection<SchedulerModel> observableCollection = (schedulersConfig2.Schedulers = new ObservableCollection<SchedulerModel>());
		}
		return schedulersConfig;
	}

	public void Save()
	{
		Save(ConfigPathname());
	}

	private void Save(string filename)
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
