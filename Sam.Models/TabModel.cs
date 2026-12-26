using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Services;

namespace Sam.Models;

public class TabModel : TradeModelBase
{
	private Brush _LastLogBrush;

	private DateTime? _DashCurrentTime;

	private double? _DashLiveEquity;

	private double _DashSessionProfitPt;

	private double _DashMaximumDrawdownPt;

	private int _DashSignals;

	private TradeSchedulerAction _DashSchedulerAction;

	private ProviderModel _Fast;

	private ProviderModel _Slow;

	private ObservableCollection<ProviderModel> _Providers;

	private ObservableCollection<ProviderModel> _FastProviders;

	private ObservableCollection<ProviderModel> _SlowProviders;

	private ProviderModel _Slow2;

	private SchedulerModel _Scheduler;

	[XmlIgnore]
	public Action<string, DateTime> LogInfo;

	[XmlIgnore]
	public Action<string, DateTime> LogError;

	[XmlIgnore]
	public Action<string, DateTime> LogWarning;

	[XmlIgnore]
	public Action LogClear;

	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(TabModel));

	[XmlIgnore]
	public Brush LastLogBrush
	{
		get
		{
			return _LastLogBrush;
		}
		set
		{
			if (_LastLogBrush != value)
			{
				_LastLogBrush = value;
				OnPropertyChanged("LastLogBrush");
			}
		}
	}

	[XmlIgnore]
	public DateTime? DashCurrentTime
	{
		get
		{
			return _DashCurrentTime;
		}
		set
		{
			if (_DashCurrentTime != value)
			{
				_DashCurrentTime = value;
				OnPropertyChanged("DashCurrentTime");
			}
		}
	}

	[XmlIgnore]
	public double? DashLiveEquity
	{
		get
		{
			return _DashLiveEquity;
		}
		set
		{
			if (_DashLiveEquity != value)
			{
				_DashLiveEquity = value;
				OnPropertyChanged("DashLiveEquity");
			}
		}
	}

	[XmlIgnore]
	public double DashSessionProfitPt
	{
		get
		{
			return _DashSessionProfitPt;
		}
		set
		{
			if (_DashSessionProfitPt != value)
			{
				_DashSessionProfitPt = value;
				OnPropertyChanged("DashSessionProfitPt");
			}
		}
	}

	[XmlIgnore]
	public double DashMaximumDrawdownPt
	{
		get
		{
			return _DashMaximumDrawdownPt;
		}
		set
		{
			if (_DashMaximumDrawdownPt != value)
			{
				_DashMaximumDrawdownPt = value;
				OnPropertyChanged("DashMaximumDrawdownPt");
			}
		}
	}

	[XmlIgnore]
	public int DashSignals
	{
		get
		{
			return _DashSignals;
		}
		set
		{
			if (_DashSignals != value)
			{
				_DashSignals = value;
				OnPropertyChanged("DashSignals");
			}
		}
	}

	[XmlIgnore]
	public TradeSchedulerAction DashSchedulerAction
	{
		get
		{
			return _DashSchedulerAction;
		}
		set
		{
			if (_DashSchedulerAction != value)
			{
				_DashSchedulerAction = value;
				OnPropertyChanged("DashSchedulerAction");
			}
		}
	}

	public ProviderModel Fast
	{
		get
		{
			return _Fast;
		}
		set
		{
			if (_Fast != value)
			{
				_Fast = value;
				OnPropertyChanged("Fast");
			}
		}
	}

	public ProviderModel Slow
	{
		get
		{
			return _Slow;
		}
		set
		{
			if (_Slow != value)
			{
				_Slow = value;
				OnPropertyChanged("Slow");
			}
		}
	}

	public ObservableCollection<ProviderModel> Providers
	{
		get
		{
			return _Providers;
		}
		set
		{
			if (_Providers != value)
			{
				_Providers = value;
				OnPropertyChanged("Providers");
			}
		}
	}

	public ObservableCollection<ProviderModel> FastProviders
	{
		get
		{
			return _FastProviders;
		}
		set
		{
			if (_FastProviders != value)
			{
				_FastProviders = value;
				OnPropertyChanged("FastProviders");
			}
		}
	}

	public ObservableCollection<ProviderModel> SlowProviders
	{
		get
		{
			return _SlowProviders;
		}
		set
		{
			if (_SlowProviders != value)
			{
				_SlowProviders = value;
				OnPropertyChanged("SlowProviders");
			}
		}
	}

	public ProviderModel Slow2
	{
		get
		{
			return _Slow2;
		}
		set
		{
			if (_Slow2 != value)
			{
				_Slow2 = value;
				OnPropertyChanged("Slow2");
			}
		}
	}

	[XmlIgnore]
	public SchedulerModel Scheduler
	{
		get
		{
			return _Scheduler;
		}
		set
		{
			if (_Scheduler != value)
			{
				_Scheduler = value;
				OnPropertyChanged("Scheduler");
			}
		}
	}

	[XmlIgnore]
	public TradeSchedulerAction CurrentSchedulerAction { get; set; }

	private static XmlSerializer Serializer => _serializer;

	public TabModel()
	{
		Fast = new ProviderModel();
		Slow = new ProviderModel();
		Slow2 = new ProviderModel();
		Providers = new ObservableCollection<ProviderModel>();
		FastProviders = new ObservableCollection<ProviderModel>();
		SlowProviders = new ObservableCollection<ProviderModel>();
		Fast.Parent = this;
		Slow.Parent = this;
		Slow2.Parent = this;
	}

	public void DashStart()
	{
		DashCurrentTime = null;
		DashLiveEquity = null;
		DashSessionProfitPt = 0.0;
		DashMaximumDrawdownPt = 0.0;
		DashSignals = 0;
		DashSchedulerAction = CurrentSchedulerAction;
	}

	public void RestoreScheduler()
	{
		Scheduler = State.SchedulersConfig.Schedulers.FirstOrDefault((SchedulerModel x) => x.Guid == SchedulerGuid);
		CalculateTradeSchedulerAction();
	}

	public void BacktestCloneScheduler(DateTime time)
	{
		if (!string.IsNullOrEmpty(SchedulerGuid))
		{
			SchedulerModel schedulerModel = State.SchedulersConfig.Schedulers.FirstOrDefault((SchedulerModel x) => x.Guid == SchedulerGuid);
			if (schedulerModel != null)
			{
				Scheduler = new SchedulerModel();
				Scheduler.From(schedulerModel);
				Scheduler.CalculateCurrentState(time);
				CalculateTradeSchedulerAction();
			}
		}
	}

	public void BacktestSchedulerTick(DateTime time)
	{
		if (Scheduler != null)
		{
			Scheduler.CalculateCurrentState(time);
			CalculateTradeSchedulerAction();
		}
	}

	public bool SchedulerAllowToOpenNewPositions()
	{
		if (CurrentSchedulerAction != TradeSchedulerAction.Trade)
		{
			return CurrentSchedulerAction == TradeSchedulerAction.NotSet;
		}
		return true;
	}

	public void CalculateTradeSchedulerAction()
	{
		if (_Scheduler == null)
		{
			CurrentSchedulerAction = TradeSchedulerAction.NotSet;
		}
		else if (_Scheduler.CurrentAction == SchedulerAction.Trade)
		{
			CurrentSchedulerAction = TradeSchedulerAction.Trade;
		}
		else if (_Scheduler.CurrentAction == SchedulerAction.Maintaining)
		{
			CurrentSchedulerAction = TradeSchedulerAction.Maintaining;
		}
		else if (_Scheduler.CurrentAction == SchedulerAction.CloseAll)
		{
			CurrentSchedulerAction = TradeSchedulerAction.CloseAll;
		}
		else
		{
			CurrentSchedulerAction = TradeSchedulerAction.NotSet;
		}
	}

	public TabModel CloneWithTmpFile()
	{
		try
		{
			string text = Path.Combine(Path.Combine(AppContext.BaseDirectory, ".tmp"), "tabclone.xml");
			SaveForBacktest(text);
			TabModel result = LoadForBacktest(text);
			File.Delete(text);
			return result;
		}
		catch
		{
		}
		return null;
	}

	public static TabModel LoadForBacktest(string filename)
	{
		TabModel tabModel = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			tabModel = Serializer.Deserialize(stream) as TabModel;
		}
		catch
		{
		}
		tabModel?.GenerateGuid();
		return tabModel;
	}

	public void SaveForBacktest(string filename)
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
