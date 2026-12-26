using System;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class SchedulerPeriodModel : BaseModel
{
	private TimeSpan _UtcTimeStart;

	private TimeSpan _UtcTimeStop;

	private SchedulerAction _Action;

	public TimeSpan UtcTimeStart
	{
		get
		{
			return _UtcTimeStart;
		}
		set
		{
			if (_UtcTimeStart != value)
			{
				_UtcTimeStart = value;
				OnPropertyChanged("UtcTimeStart");
			}
		}
	}

	public TimeSpan UtcTimeStop
	{
		get
		{
			return _UtcTimeStop;
		}
		set
		{
			if (_UtcTimeStop != value)
			{
				_UtcTimeStop = value;
				OnPropertyChanged("UtcTimeStop");
			}
		}
	}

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

	public void From(SchedulerPeriodModel m)
	{
		UtcTimeStart = m.UtcTimeStart;
		UtcTimeStop = m.UtcTimeStop;
		Action = m.Action;
	}
}
