using System;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class NewsEventModel : BaseModel
{
	private DateTime _realStart;

	private DateTime _realStop;

	private DateTime _realCloseAll;

	private string _Title = string.Empty;

	private string _Currency = string.Empty;

	private NewsImpact _Impact;

	private DateTime _UtcTime = DateTime.UtcNow;

	private DateTime _UtcDate;

	private TimeSpan _UtcTimeOfDay;

	private SchedulerAction _Action;

	private int _StartBeforeInSeconds;

	private int _FinishAfterInSeconds;

	private int _CloseAllAfterInSeconds;

	public DateTime RealStart => _realStart;

	public DateTime RealStop => _realStop;

	public DateTime RealCloseAll => _realCloseAll;

	public string Title
	{
		get
		{
			return _Title;
		}
		set
		{
			if (_Title != value)
			{
				_Title = value;
				OnPropertyChanged("Title");
			}
		}
	}

	public string Currency
	{
		get
		{
			return _Currency;
		}
		set
		{
			if (_Currency != value)
			{
				_Currency = value;
				OnPropertyChanged("Currency");
			}
		}
	}

	public NewsImpact Impact
	{
		get
		{
			return _Impact;
		}
		set
		{
			if (_Impact != value)
			{
				_Impact = value;
				OnPropertyChanged("Impact");
			}
		}
	}

	public DateTime UtcTime
	{
		get
		{
			return _UtcTime;
		}
		set
		{
			if (_UtcTime != value)
			{
				_UtcTime = value;
				OnPropertyChanged("UtcTime");
				RecalculateRealStartStop();
				RecalculateSeparateTimes();
			}
		}
	}

	[XmlIgnore]
	public DateTime UtcDate
	{
		get
		{
			return _UtcDate;
		}
		set
		{
			if (_UtcDate != value)
			{
				_UtcDate = value;
				OnPropertyChanged("UtcDate");
				RecalculateUtcTime();
			}
		}
	}

	[XmlIgnore]
	public TimeSpan UtcTimeOfDay
	{
		get
		{
			return _UtcTimeOfDay;
		}
		set
		{
			if (_UtcTimeOfDay != value)
			{
				_UtcTimeOfDay = value;
				OnPropertyChanged("UtcTimeOfDay");
				RecalculateUtcTime();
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

	public int StartBeforeInSeconds
	{
		get
		{
			return _StartBeforeInSeconds;
		}
		set
		{
			if (_StartBeforeInSeconds != value)
			{
				_StartBeforeInSeconds = value;
				OnPropertyChanged("StartBeforeInSeconds");
				RecalculateRealStartStop();
			}
		}
	}

	public int FinishAfterInSeconds
	{
		get
		{
			return _FinishAfterInSeconds;
		}
		set
		{
			if (_FinishAfterInSeconds != value)
			{
				_FinishAfterInSeconds = value;
				OnPropertyChanged("FinishAfterInSeconds");
				RecalculateRealStartStop();
			}
		}
	}

	public int CloseAllAfterInSeconds
	{
		get
		{
			return _CloseAllAfterInSeconds;
		}
		set
		{
			if (_CloseAllAfterInSeconds != value)
			{
				_CloseAllAfterInSeconds = value;
				OnPropertyChanged("CloseAllAfterInSeconds");
				RecalculateRealStartStop();
			}
		}
	}

	private void RecalculateUtcTime()
	{
		UtcTime = UtcDate.Add(UtcTimeOfDay);
	}

	private void RecalculateSeparateTimes()
	{
		DateTime date = UtcTime.Date;
		TimeSpan timeOfDay = UtcTime.TimeOfDay;
		bool flag = false;
		bool flag2 = false;
		if (date != _UtcDate)
		{
			_UtcDate = date;
			flag = true;
		}
		if (timeOfDay != _UtcTimeOfDay)
		{
			_UtcTimeOfDay = timeOfDay;
			flag2 = true;
		}
		if (flag)
		{
			OnPropertyChanged("UtcDate");
		}
		if (flag2)
		{
			OnPropertyChanged("UtcTimeOfDay");
		}
	}

	private void RecalculateRealStartStop()
	{
		_realStart = _UtcTime.AddSeconds(-_StartBeforeInSeconds);
		_realStop = _UtcTime.AddSeconds(FinishAfterInSeconds);
		_realCloseAll = _UtcTime.AddSeconds(CloseAllAfterInSeconds);
		OnPropertyChanged("RealStart");
		OnPropertyChanged("RealStop");
		OnPropertyChanged("RealCloseAll");
	}

	public void From(NewsEventModel m)
	{
		Title = m.Title;
		Currency = m.Currency;
		Impact = m.Impact;
		UtcTime = m.UtcTime;
		UtcDate = m.UtcDate;
		UtcTimeOfDay = m.UtcTimeOfDay;
		Action = m.Action;
		StartBeforeInSeconds = m.StartBeforeInSeconds;
		FinishAfterInSeconds = m.FinishAfterInSeconds;
		CloseAllAfterInSeconds = m.CloseAllAfterInSeconds;
	}
}
