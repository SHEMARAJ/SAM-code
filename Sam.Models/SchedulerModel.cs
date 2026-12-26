using System;
using System.Collections.ObjectModel;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class SchedulerModel : BaseModel
{
	private string _Name = string.Empty;

	private SchedulerAction _CurrentAction;

	private SchedulerStrategyState _StrategyState;

	private ObservableCollection<NewsEventModel> _News = new ObservableCollection<NewsEventModel>();

	private SchedulerDayModel _Monday = new SchedulerDayModel
	{
		Action = SchedulerAction.Maintaining,
		Periods = GetWorkingDayPeriods()
	};

	private SchedulerDayModel _Tuesday = new SchedulerDayModel
	{
		Action = SchedulerAction.Maintaining,
		Periods = GetWorkingDayPeriods()
	};

	private SchedulerDayModel _Wednesday = new SchedulerDayModel
	{
		Action = SchedulerAction.Maintaining,
		Periods = GetWorkingDayPeriods()
	};

	private SchedulerDayModel _Thursday = new SchedulerDayModel
	{
		Action = SchedulerAction.Maintaining,
		Periods = GetWorkingDayPeriods()
	};

	private SchedulerDayModel _Friday = new SchedulerDayModel
	{
		Action = SchedulerAction.Maintaining,
		Periods = GetWorkingDayPeriods()
	};

	private SchedulerDayModel _Saturday = new SchedulerDayModel
	{
		Action = SchedulerAction.CloseAll
	};

	private SchedulerDayModel _Sunday = new SchedulerDayModel
	{
		Action = SchedulerAction.CloseAll
	};

	public string Guid { get; set; } = string.Empty;

	public string Name
	{
		get
		{
			return _Name;
		}
		set
		{
			if (_Name != value)
			{
				_Name = value;
				OnPropertyChanged("Name");
			}
		}
	}

	[XmlIgnore]
	public SchedulerAction CurrentAction
	{
		get
		{
			return _CurrentAction;
		}
		set
		{
			if (_CurrentAction != value)
			{
				_CurrentAction = value;
				OnPropertyChanged("CurrentAction");
			}
		}
	}

	[XmlIgnore]
	public SchedulerStrategyState StrategyState
	{
		get
		{
			return _StrategyState;
		}
		set
		{
			if (_StrategyState != value)
			{
				_StrategyState = value;
				OnPropertyChanged("StrategyState");
			}
		}
	}

	public ObservableCollection<NewsEventModel> News
	{
		get
		{
			return _News;
		}
		set
		{
			if (_News != value)
			{
				_News = value;
				OnPropertyChanged("News");
			}
		}
	}

	public SchedulerDayModel Monday
	{
		get
		{
			return _Monday;
		}
		set
		{
			if (_Monday != value)
			{
				_Monday = value;
				OnPropertyChanged("Monday");
			}
		}
	}

	public SchedulerDayModel Tuesday
	{
		get
		{
			return _Tuesday;
		}
		set
		{
			if (_Tuesday != value)
			{
				_Tuesday = value;
				OnPropertyChanged("Tuesday");
			}
		}
	}

	public SchedulerDayModel Wednesday
	{
		get
		{
			return _Wednesday;
		}
		set
		{
			if (_Wednesday != value)
			{
				_Wednesday = value;
				OnPropertyChanged("Wednesday");
			}
		}
	}

	public SchedulerDayModel Thursday
	{
		get
		{
			return _Thursday;
		}
		set
		{
			if (_Thursday != value)
			{
				_Thursday = value;
				OnPropertyChanged("Thursday");
			}
		}
	}

	public SchedulerDayModel Friday
	{
		get
		{
			return _Friday;
		}
		set
		{
			if (_Friday != value)
			{
				_Friday = value;
				OnPropertyChanged("Friday");
			}
		}
	}

	public SchedulerDayModel Saturday
	{
		get
		{
			return _Saturday;
		}
		set
		{
			if (_Saturday != value)
			{
				_Saturday = value;
				OnPropertyChanged("Saturday");
			}
		}
	}

	public SchedulerDayModel Sunday
	{
		get
		{
			return _Sunday;
		}
		set
		{
			if (_Sunday != value)
			{
				_Sunday = value;
				OnPropertyChanged("Sunday");
			}
		}
	}

	private static ObservableCollection<SchedulerPeriodModel> GetWorkingDayPeriods()
	{
		return new ObservableCollection<SchedulerPeriodModel>
		{
			new SchedulerPeriodModel
			{
				Action = SchedulerAction.CloseAll,
				UtcTimeStart = new TimeSpan(0, 0, 0),
				UtcTimeStop = new TimeSpan(5, 59, 59)
			},
			new SchedulerPeriodModel
			{
				Action = SchedulerAction.Trade,
				UtcTimeStart = new TimeSpan(6, 0, 0),
				UtcTimeStop = new TimeSpan(17, 59, 59)
			},
			new SchedulerPeriodModel
			{
				Action = SchedulerAction.Maintaining,
				UtcTimeStart = new TimeSpan(18, 0, 0),
				UtcTimeStop = new TimeSpan(18, 59, 59)
			},
			new SchedulerPeriodModel
			{
				Action = SchedulerAction.CloseAll,
				UtcTimeStart = new TimeSpan(19, 0, 0),
				UtcTimeStop = new TimeSpan(23, 59, 59)
			}
		};
	}

	public void CalculateCurrentState()
	{
		CalculateCurrentState(DateTime.UtcNow);
	}

	public void CalculateCurrentState(DateTime time)
	{
		time = new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, time.Second);
		SchedulerDayModel schedulerDayModel = Monday;
		if (time.DayOfWeek == DayOfWeek.Tuesday)
		{
			schedulerDayModel = Tuesday;
		}
		else if (time.DayOfWeek == DayOfWeek.Wednesday)
		{
			schedulerDayModel = Wednesday;
		}
		else if (time.DayOfWeek == DayOfWeek.Thursday)
		{
			schedulerDayModel = Thursday;
		}
		else if (time.DayOfWeek == DayOfWeek.Friday)
		{
			schedulerDayModel = Friday;
		}
		else if (time.DayOfWeek == DayOfWeek.Saturday)
		{
			schedulerDayModel = Saturday;
		}
		else if (time.DayOfWeek == DayOfWeek.Sunday)
		{
			schedulerDayModel = Sunday;
		}
		SchedulerAction currentAction = schedulerDayModel.Action;
		SchedulerStrategyState strategyState = SchedulerStrategyState.Stopped;
		foreach (SchedulerPeriodModel period in schedulerDayModel.Periods)
		{
			if (time.TimeOfDay >= period.UtcTimeStart && time.TimeOfDay <= period.UtcTimeStop)
			{
				currentAction = period.Action;
				strategyState = SchedulerStrategyState.Started;
				break;
			}
		}
		foreach (NewsEventModel item in News)
		{
			if (time >= item.RealStart && time <= item.RealStop)
			{
				currentAction = item.Action;
				strategyState = SchedulerStrategyState.Started;
				if (time >= item.RealCloseAll)
				{
					currentAction = SchedulerAction.CloseAll;
				}
				break;
			}
		}
		CurrentAction = currentAction;
		StrategyState = strategyState;
	}

	public void From(SchedulerModel m)
	{
		Guid = m.Guid;
		Name = m.Name;
		CurrentAction = m.CurrentAction;
		StrategyState = m.StrategyState;
		News.Clear();
		foreach (NewsEventModel item in m.News)
		{
			NewsEventModel newsEventModel = new NewsEventModel();
			newsEventModel.From(item);
			News.Add(newsEventModel);
		}
		Monday.From(m.Monday);
		Tuesday.From(m.Tuesday);
		Wednesday.From(m.Wednesday);
		Thursday.From(m.Thursday);
		Friday.From(m.Friday);
		Saturday.From(m.Saturday);
		Sunday.From(m.Sunday);
	}
}
