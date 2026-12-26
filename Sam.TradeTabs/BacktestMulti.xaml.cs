using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml.Serialization;
using Microsoft.Win32;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Helpers;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;

namespace Sam.TradeTabs;

public partial class BacktestMulti : UserControl, INotifyPropertyChanged, IComponentConnector, IStyleConnector
{
	public class OptimizationParameter : BaseModel
	{
		private bool _Enabled;

		private double _CurrentValue;

		private double _Start;

		private double _End;

		private double _Step;

		public string Scope { get; set; } = string.Empty;

		public string PropertyName { get; set; } = string.Empty;

		public string BlockTitle { get; set; } = "Root";

		public int BlockOrder { get; set; } = 10;

		public string Name
		{
			get
			{
				if (!string.IsNullOrEmpty(Scope))
				{
					return Scope + "." + PropertyName;
				}
				return PropertyName;
			}
		}

		public string ShortName
		{
			get
			{
				string name = Name;
				int num = name.LastIndexOf('.');
				if (num < 0 || num >= name.Length - 1)
				{
					return name;
				}
				return name.Substring(num + 1);
			}
		}

		public string Key => Scope + "|" + PropertyName;

		public bool IsBoolean { get; set; }

		public bool IsEnum { get; set; }

		public string[] EnumNames { get; set; } = Array.Empty<string>();

		public bool Enabled
		{
			get
			{
				return _Enabled;
			}
			set
			{
				if (_Enabled != value)
				{
					_Enabled = value;
					OnPropertyChanged("Enabled");
				}
			}
		}

		public double CurrentValue
		{
			get
			{
				return _CurrentValue;
			}
			set
			{
				if (_CurrentValue != value)
				{
					_CurrentValue = value;
					OnPropertyChanged("CurrentValue");
					OnPropertyChanged("CurrentView");
				}
			}
		}

		public double Start
		{
			get
			{
				return _Start;
			}
			set
			{
				if (_Start != value)
				{
					_Start = value;
					OnPropertyChanged("Start");
					OnPropertyChanged("StartView");
				}
			}
		}

		public double End
		{
			get
			{
				return _End;
			}
			set
			{
				if (_End != value)
				{
					_End = value;
					OnPropertyChanged("End");
					OnPropertyChanged("EndView");
				}
			}
		}

		public double Step
		{
			get
			{
				return _Step;
			}
			set
			{
				if (_Step != value)
				{
					_Step = value;
					OnPropertyChanged("Step");
					OnPropertyChanged("StepView");
				}
			}
		}

		public string CurrentView => ScalarToView(CurrentValue);

		public string StartView
		{
			get
			{
				return ScalarToView(Start);
			}
			set
			{
				if (TryParseScalar(value, out var parsed))
				{
					Start = parsed;
				}
			}
		}

		public string EndView
		{
			get
			{
				return ScalarToView(End);
			}
			set
			{
				if (TryParseScalar(value, out var parsed))
				{
					End = parsed;
				}
			}
		}

		public string StepView
		{
			get
			{
				return ScalarToView(Step);
			}
			set
			{
				if (TryParseScalar(value, out var parsed))
				{
					Step = (IsBoolean ? ((double)((parsed >= 0.5) ? 1 : 0)) : parsed);
				}
			}
		}

		private static bool TryParseBooleanLike(string text, out double value)
		{
			if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || text == "1")
			{
				value = 1.0;
				return true;
			}
			if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) || text == "0")
			{
				value = 0.0;
				return true;
			}
			value = 0.0;
			return false;
		}

		private static string ToDisplay(bool isBool, double value)
		{
			if (!isBool)
			{
				return value.ToString("F2", CultureInfo.InvariantCulture);
			}
			if (!(value >= 0.5))
			{
				return "False";
			}
			return "True";
		}

		private string EnumToDisplay(double value)
		{
			if (!IsEnum || EnumNames.Length == 0)
			{
				return value.ToString("F0", CultureInfo.InvariantCulture);
			}
			int num = (int)Math.Round(value, MidpointRounding.AwayFromZero);
			if (num < 0)
			{
				num = 0;
			}
			if (num >= EnumNames.Length)
			{
				num = EnumNames.Length - 1;
			}
			return EnumNames[num];
		}

		private string ScalarToView(double value)
		{
			if (IsBoolean)
			{
				return ToDisplay(isBool: true, value);
			}
			if (IsEnum)
			{
				return EnumToDisplay(value);
			}
			return value.ToString("F2", CultureInfo.InvariantCulture);
		}

		private bool TryParseScalar(string text, out double parsed)
		{
			text = (text ?? string.Empty).Trim();
			if (IsBoolean)
			{
				return TryParseBooleanLike(text, out parsed);
			}
			if (IsEnum)
			{
				for (int i = 0; i < EnumNames.Length; i++)
				{
					if (string.Equals(EnumNames[i], text, StringComparison.OrdinalIgnoreCase))
					{
						parsed = i;
						return true;
					}
				}
				if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
				{
					return true;
				}
				parsed = 0.0;
				return false;
			}
			return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed);
		}
	}

	public class OptimizationResult : BaseModel
	{
		private BacktestResultStatus _Status;

		private double _TotalProfitPt;

		private double _MaximumDrawdownPt;

		private int _TotalOrders;

		private double _AverageProfitPt;

		private double _ProfitToDrawdown;

		public int RunIndex { get; set; }

		public string Parameters { get; set; } = string.Empty;

		public BacktestResultStatus Status
		{
			get
			{
				return _Status;
			}
			set
			{
				if (_Status != value)
				{
					_Status = value;
					OnPropertyChanged("Status");
				}
			}
		}

		public double TotalProfitPt
		{
			get
			{
				return _TotalProfitPt;
			}
			set
			{
				if (_TotalProfitPt != value)
				{
					_TotalProfitPt = value;
					OnPropertyChanged("TotalProfitPt");
				}
			}
		}

		public double MaximumDrawdownPt
		{
			get
			{
				return _MaximumDrawdownPt;
			}
			set
			{
				if (_MaximumDrawdownPt != value)
				{
					_MaximumDrawdownPt = value;
					OnPropertyChanged("MaximumDrawdownPt");
				}
			}
		}

		public int TotalOrders
		{
			get
			{
				return _TotalOrders;
			}
			set
			{
				if (_TotalOrders != value)
				{
					_TotalOrders = value;
					OnPropertyChanged("TotalOrders");
				}
			}
		}

		public double AverageProfitPt
		{
			get
			{
				return _AverageProfitPt;
			}
			set
			{
				if (_AverageProfitPt != value)
				{
					_AverageProfitPt = value;
					OnPropertyChanged("AverageProfitPt");
				}
			}
		}

		public double ProfitToDrawdown
		{
			get
			{
				return _ProfitToDrawdown;
			}
			set
			{
				if (_ProfitToDrawdown != value)
				{
					_ProfitToDrawdown = value;
					OnPropertyChanged("ProfitToDrawdown");
				}
			}
		}

		public int CompletedSessions { get; set; }

		public Dictionary<string, double> ParameterValues { get; set; }
	}

	public class OptimizationPresetParameter
	{
		public string Scope { get; set; } = string.Empty;

		public string PropertyName { get; set; } = string.Empty;

		public bool Enabled { get; set; }

		public double Start { get; set; }

		public double End { get; set; }

		public double Step { get; set; }
	}

	public class OptimizationPreset
	{
		public string Version { get; set; } = "1.0";

		public string Algorithm { get; set; } = string.Empty;

		public bool OptimizationEnabled { get; set; }

		public string OptimizationMode { get; set; } = "GridSearch";

		public int MaxCombinations { get; set; } = 1000;

		public int MaxKeptOptimizationRuns { get; set; } = 100;

		public List<OptimizationPresetParameter> Parameters { get; set; } = new List<OptimizationPresetParameter>();
	}

	public class TopOptimizationSet
	{
		public int Rank { get; set; }

		public int RunIndex { get; set; }

		public string Parameters { get; set; } = string.Empty;

		public double SessionProfitPt { get; set; }

		public double MaximumDrawdownPt { get; set; }

		public int TotalOrders { get; set; }

		public double AverageProfitPt { get; set; }

		public double ProfitToDrawdown { get; set; }
	}

	public class TopOptimizationExport
	{
		public string Version { get; set; } = "1.0";

		public string Algorithm { get; set; } = string.Empty;

		public DateTime ExportedUtc { get; set; } = DateTime.UtcNow;

		public List<TopOptimizationSet> TopBySessionProfit { get; set; } = new List<TopOptimizationSet>();
	}

	private class BacktestRunItem
	{
		public SourceSessionModel Session { get; set; }

		public int OptimizationResultIndex { get; set; } = -1;

		public Dictionary<string, double> Parameters { get; set; }

		public string ParametersView { get; set; } = string.Empty;
	}

	public class SourceSessionModel
	{
		public string Name { get; set; }

		public DateTime Time { get; set; }

		public string ViewTime { get; set; }

		public TickPathParseResult[] Fast { get; set; } = Array.Empty<TickPathParseResult>();

		public TickPathParseResult[] Providers { get; set; } = Array.Empty<TickPathParseResult>();

		public TickPathParseResult[] Slow { get; set; } = Array.Empty<TickPathParseResult>();

		public SourceSessionModel()
		{
		}

		public SourceSessionModel(int fastCount, int providersCount, int slowCount)
		{
			Fast = new TickPathParseResult[fastCount];
			Providers = new TickPathParseResult[providersCount];
			Slow = new TickPathParseResult[slowCount];
		}

		public bool Valid()
		{
			for (int i = 0; i < Fast.Length; i++)
			{
				if (Fast[i] == null)
				{
					return false;
				}
			}
			for (int j = 0; j < Providers.Length; j++)
			{
				if (Providers[j] == null)
				{
					return false;
				}
			}
			for (int k = 0; k < Slow.Length; k++)
			{
				if (Slow[k] == null)
				{
					return false;
				}
			}
			return true;
		}
	}

	public class TickPathParseResult
	{
		public string FullPath { get; set; } = string.Empty;

		public string Name { get; set; } = string.Empty;

		public DateTime Time { get; set; } = DateTime.MinValue;

		public int ConnectorNo { get; set; } = -1;

		public string Provider { get; set; } = string.Empty;

		public string Symbol { get; set; } = string.Empty;

		public bool Valid { get; set; }

		public string ViewName { get; set; }

		public TickPathParseResult(string path_)
		{
			FullPath = path_;
			if (!File.Exists(path_))
			{
				return;
			}
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(FullPath);
			if (fileNameWithoutExtension == null)
			{
				return;
			}
			int num = fileNameWithoutExtension.IndexOf('_');
			if (num < 0)
			{
				return;
			}
			Name = fileNameWithoutExtension.Substring(0, num);
			if (!DateTime.TryParseExact(Name, "yyyyMMddTHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
			{
				return;
			}
			Time = result;
			num++;
			int num2 = fileNameWithoutExtension.IndexOf("____", num);
			if (num2 < 0)
			{
				return;
			}
			int num3 = num;
			if (!int.TryParse(fileNameWithoutExtension.Substring(num3, num2 - num3), out var result2))
			{
				return;
			}
			ConnectorNo = result2;
			num2 += 4;
			num = fileNameWithoutExtension.IndexOf("____", num2);
			if (num >= 0)
			{
				num3 = num2;
				Provider = fileNameWithoutExtension.Substring(num3, num - num3);
				num += 4;
				num2 = fileNameWithoutExtension.IndexOf(".v1");
				if (num2 >= 0)
				{
					num3 = num;
					Symbol = fileNameWithoutExtension.Substring(num3, num2 - num3);
					ViewName = Provider + " " + Symbol;
					Valid = true;
				}
			}
		}
	}

	public enum BacktestResultStatus
	{
		Pending,
		Running,
		Finished,
		Failed,
		NoTrades
	}

	public class BacktestResult : BaseModel
	{
		private BacktestResultStatus _Status;

		private double _SessionProfitPt;

		private double _MaximumDrawdownPt;

		private double _AverageProfitPt;

		private int _OrdersCount;

		public SourceSessionModel Session { get; set; }

		public BacktestResultStatus Status
		{
			get
			{
				return _Status;
			}
			set
			{
				if (_Status != value)
				{
					_Status = value;
					OnPropertyChanged("Status");
				}
			}
		}

		public double SessionProfitPt
		{
			get
			{
				return _SessionProfitPt;
			}
			set
			{
				if (_SessionProfitPt != value)
				{
					_SessionProfitPt = value;
					OnPropertyChanged("SessionProfitPt");
				}
			}
		}

		public double MaximumDrawdownPt
		{
			get
			{
				return _MaximumDrawdownPt;
			}
			set
			{
				if (_MaximumDrawdownPt != value)
				{
					_MaximumDrawdownPt = value;
					OnPropertyChanged("MaximumDrawdownPt");
				}
			}
		}

		public double AverageProfitPt
		{
			get
			{
				return _AverageProfitPt;
			}
			set
			{
				if (_AverageProfitPt != value)
				{
					_AverageProfitPt = value;
					OnPropertyChanged("AverageProfitPt");
				}
			}
		}

		public int OrdersCount
		{
			get
			{
				return _OrdersCount;
			}
			set
			{
				if (_OrdersCount != value)
				{
					_OrdersCount = value;
					OnPropertyChanged("OrdersCount");
				}
			}
		}
	}

	private const int DefaultMaxCombinations = 1000;

	private const int DefaultMaxKeptOptimizationRuns = 100;

	private TabModel model;

	private string fastTitle = "Fast";

	private string slowTitle = "Slow";

	private string providerTitle = "Signal";

	private readonly List<SourceSessionModel> sources = new List<SourceSessionModel>();

	private readonly Dictionary<string, string> scopeLabels = new Dictionary<string, string>
	{
		{ "Model", "Model" },
		{ "Algo", "Algo" },
		{ "Open", "Open" },
		{ "Close", "Close" },
		{ "AlgoControl", "AlgoControl" }
	};

	private readonly List<BacktestRunItem> runQueue = new List<BacktestRunItem>();

	private readonly Dictionary<int, int> optimizationProgress = new Dictionary<int, int>();

	private readonly ObservableCollection<OptimizationResult> optimizationResults = new ObservableCollection<OptimizationResult>();

	private readonly Dictionary<int, OptimizationResult> optimizationResultByIndex = new Dictionary<int, OptimizationResult>();

	private readonly Dictionary<string, OptimizationParameter> parameterByKey = new Dictionary<string, OptimizationParameter>();

	private readonly Dictionary<int, List<string>> optimizationTracePathsByIndex = new Dictionary<int, List<string>>();

	private readonly List<OptimizationResult> optimizationTerminalHistory = new List<OptimizationResult>();

	private int totalOptimizationCombinations;

	private int optimizationCombinationsCompleted;

	private readonly Dictionary<int, string> singleTraceByIndex = new Dictionary<int, string>();

	private BacktestRunItem currentRunItem;

	private int nextRunQueueIndex;

	private TradeVisualizer activeVisual;

	private bool oldSaveTrace;

	private bool oldUseSaveTrace;

	private bool traceModeOverridden;

	private readonly ICollectionView optimizationParametersView;

	private string _SelectedOptimizationMode = "GridSearch";

	private bool _OptimizationEnabled;

	private int _MaxCombinations = 1000;

	private int _MaxKeptOptimizationRuns = 100;

	private int _GeneratedCombinationsCount;

	private string _OptimizationStatus = "Optimization is disabled";

	private string _OptimizationProgressLabel = string.Empty;

	private string _CurrentRunLabel = "Run: -";

	private double _totalProfit;

	private double _maxDrawdown;

	private int _totalOrders;

	private double _averageProfit;

	private readonly List<BacktestResult> results = new List<BacktestResult>();

	private ITradeTabEventsReceiver eventsReceiver;

	public ObservableCollection<OptimizationParameter> OptimizationParameters { get; } = new ObservableCollection<OptimizationParameter>();

	public ICollectionView OptimizationParametersView => optimizationParametersView;

	public ObservableCollection<string> OptimizationModes { get; } = new ObservableCollection<string> { "GridSearch", "OneByOne" };

	public string SelectedOptimizationMode
	{
		get
		{
			return _SelectedOptimizationMode;
		}
		set
		{
			if (_SelectedOptimizationMode != value)
			{
				_SelectedOptimizationMode = value;
				OnPropertyChanged("SelectedOptimizationMode");
			}
		}
	}

	public bool OptimizationEnabled
	{
		get
		{
			return _OptimizationEnabled;
		}
		set
		{
			if (_OptimizationEnabled != value)
			{
				_OptimizationEnabled = value;
				OnPropertyChanged("OptimizationEnabled");
				OnPropertyChanged("SingleResultsVisible");
				OnPropertyChanged("OptimizationResultsVisible");
			}
		}
	}

	public int MaxCombinations
	{
		get
		{
			return _MaxCombinations;
		}
		set
		{
			if (_MaxCombinations != value)
			{
				_MaxCombinations = ((value < 1) ? 1 : value);
				OnPropertyChanged("MaxCombinations");
			}
		}
	}

	public int MaxKeptOptimizationRuns
	{
		get
		{
			return _MaxKeptOptimizationRuns;
		}
		set
		{
			if (_MaxKeptOptimizationRuns != value)
			{
				_MaxKeptOptimizationRuns = ((value < 1) ? 1 : value);
				OnPropertyChanged("MaxKeptOptimizationRuns");
			}
		}
	}

	public int GeneratedCombinationsCount
	{
		get
		{
			return _GeneratedCombinationsCount;
		}
		set
		{
			if (_GeneratedCombinationsCount != value)
			{
				_GeneratedCombinationsCount = value;
				OnPropertyChanged("GeneratedCombinationsCount");
			}
		}
	}

	public string OptimizationStatus
	{
		get
		{
			return _OptimizationStatus;
		}
		set
		{
			if (_OptimizationStatus != value)
			{
				_OptimizationStatus = value;
				OnPropertyChanged("OptimizationStatus");
			}
		}
	}

	public string OptimizationProgressLabel
	{
		get
		{
			return _OptimizationProgressLabel;
		}
		set
		{
			if (_OptimizationProgressLabel != value)
			{
				_OptimizationProgressLabel = value;
				OnPropertyChanged("OptimizationProgressLabel");
			}
		}
	}

	public string CurrentRunLabel
	{
		get
		{
			return _CurrentRunLabel;
		}
		set
		{
			if (_CurrentRunLabel != value)
			{
				_CurrentRunLabel = value;
				OnPropertyChanged("CurrentRunLabel");
			}
		}
	}

	public Visibility SingleResultsVisible
	{
		get
		{
			if (!OptimizationEnabled)
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public Visibility OptimizationResultsVisible
	{
		get
		{
			if (!OptimizationEnabled)
			{
				return Visibility.Collapsed;
			}
			return Visibility.Visible;
		}
	}

	public bool CanExportOptimizationResults
	{
		get
		{
			if (optimizationResults.Count <= 0)
			{
				return optimizationTerminalHistory.Count > 0;
			}
			return true;
		}
	}

	public double TotalProfit
	{
		get
		{
			return _totalProfit;
		}
		set
		{
			if (_totalProfit != value)
			{
				_totalProfit = value;
				OnPropertyChanged("TotalProfit");
			}
		}
	}

	public double MaxDrawdown
	{
		get
		{
			return _maxDrawdown;
		}
		set
		{
			if (_maxDrawdown != value)
			{
				_maxDrawdown = value;
				OnPropertyChanged("MaxDrawdown");
			}
		}
	}

	public int TotalOrders
	{
		get
		{
			return _totalOrders;
		}
		set
		{
			if (_totalOrders != value)
			{
				_totalOrders = value;
				OnPropertyChanged("TotalOrders");
			}
		}
	}

	public double AverageProfit
	{
		get
		{
			return _averageProfit;
		}
		set
		{
			if (_averageProfit != value)
			{
				_averageProfit = value;
				OnPropertyChanged("AverageProfit");
			}
		}
	}

	public event PropertyChangedEventHandler PropertyChanged;

	protected void OnPropertyChanged(string propertyName)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	public BacktestMulti()
	{
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		DataContext = this;
		InitializeComponent();
		optimizationParametersView = CollectionViewSource.GetDefaultView(OptimizationParameters);
		optimizationParametersView.GroupDescriptions.Add((GroupDescription)(object)new PropertyGroupDescription("BlockTitle"));
		if (optimizationParametersView is ListCollectionView listCollectionView)
		{
			((Collection<SortDescription>)(object)listCollectionView.SortDescriptions).Add(new SortDescription("BlockOrder", ListSortDirection.Ascending));
			((Collection<SortDescription>)(object)listCollectionView.SortDescriptions).Add(new SortDescription("PropertyName", ListSortDirection.Ascending));
		}
	}

	private static (string blockTitle, int blockOrder) ClassifyOptimizationParameterBlock(string propertyPath)
	{
		if (string.IsNullOrEmpty(propertyPath) || propertyPath.IndexOf('.') < 0)
		{
			return (blockTitle: "Root", blockOrder: 10);
		}
		if (propertyPath.StartsWith("Volatility.PriceChannel.", StringComparison.Ordinal))
		{
			return (blockTitle: "Volatility / PriceChannel", blockOrder: 236);
		}
		if (propertyPath.StartsWith("Volatility.Averaging.", StringComparison.Ordinal))
		{
			return (blockTitle: "Volatility / Averaging", blockOrder: 237);
		}
		string text = propertyPath[..propertyPath.IndexOf('.')];
		return text switch
		{
			"AbuseControl" => (blockTitle: "AbuseControl", blockOrder: 20), 
			"QuotesControl" => (blockTitle: "QuotesControl", blockOrder: 30), 
			"SessionControl" => (blockTitle: "SessionControl", blockOrder: 40), 
			"HiddenToxicControl" => (blockTitle: "HiddenToxicControl", blockOrder: 50), 
			"Volume1" => (blockTitle: "Volume1", blockOrder: 110), 
			"Volume2" => (blockTitle: "Volume2", blockOrder: 150), 
			"Shifter2" => (blockTitle: "Shifter2", blockOrder: 225), 
			"Shifter" => (blockTitle: "Shifter", blockOrder: 220), 
			"Deviation" => (blockTitle: "Deviation", blockOrder: 230), 
			"Momentum" => (blockTitle: "Momentum", blockOrder: 235), 
			"Volatility" => (blockTitle: "Volatility", blockOrder: 234), 
			"SpreadAveraging" => (blockTitle: "SpreadAveraging", blockOrder: 240), 
			"FastSpreadControl" => (blockTitle: "FastSpreadControl", blockOrder: 270), 
			"SlowSpreadControl2" => (blockTitle: "SlowSpreadControl2", blockOrder: 285), 
			"SlowSpreadControl" => (blockTitle: "SlowSpreadControl", blockOrder: 280), 
			"GapAveraging" => (blockTitle: "GapAveraging", blockOrder: 300), 
			"GapRules2" => (blockTitle: "GapRules2", blockOrder: 350), 
			"GapRules" => (blockTitle: "GapRules", blockOrder: 340), 
			"ExitRules2" => (blockTitle: "ExitRules2", blockOrder: 445), 
			"ExitRules" => (blockTitle: "ExitRules", blockOrder: 440), 
			"Options" => (blockTitle: "Options", blockOrder: 610), 
			_ => (blockTitle: text, blockOrder: 9000), 
		};
	}

	public void InitializeTab(TabModel model)
	{
		this.model = model;
		RefreshSources();
		LoadOptimizationParametersFromModel();
	}

	private void RefreshButton_Click(object sender, RoutedEventArgs e)
	{
		RefreshSources();
	}

	private static TickPathParseResult[] ParseProviders(IEnumerable<ProviderModel> providers, ref bool valid)
	{
		List<TickPathParseResult> list = new List<TickPathParseResult>();
		foreach (ProviderModel provider in providers)
		{
			list.Add(new TickPathParseResult(provider.TicksPath));
		}
		foreach (TickPathParseResult item in list)
		{
			if (!item.Valid)
			{
				valid = false;
			}
		}
		return list.ToArray();
	}

	private static void TryFillSession(TickPathParseResult[] etallon, TickPathParseResult[] session, TickPathParseResult cur)
	{
		int num = -1;
		for (int i = 0; i < etallon.Length; i++)
		{
			if (etallon[i].ConnectorNo == cur.ConnectorNo)
			{
				num = i;
				break;
			}
		}
		if (num >= 0 && num < session.Length)
		{
			session[num] = cur;
		}
	}

	private static string[] CreateColumns(int count, string prefix)
	{
		string[] array = new string[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = $"{prefix}{i + 1}";
		}
		return array;
	}

	private void RefreshSources()
	{
		sources.Clear();
		dgSources.ItemsSource = null;
		dgSources.Columns.Clear();
		ProviderModel providerModel = model.FastProviders.FirstOrDefault();
		if (providerModel == null)
		{
			providerModel = model.Providers.FirstOrDefault();
		}
		if (providerModel == null)
		{
			providerModel = model.SlowProviders.FirstOrDefault();
		}
		if (providerModel != null)
		{
			string directoryName = Path.GetDirectoryName(providerModel.TicksPath);
			if (directoryName != null)
			{
				bool valid = true;
				TickPathParseResult[] array = ParseProviders(model.FastProviders, ref valid);
				TickPathParseResult[] array2 = ParseProviders(model.Providers, ref valid);
				TickPathParseResult[] array3 = ParseProviders(model.SlowProviders, ref valid);
				if (valid)
				{
					string[] array4 = CreateColumns(array.Length, fastTitle);
					string[] array5 = CreateColumns(array2.Length, providerTitle);
					string[] array6 = CreateColumns(array3.Length, slowTitle);
					Dictionary<string, SourceSessionModel> dictionary = new Dictionary<string, SourceSessionModel>();
					string[] files = Directory.GetFiles(directoryName, "*.ticks");
					for (int i = 0; i < files.Length; i++)
					{
						TickPathParseResult tickPathParseResult = new TickPathParseResult(files[i]);
						if (tickPathParseResult.Valid)
						{
							if (!dictionary.TryGetValue(tickPathParseResult.Name, out var value))
							{
								value = new SourceSessionModel(array.Length, array2.Length, array3.Length);
								value.Name = tickPathParseResult.Name;
								value.Time = tickPathParseResult.Time;
								value.ViewTime = tickPathParseResult.Time.ToString("yyyy.MM.dd HH:mm:ss");
								dictionary[tickPathParseResult.Name] = value;
							}
							TryFillSession(array, value.Fast, tickPathParseResult);
							TryFillSession(array2, value.Providers, tickPathParseResult);
							TryFillSession(array3, value.Slow, tickPathParseResult);
						}
					}
					foreach (SourceSessionModel value2 in dictionary.Values)
					{
						if (value2.Valid())
						{
							sources.Add(value2);
						}
					}
					if (sources.Count > 0)
					{
						sources.Sort((SourceSessionModel x, SourceSessionModel y) => x.Time.CompareTo(y.Time));
						SolidColorBrush foreground = new SolidColorBrush(Color.FromRgb(0, 109, 197));
						dgSources.Columns.Add(new DataGridTextColumn
						{
							Header = "Time",
							Binding = new Binding("ViewTime"),
							Foreground = foreground
						});
						for (int num = 0; num < array4.Length; num++)
						{
							dgSources.Columns.Add(new DataGridTextColumn
							{
								Header = array4[num],
								Binding = new Binding($"Fast[{num}].ViewName"),
								Foreground = foreground
							});
						}
						for (int num2 = 0; num2 < array5.Length; num2++)
						{
							dgSources.Columns.Add(new DataGridTextColumn
							{
								Header = array5[num2],
								Binding = new Binding($"Providers[{num2}].ViewName"),
								Foreground = foreground
							});
						}
						for (int num3 = 0; num3 < array6.Length; num3++)
						{
							dgSources.Columns.Add(new DataGridTextColumn
							{
								Header = array6[num3],
								Binding = new Binding($"Slow[{num3}].ViewName"),
								Foreground = foreground
							});
						}
					}
				}
			}
		}
		dgSources.ItemsSource = sources;
	}

	private object ResolveScopeObject(string scope)
	{
		return ResolveScopeObjectForModel(model, scope);
	}

	private static object ResolveScopeObjectForModel(TabModel tm, string scope)
	{
		if (tm == null)
		{
			return null;
		}
		return scope switch
		{
			"Model" => tm, 
			"Algo" => GetCurrentAlgoModelObjectForModel(tm), 
			"Open" => tm.Open, 
			"Close" => tm.Close, 
			"AlgoControl" => tm.AlgoControl, 
			_ => null, 
		};
	}

	private object GetCurrentAlgoModelObject()
	{
		return GetCurrentAlgoModelObjectForModel(model);
	}

	private static object GetCurrentAlgoModelObjectForModel(TabModel tm)
	{
		if (tm == null)
		{
			return null;
		}
		if (Enum.TryParse<TradeAlgorithms>(tm.Algo, out var result))
		{
			return result switch
			{
				TradeAlgorithms.Latency => (object)tm.AlgoLatency, 
				TradeAlgorithms.OneLeg => tm.AlgoOneLegMulti, 
				TradeAlgorithms.OneLegMulti => tm.AlgoOneLegMulti, 
				TradeAlgorithms.OneLegHidden => tm.AlgoOneLegHidden, 
				TradeAlgorithms.TwoLegStandard => tm.AlgoTwoLegStandard, 
				TradeAlgorithms.TwoLegLock => tm.AlgoTwoLegStandard, 
				TradeAlgorithms.TwoLegSimpleHedge => tm.AlgoTwoLegStandard, 
				TradeAlgorithms.MultiLeg => tm.AlgoTwoLegStandard, 
				_ => tm.AlgoTwoLegStandard, 
			};
		}
		return tm.AlgoTwoLegStandard;
	}

	private static bool IsNumericPropertyType(Type t)
	{
		t = Nullable.GetUnderlyingType(t) ?? t;
		if (!(t == typeof(int)) && !(t == typeof(long)) && !(t == typeof(short)) && !(t == typeof(uint)) && !(t == typeof(ulong)) && !(t == typeof(ushort)) && !(t == typeof(float)) && !(t == typeof(double)) && !(t == typeof(decimal)) && !(t == typeof(byte)))
		{
			return t == typeof(sbyte);
		}
		return true;
	}

	private static bool IsBoolPropertyType(Type t)
	{
		t = Nullable.GetUnderlyingType(t) ?? t;
		return t == typeof(bool);
	}

	private static bool IsOptimizablePrimitiveType(Type t)
	{
		t = Nullable.GetUnderlyingType(t) ?? t;
		if (!IsNumericPropertyType(t) && !IsBoolPropertyType(t))
		{
			return t.IsEnum;
		}
		return true;
	}

	private static bool TryConvertToDouble(object value, out double result)
	{
		try
		{
			if (value is bool flag)
			{
				result = (flag ? 1.0 : 0.0);
				return true;
			}
			if (value is Enum value2)
			{
				result = Convert.ToDouble(value2, CultureInfo.InvariantCulture);
				return true;
			}
			result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
			return true;
		}
		catch
		{
			result = 0.0;
			return false;
		}
	}

	private static object ConvertDoubleToPropertyType(double value, Type propertyType)
	{
		Type type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
		if (type == typeof(bool))
		{
			return value >= 0.5;
		}
		if (type.IsEnum)
		{
			Array values = Enum.GetValues(type);
			int num = (int)Math.Round(value, MidpointRounding.AwayFromZero);
			if (num < 0)
			{
				num = 0;
			}
			if (num >= values.Length)
			{
				num = values.Length - 1;
			}
			return values.GetValue(num);
		}
		if (type == typeof(double))
		{
			return value;
		}
		if (type == typeof(float))
		{
			return (float)value;
		}
		if (type == typeof(decimal))
		{
			return (decimal)value;
		}
		if (type == typeof(int))
		{
			return (int)Math.Round(value, MidpointRounding.AwayFromZero);
		}
		if (type == typeof(long))
		{
			return (long)Math.Round(value, MidpointRounding.AwayFromZero);
		}
		if (type == typeof(short))
		{
			return (short)Math.Round(value, MidpointRounding.AwayFromZero);
		}
		if (type == typeof(uint))
		{
			return (uint)Math.Max(0.0, Math.Round(value, MidpointRounding.AwayFromZero));
		}
		if (type == typeof(ulong))
		{
			return (ulong)Math.Max(0.0, Math.Round(value, MidpointRounding.AwayFromZero));
		}
		if (type == typeof(ushort))
		{
			return (ushort)Math.Max(0.0, Math.Round(value, MidpointRounding.AwayFromZero));
		}
		if (type == typeof(byte))
		{
			return (byte)Math.Max(0.0, Math.Round(value, MidpointRounding.AwayFromZero));
		}
		if (type == typeof(sbyte))
		{
			return (sbyte)Math.Round(value, MidpointRounding.AwayFromZero);
		}
		throw new InvalidCastException("Unsupported parameter type: " + type.Name);
	}

	private static double BuildDefaultStep(double value)
	{
		double num = Math.Abs(value);
		if (num >= 1000.0)
		{
			return 10.0;
		}
		if (num >= 100.0)
		{
			return 1.0;
		}
		if (num >= 10.0)
		{
			return 0.5;
		}
		if (num >= 1.0)
		{
			return 0.1;
		}
		if (num >= 0.1)
		{
			return 0.01;
		}
		return 0.001;
	}

	private static bool IsPropertyBrowsable(MemberInfo member)
	{
		return member.GetCustomAttribute<BrowsableAttribute>()?.Browsable ?? true;
	}

	private static bool HasXmlIgnore(MemberInfo member)
	{
		return member.GetCustomAttribute<XmlIgnoreAttribute>() != null;
	}

	private static bool IsScalarOptimizationType(Type t)
	{
		t = Nullable.GetUnderlyingType(t) ?? t;
		return IsOptimizablePrimitiveType(t);
	}

	private static bool IsComplexObjectType(Type t)
	{
		t = Nullable.GetUnderlyingType(t) ?? t;
		if (t.IsClass && t != typeof(string))
		{
			return !typeof(IList).IsAssignableFrom(t);
		}
		return false;
	}

	private static bool IsVisibleByVisibilityMethod(object source, PropertyInfo property)
	{
		string name = property.Name + "Visibility";
		MethodInfo method = source.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
		if (method == null)
		{
			return true;
		}
		if (method.ReturnType != typeof(bool))
		{
			return true;
		}
		try
		{
			return (bool)method.Invoke(source, null);
		}
		catch
		{
			return true;
		}
	}

	private void SyncOrAddParameter(string scope, string propertyPath, PropertyInfo property, object source)
	{
		if (property == null || source == null || !property.CanRead || !property.CanWrite || !IsOptimizablePrimitiveType(property.PropertyType) || !IsPropertyBrowsable(property) || HasXmlIgnore(property) || !TryConvertToDouble(property.GetValue(source), out var result))
		{
			return;
		}
		Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
		bool flag = IsBoolPropertyType(property.PropertyType);
		bool isEnum = type.IsEnum;
		string[] array = (isEnum ? Enum.GetNames(type) : Array.Empty<string>());
		double num = (isEnum ? Math.Max(0, array.Length - 1) : 0);
		string key = scope + "|" + propertyPath;
		if (parameterByKey.TryGetValue(key, out var value))
		{
			value.CurrentValue = result;
			if (!value.Enabled)
			{
				value.Start = result;
				value.End = result;
				value.Step = BuildDefaultStep(result);
			}
			return;
		}
		(string blockTitle, int blockOrder) tuple = ClassifyOptimizationParameterBlock(propertyPath);
		string item = tuple.blockTitle;
		int item2 = tuple.blockOrder;
		OptimizationParameter optimizationParameter = new OptimizationParameter
		{
			Scope = scope,
			PropertyName = propertyPath,
			BlockTitle = item,
			BlockOrder = item2,
			IsBoolean = flag,
			IsEnum = isEnum,
			EnumNames = array,
			CurrentValue = result,
			Start = (flag ? 0.0 : (isEnum ? 0.0 : result)),
			End = (flag ? 1.0 : (isEnum ? num : result)),
			Step = ((flag | isEnum) ? 1.0 : BuildDefaultStep(result)),
			Enabled = false
		};
		OptimizationParameters.Add(optimizationParameter);
		parameterByKey[key] = optimizationParameter;
	}

	private void CollectOptimizationParametersRecursive(string scope, object source, string pathPrefix, int depth)
	{
		if (source == null || depth > 8)
		{
			return;
		}
		PropertyInfo[] properties = source.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
		foreach (PropertyInfo propertyInfo in properties)
		{
			if (propertyInfo.CanRead && propertyInfo.CanWrite && IsPropertyBrowsable(propertyInfo) && !HasXmlIgnore(propertyInfo))
			{
				Type t = Nullable.GetUnderlyingType(propertyInfo.PropertyType) ?? propertyInfo.PropertyType;
				string text = (string.IsNullOrEmpty(pathPrefix) ? propertyInfo.Name : (pathPrefix + "." + propertyInfo.Name));
				object obj = null;
				try
				{
					obj = propertyInfo.GetValue(source);
				}
				catch
				{
				}
				if (IsScalarOptimizationType(t))
				{
					SyncOrAddParameter(scope, text, propertyInfo, source);
				}
				else if (IsComplexObjectType(t) && obj != null)
				{
					CollectOptimizationParametersRecursive(scope, obj, text, depth + 1);
				}
			}
		}
	}

	private void LoadOptimizationParametersFromModel()
	{
		if (model != null)
		{
			parameterByKey.Clear();
			OptimizationParameters.Clear();
			object currentAlgoModelObject = GetCurrentAlgoModelObject();
			if (currentAlgoModelObject != null)
			{
				CollectOptimizationParametersRecursive("Algo", currentAlgoModelObject, string.Empty, 0);
			}
			OptimizationStatus = $"Loaded {OptimizationParameters.Count} numeric settings";
		}
	}

	private List<double> BuildParameterValues(OptimizationParameter p)
	{
		if (!p.Enabled)
		{
			return new List<double>();
		}
		if (Math.Abs(p.Step) <= double.Epsilon)
		{
			throw new InvalidOperationException("Step must be non-zero for " + p.Name);
		}
		List<double> list = new List<double>();
		double num = Math.Abs(p.Step);
		if (p.Start <= p.End)
		{
			for (double num2 = p.Start; num2 <= p.End + num * 0.0001; num2 += num)
			{
				list.Add(num2);
				if (list.Count > MaxCombinations * 2)
				{
					break;
				}
			}
		}
		else
		{
			for (double num3 = p.Start; num3 >= p.End - num * 0.0001; num3 -= num)
			{
				list.Add(num3);
				if (list.Count > MaxCombinations * 2)
				{
					break;
				}
			}
		}
		return list;
	}

	private Dictionary<string, double> BuildCurrentParameterSet()
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>();
		foreach (OptimizationParameter optimizationParameter in OptimizationParameters)
		{
			dictionary[optimizationParameter.Key] = optimizationParameter.CurrentValue;
		}
		return dictionary;
	}

	private List<Dictionary<string, double>> GenerateOptimizationCombinationsInternal()
	{
		List<OptimizationParameter> list = OptimizationParameters.Where((OptimizationParameter x) => x.Enabled).ToList();
		if (list.Count == 0)
		{
			throw new InvalidOperationException("Enable at least one optimization parameter.");
		}
		Dictionary<string, List<double>> valuesMap = new Dictionary<string, List<double>>();
		foreach (OptimizationParameter item2 in list)
		{
			List<double> list2 = BuildParameterValues(item2);
			if (list2.Count == 0)
			{
				throw new InvalidOperationException("No values generated for " + item2.Name);
			}
			valuesMap[item2.Key] = list2;
		}
		int maxCount = Math.Max(1, MaxCombinations);
		List<Dictionary<string, double>> combinations = new List<Dictionary<string, double>>();
		Dictionary<string, double> dictionary = BuildCurrentParameterSet();
		if (SelectedOptimizationMode == "OneByOne")
		{
			combinations.Add(new Dictionary<string, double>(dictionary));
			foreach (OptimizationParameter item3 in list)
			{
				foreach (double item4 in valuesMap[item3.Key])
				{
					Dictionary<string, double> item = new Dictionary<string, double>(dictionary) { [item3.Key] = item4 };
					combinations.Add(item);
					if (combinations.Count >= maxCount)
					{
						return combinations;
					}
				}
			}
			return combinations;
		}
		string[] keys = list.Select((OptimizationParameter x) => x.Key).ToArray();
		BuildRecursive(0, new Dictionary<string, double>(dictionary));
		return combinations;
		void BuildRecursive(int level, Dictionary<string, double> dictionary2)
		{
			if (combinations.Count < maxCount)
			{
				if (level < keys.Length)
				{
					string key2 = keys[level];
					{
						foreach (double item5 in valuesMap[key2])
						{
							dictionary2[key2] = item5;
							BuildRecursive(level + 1, dictionary2);
							if (combinations.Count >= maxCount)
							{
								break;
							}
						}
						return;
					}
				}
				combinations.Add(new Dictionary<string, double>(dictionary2));
			}
		}
	}

	private string BuildParametersView(Dictionary<string, double> values)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (OptimizationParameter item in OptimizationParameters.Where((OptimizationParameter x) => x.Enabled))
		{
			if (values.TryGetValue(item.Key, out var value))
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append("; ");
				}
				string value2 = (scopeLabels.TryGetValue(item.Scope, out var value3) ? value3 : item.Scope);
				stringBuilder.Append(value2).Append('.').Append(item.PropertyName)
					.Append('=')
					.Append(value.ToString("G6", CultureInfo.InvariantCulture));
			}
		}
		return stringBuilder.ToString();
	}

	private bool TryApplyOptimizationParameters(Dictionary<string, double> values, out string error)
	{
		return TryApplyOptimizationParametersToModel(model, values, out error);
	}

	private static bool TryApplyOptimizationParametersToModel(TabModel tm, Dictionary<string, double> values, out string error)
	{
		foreach (KeyValuePair<string, double> value in values)
		{
			string[] array = value.Key.Split('|');
			if (array.Length != 2)
			{
				continue;
			}
			string text = array[0];
			string text2 = array[1];
			object obj = ResolveScopeObjectForModel(tm, text);
			if (obj == null)
			{
				error = "Cannot resolve scope '" + text + "'";
				return false;
			}
			string[] array2 = text2.Split('.');
			object obj2 = obj;
			PropertyInfo propertyInfo = null;
			for (int i = 0; i < array2.Length; i++)
			{
				string text3 = array2[i];
				propertyInfo = obj2.GetType().GetProperty(text3, BindingFlags.Instance | BindingFlags.Public);
				if (propertyInfo == null)
				{
					error = $"Property '{text}.{text2}' not found";
					return false;
				}
				if (i < array2.Length - 1)
				{
					obj2 = propertyInfo.GetValue(obj2);
					if (obj2 == null)
					{
						error = $"Property path '{text}.{text2}' has null segment '{text3}'";
						return false;
					}
				}
			}
			if (propertyInfo == null || !propertyInfo.CanWrite)
			{
				error = $"Property '{text}.{text2}' is not writable";
				return false;
			}
			try
			{
				propertyInfo.SetValue(obj2, ConvertDoubleToPropertyType(value.Value, propertyInfo.PropertyType));
			}
			catch (Exception ex)
			{
				error = $"Failed to apply '{text}.{text2}': {ex.Message}";
				return false;
			}
		}
		error = string.Empty;
		return true;
	}

	private static OptimizationResult CloneOptimizationTerminalSnapshot(OptimizationResult o)
	{
		return new OptimizationResult
		{
			RunIndex = o.RunIndex,
			Parameters = (o.Parameters ?? string.Empty),
			Status = o.Status,
			TotalProfitPt = o.TotalProfitPt,
			MaximumDrawdownPt = o.MaximumDrawdownPt,
			TotalOrders = o.TotalOrders,
			AverageProfitPt = o.AverageProfitPt,
			ProfitToDrawdown = o.ProfitToDrawdown,
			CompletedSessions = o.CompletedSessions,
			ParameterValues = ((o.ParameterValues != null) ? new Dictionary<string, double>(o.ParameterValues) : null)
		};
	}

	private static void AppendOptimizationCsvRow(StringBuilder sb, OptimizationResult r, string csvSection)
	{
		sb.Append(csvSection).Append(',').Append(r.RunIndex)
			.Append(',')
			.Append(r.Status)
			.Append(',')
			.Append('"')
			.Append((r.Parameters ?? string.Empty).Replace("\"", "\"\""))
			.Append('"')
			.Append(',')
			.Append(r.TotalProfitPt.ToString("G17", CultureInfo.InvariantCulture))
			.Append(',')
			.Append(r.MaximumDrawdownPt.ToString("G17", CultureInfo.InvariantCulture))
			.Append(',')
			.Append(r.TotalOrders)
			.Append(',')
			.Append(r.AverageProfitPt.ToString("G17", CultureInfo.InvariantCulture))
			.Append(',')
			.Append(r.ProfitToDrawdown.ToString("G17", CultureInfo.InvariantCulture))
			.AppendLine();
	}

	private void UpdateOptimizationSummary()
	{
		List<OptimizationResult> list = optimizationResults.Where((OptimizationResult x) => x.Status == BacktestResultStatus.Finished).ToList();
		if (list.Count == 0)
		{
			TotalProfit = 0.0;
			MaxDrawdown = 0.0;
			TotalOrders = 0;
			AverageProfit = 0.0;
			return;
		}
		OptimizationResult optimizationResult = (from x in list
			orderby x.TotalProfitPt descending, x.ProfitToDrawdown descending
			select x).First();
		TotalProfit = optimizationResult.TotalProfitPt;
		MaxDrawdown = optimizationResult.MaximumDrawdownPt;
		TotalOrders = optimizationResult.TotalOrders;
		AverageProfit = optimizationResult.AverageProfitPt;
	}

	private void UpdateOptimizationProgressLabel()
	{
		if (totalOptimizationCombinations <= 0)
		{
			OptimizationProgressLabel = string.Empty;
			return;
		}
		OptimizationProgressLabel = $"Completed: {optimizationCombinationsCompleted} / {totalOptimizationCombinations}";
	}

	private static void TryDeleteTraceArtifactGroup(string traceFilePath)
	{
		if (string.IsNullOrWhiteSpace(traceFilePath))
		{
			return;
		}
		try
		{
			string directoryName = Path.GetDirectoryName(traceFilePath);
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(traceFilePath);
			if (string.IsNullOrEmpty(directoryName) || string.IsNullOrEmpty(fileNameWithoutExtension))
			{
				return;
			}
			string path = Path.Combine(directoryName, fileNameWithoutExtension + ".trace");
			string path2 = Path.Combine(directoryName, fileNameWithoutExtension + ".xml");
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			if (File.Exists(path2))
			{
				File.Delete(path2);
			}
			string[] files = Directory.GetFiles(directoryName, fileNameWithoutExtension + "_*.ticks");
			foreach (string path3 in files)
			{
				try
				{
					File.Delete(path3);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private void AppendOptimizationTracePath(int optimizationIndex, string tracePath)
	{
		if (!string.IsNullOrEmpty(tracePath))
		{
			if (!optimizationTracePathsByIndex.TryGetValue(optimizationIndex, out var value))
			{
				value = new List<string>();
				optimizationTracePathsByIndex[optimizationIndex] = value;
			}
			value.Add(tracePath);
		}
	}

	private void DeleteOptimizationRunFiles(int optimizationIndex)
	{
		if (!optimizationTracePathsByIndex.TryGetValue(optimizationIndex, out var value))
		{
			return;
		}
		foreach (string item in value)
		{
			TryDeleteTraceArtifactGroup(item);
		}
		optimizationTracePathsByIndex.Remove(optimizationIndex);
	}

	private void RemoveOptimizationRunFromState(int optimizationIndex)
	{
		DeleteOptimizationRunFiles(optimizationIndex);
		optimizationProgress.Remove(optimizationIndex);
		if (optimizationResultByIndex.TryGetValue(optimizationIndex, out var value))
		{
			optimizationResults.Remove(value);
			optimizationResultByIndex.Remove(optimizationIndex);
		}
	}

	private void PruneOptimizationAfterTerminal()
	{
		foreach (OptimizationResult item in optimizationResults.Where((OptimizationResult x) => x.Status == BacktestResultStatus.Failed).ToList())
		{
			RemoveOptimizationRunFromState(item.RunIndex - 1);
		}
		while (true)
		{
			List<OptimizationResult> list = (from x in optimizationResults
				where x.Status == BacktestResultStatus.Finished || x.Status == BacktestResultStatus.NoTrades
				orderby x.TotalProfitPt descending
				select x).ToList();
			if (list.Count <= MaxKeptOptimizationRuns)
			{
				break;
			}
			OptimizationResult optimizationResult = list[list.Count - 1];
			RemoveOptimizationRunFromState(optimizationResult.RunIndex - 1);
		}
		RefreshOptimizationGrid();
		UpdateOptimizationSummary();
		OnPropertyChanged("CanExportOptimizationResults");
	}

	private void RefreshOptimizationGrid()
	{
		List<OptimizationResult> itemsSource = (from x in optimizationResults
			where x.Status == BacktestResultStatus.Finished || x.Status == BacktestResultStatus.NoTrades
			orderby x.TotalProfitPt descending
			select x).Take(MaxKeptOptimizationRuns).ToList();
		dgOptimizationResults.ItemsSource = null;
		dgOptimizationResults.ItemsSource = itemsSource;
	}

	private OptimizationPreset BuildOptimizationPreset()
	{
		OptimizationPreset optimizationPreset = new OptimizationPreset
		{
			Algorithm = (model?.Algo ?? string.Empty),
			OptimizationEnabled = OptimizationEnabled,
			OptimizationMode = SelectedOptimizationMode,
			MaxCombinations = MaxCombinations,
			MaxKeptOptimizationRuns = MaxKeptOptimizationRuns
		};
		foreach (OptimizationParameter optimizationParameter in OptimizationParameters)
		{
			optimizationPreset.Parameters.Add(new OptimizationPresetParameter
			{
				Scope = optimizationParameter.Scope,
				PropertyName = optimizationParameter.PropertyName,
				Enabled = optimizationParameter.Enabled,
				Start = optimizationParameter.Start,
				End = optimizationParameter.End,
				Step = optimizationParameter.Step
			});
		}
		return optimizationPreset;
	}

	private void ApplyOptimizationPreset(OptimizationPreset preset)
	{
		if (preset == null)
		{
			return;
		}
		OptimizationEnabled = preset.OptimizationEnabled;
		SelectedOptimizationMode = (OptimizationModes.Contains(preset.OptimizationMode) ? preset.OptimizationMode : "GridSearch");
		MaxCombinations = ((preset.MaxCombinations < 1) ? 1000 : preset.MaxCombinations);
		MaxKeptOptimizationRuns = ((preset.MaxKeptOptimizationRuns < 1) ? 100 : preset.MaxKeptOptimizationRuns);
		foreach (OptimizationParameter optimizationParameter in OptimizationParameters)
		{
			optimizationParameter.Enabled = false;
		}
		foreach (OptimizationPresetParameter parameter in preset.Parameters)
		{
			string key = parameter.Scope + "|" + parameter.PropertyName;
			if (parameterByKey.TryGetValue(key, out var value))
			{
				value.Enabled = parameter.Enabled;
				value.Start = parameter.Start;
				value.End = parameter.End;
				value.Step = ((Math.Abs(parameter.Step) <= double.Epsilon) ? BuildDefaultStep(value.CurrentValue) : Math.Abs(parameter.Step));
			}
		}
		OptimizationStatus = $"Preset loaded: {preset.Parameters.Count} parameter rows";
	}

	private static JsonSerializerOptions BuildJsonOptions()
	{
		return new JsonSerializerOptions
		{
			WriteIndented = true
		};
	}

	private void BuildSingleRunQueue()
	{
		runQueue.Clear();
		singleTraceByIndex.Clear();
		optimizationTracePathsByIndex.Clear();
		foreach (SourceSessionModel source in sources)
		{
			runQueue.Add(new BacktestRunItem
			{
				Session = source,
				OptimizationResultIndex = -1
			});
		}
		nextRunQueueIndex = 0;
		currentRunItem = null;
		results.Clear();
		foreach (SourceSessionModel source2 in sources)
		{
			results.Add(new BacktestResult
			{
				Session = source2
			});
		}
		dgResults.ItemsSource = results;
		UpdateSummary(results);
		GeneratedCombinationsCount = 0;
		totalOptimizationCombinations = 0;
		optimizationCombinationsCompleted = 0;
		OptimizationProgressLabel = string.Empty;
		OptimizationStatus = "Single run mode";
		CurrentRunLabel = "Run: Session 1";
	}

	private bool BuildOptimizationRunQueue()
	{
		if (sources.Count == 0)
		{
			MessageBox.Show("No source sessions found. Go to 'MultiBacktest - Sources', press Refresh and make sure tick files are valid.", "Optimization", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			OptimizationStatus = "No sources found for backtest";
			GeneratedCombinationsCount = 0;
			totalOptimizationCombinations = 0;
			optimizationCombinationsCompleted = 0;
			OptimizationProgressLabel = string.Empty;
			runQueue.Clear();
			optimizationResults.Clear();
			optimizationTerminalHistory.Clear();
			RefreshOptimizationGrid();
			return false;
		}
		List<Dictionary<string, double>> list;
		try
		{
			list = GenerateOptimizationCombinationsInternal();
		}
		catch (Exception ex)
		{
			MessageBox.Show(ex.Message, "Optimization", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return false;
		}
		if (list.Count == 0)
		{
			MessageBox.Show("No optimization combinations generated.", "Optimization", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			totalOptimizationCombinations = 0;
			optimizationCombinationsCompleted = 0;
			OptimizationProgressLabel = string.Empty;
			return false;
		}
		GeneratedCombinationsCount = list.Count;
		optimizationProgress.Clear();
		optimizationResults.Clear();
		optimizationResultByIndex.Clear();
		optimizationTracePathsByIndex.Clear();
		optimizationTerminalHistory.Clear();
		singleTraceByIndex.Clear();
		runQueue.Clear();
		results.Clear();
		dgResults.ItemsSource = null;
		for (int i = 0; i < list.Count; i++)
		{
			OptimizationResult optimizationResult = new OptimizationResult
			{
				RunIndex = i + 1,
				Parameters = BuildParametersView(list[i]),
				ParameterValues = new Dictionary<string, double>(list[i]),
				Status = BacktestResultStatus.Pending,
				MaximumDrawdownPt = 0.0
			};
			optimizationResults.Add(optimizationResult);
			optimizationResultByIndex[i] = optimizationResult;
			optimizationProgress[i] = 0;
			foreach (SourceSessionModel source in sources)
			{
				runQueue.Add(new BacktestRunItem
				{
					Session = source,
					OptimizationResultIndex = i,
					Parameters = list[i],
					ParametersView = optimizationResult.Parameters
				});
			}
		}
		nextRunQueueIndex = 0;
		currentRunItem = null;
		totalOptimizationCombinations = list.Count;
		optimizationCombinationsCompleted = 0;
		UpdateOptimizationProgressLabel();
		RefreshOptimizationGrid();
		OnPropertyChanged("CanExportOptimizationResults");
		OptimizationStatus = $"Generated {list.Count} combinations ({SelectedOptimizationMode}), max {MaxCombinations}";
		CurrentRunLabel = "Run: waiting";
		UpdateOptimizationSummary();
		return true;
	}

	private void UpdateSummary(List<BacktestResult> results)
	{
		if (results.Count > 0)
		{
			TotalProfit = results.Sum((BacktestResult r) => r.SessionProfitPt);
			MaxDrawdown = results.Min((BacktestResult r) => r.MaximumDrawdownPt);
			TotalOrders = results.Sum((BacktestResult r) => r.OrdersCount);
			AverageProfit = ((TotalOrders > 0) ? (TotalProfit / (double)TotalOrders) : 0.0);
		}
		else
		{
			TotalProfit = 0.0;
			MaxDrawdown = 0.0;
			TotalOrders = 0;
			AverageProfit = 0.0;
		}
	}

	public void OnStartPressed(ITradeTabEventsReceiver eventsReceiver)
	{
		this.eventsReceiver = eventsReceiver;
		dgResults.ItemsSource = null;
		tabs.SelectedIndex = 1;
		if (!traceModeOverridden)
		{
			oldSaveTrace = model.AlgoControl.SaveTrace;
			oldUseSaveTrace = model.AlgoControl.UseSaveTrace;
			traceModeOverridden = true;
		}
		model.AlgoControl.UseSaveTrace = true;
		model.AlgoControl.SaveTrace = true;
		if (!OptimizationEnabled)
		{
			BuildSingleRunQueue();
		}
		else
		{
			BuildOptimizationRunQueue();
		}
	}

	private static void MoveProviders(TickPathParseResult[] source, ObservableCollection<ProviderModel> dest)
	{
		for (int i = 0; i < source.Length; i++)
		{
			if (i < dest.Count)
			{
				dest[i].TicksPath = source[i].FullPath;
			}
		}
	}

	public bool OnStartThreadPrepare(TradeVisualizer visual)
	{
		activeVisual = visual;
		if (nextRunQueueIndex < runQueue.Count)
		{
			BacktestRunItem backtestRunItem = (currentRunItem = runQueue[nextRunQueueIndex]);
			SourceSessionModel session = backtestRunItem.Session;
			if (backtestRunItem.OptimizationResultIndex >= 0)
			{
				if (!TryApplyOptimizationParameters(backtestRunItem.Parameters, out var error))
				{
					MessageBox.Show(error, "Optimization", MessageBoxButton.OK, MessageBoxImage.Hand);
					return false;
				}
				if (optimizationResultByIndex.TryGetValue(backtestRunItem.OptimizationResultIndex, out var value) && value.Status == BacktestResultStatus.Pending)
				{
					value.Status = BacktestResultStatus.Running;
				}
				CurrentRunLabel = $"Run {backtestRunItem.OptimizationResultIndex + 1}/{GeneratedCombinationsCount} | Session {optimizationProgress[backtestRunItem.OptimizationResultIndex] + 1}/{sources.Count}";
			}
			else
			{
				results[nextRunQueueIndex].Status = BacktestResultStatus.Running;
				CurrentRunLabel = $"Session {nextRunQueueIndex + 1}/{runQueue.Count}";
			}
			MoveProviders(session.Fast, model.FastProviders);
			MoveProviders(session.Providers, model.Providers);
			MoveProviders(session.Slow, model.SlowProviders);
			model.DashStart();
			return true;
		}
		return false;
	}

	public bool OnStoppedOneBacktest(TradeVisualizer visual)
	{
		if (nextRunQueueIndex < runQueue.Count && currentRunItem != null)
		{
			string currentTracePath = visual.CurrentTracePath;
			TradeVisualizerOrdersSummary ordersSummary = visual.GetOrdersSummary();
			double dashSessionProfitPt = model.DashSessionProfitPt;
			double dashMaximumDrawdownPt = model.DashMaximumDrawdownPt;
			int num = ((ordersSummary.List.Count > 0) ? ordersSummary.List[0].OrdersCount : 0);
			double averageProfitPt = ((ordersSummary.List.Count > 0) ? ordersSummary.List[0].ProfitPerDealPt : 0.0);
			bool flag = double.IsNaN(dashSessionProfitPt) || double.IsNaN(dashMaximumDrawdownPt);
			if (currentRunItem.OptimizationResultIndex >= 0)
			{
				if (!string.IsNullOrEmpty(currentTracePath))
				{
					AppendOptimizationTracePath(currentRunItem.OptimizationResultIndex, currentTracePath);
				}
				if (optimizationResultByIndex.TryGetValue(currentRunItem.OptimizationResultIndex, out var value))
				{
					bool flag2 = false;
					if (flag)
					{
						value.Status = BacktestResultStatus.Failed;
						optimizationProgress[currentRunItem.OptimizationResultIndex] = sources.Count;
						flag2 = true;
					}
					else
					{
						int num2 = optimizationProgress[currentRunItem.OptimizationResultIndex];
						if (num2 == 0)
						{
							value.MaximumDrawdownPt = dashMaximumDrawdownPt;
						}
						else
						{
							value.MaximumDrawdownPt = Math.Min(value.MaximumDrawdownPt, dashMaximumDrawdownPt);
						}
						value.TotalProfitPt += dashSessionProfitPt;
						value.TotalOrders += num;
						value.CompletedSessions++;
						value.AverageProfitPt = ((value.TotalOrders > 0) ? (value.TotalProfitPt / (double)value.TotalOrders) : 0.0);
						value.ProfitToDrawdown = ((Math.Abs(value.MaximumDrawdownPt) > double.Epsilon) ? (value.TotalProfitPt / Math.Abs(value.MaximumDrawdownPt)) : value.TotalProfitPt);
						optimizationProgress[currentRunItem.OptimizationResultIndex] = num2 + 1;
						if (optimizationProgress[currentRunItem.OptimizationResultIndex] >= sources.Count)
						{
							value.Status = ((value.TotalOrders == 0) ? BacktestResultStatus.NoTrades : BacktestResultStatus.Finished);
							flag2 = true;
						}
					}
					if (flag2)
					{
						optimizationTerminalHistory.Add(CloneOptimizationTerminalSnapshot(value));
						optimizationCombinationsCompleted++;
						UpdateOptimizationProgressLabel();
						PruneOptimizationAfterTerminal();
					}
				}
			}
			else
			{
				if (!string.IsNullOrEmpty(currentTracePath))
				{
					singleTraceByIndex[nextRunQueueIndex] = currentTracePath;
				}
				BacktestResult backtestResult = results[nextRunQueueIndex];
				if (flag)
				{
					backtestResult.SessionProfitPt = 0.0;
					backtestResult.MaximumDrawdownPt = 0.0;
					backtestResult.AverageProfitPt = 0.0;
					backtestResult.OrdersCount = 0;
					backtestResult.Status = BacktestResultStatus.Failed;
				}
				else
				{
					backtestResult.SessionProfitPt = dashSessionProfitPt;
					backtestResult.MaximumDrawdownPt = dashMaximumDrawdownPt;
					backtestResult.AverageProfitPt = averageProfitPt;
					backtestResult.OrdersCount = num;
					backtestResult.Status = ((backtestResult.OrdersCount == 0) ? BacktestResultStatus.NoTrades : BacktestResultStatus.Finished);
				}
				UpdateSummary(results);
			}
			nextRunQueueIndex++;
			currentRunItem = null;
			if (nextRunQueueIndex >= runQueue.Count)
			{
				RestoreTraceSettings();
			}
		}
		return nextRunQueueIndex < runQueue.Count;
	}

	public void OnStop(TradeVisualizer visual)
	{
		if (nextRunQueueIndex >= runQueue.Count)
		{
			RestoreTraceSettings();
		}
	}

	private void RestoreTraceSettings()
	{
		if (traceModeOverridden)
		{
			model.AlgoControl.SaveTrace = oldSaveTrace;
			model.AlgoControl.UseSaveTrace = oldUseSaveTrace;
			traceModeOverridden = false;
		}
	}

	private void PreviewTrace(string tracePath)
	{
		if (activeVisual != null && !string.IsNullOrEmpty(tracePath) && File.Exists(tracePath))
		{
			activeVisual.PlayTrace(tracePath);
		}
	}

	private void DgOptimizationResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (dgOptimizationResults.SelectedItem is OptimizationResult optimizationResult)
		{
			int key = optimizationResult.RunIndex - 1;
			if (optimizationTracePathsByIndex.TryGetValue(key, out var value) && value.Count > 0)
			{
				List<string> list = value;
				PreviewTrace(list[list.Count - 1]);
				OptimizationStatus = $"Preview loaded for run #{optimizationResult.RunIndex}";
			}
		}
	}

	private void DgResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (dgResults.SelectedItem is BacktestResult item)
		{
			int num = results.IndexOf(item);
			if (num >= 0 && singleTraceByIndex.TryGetValue(num, out var value))
			{
				PreviewTrace(value);
				OptimizationStatus = $"Preview loaded for session {num + 1}";
			}
		}
	}

	private void OpenBackTestResultButton_Click(object sender, RoutedEventArgs e)
	{
		if (sender is Button { DataContext: BacktestResult dataContext })
		{
			TabModel tabModel = model.CloneWithTmpFile();
			if (tabModel != null)
			{
				tabModel.TabMode = TabModes.Backtest;
				tabModel.AlgoControl.UseBacktest = true;
				tabModel.AlgoControl.ViewChart = true;
				MoveProviders(dataContext.Session.Fast, tabModel.FastProviders);
				MoveProviders(dataContext.Session.Providers, tabModel.Providers);
				MoveProviders(dataContext.Session.Slow, tabModel.SlowProviders);
				eventsReceiver.OnTradeTabEvent(new TradeTabCloneEvent(tabModel, dataContext.Session.ViewTime));
			}
		}
	}

	private void OpenSettingsGuideButton_Click(object sender, RoutedEventArgs e)
	{
		SettingsGuideOpener.OpenFromDocumentationFolder(Window.GetWindow((DependencyObject)(object)this));
	}

	private void ReloadOptimizationParametersButton_Click(object sender, RoutedEventArgs e)
	{
		LoadOptimizationParametersFromModel();
	}

	private void GenerateOptimizationCombinationsButton_Click(object sender, RoutedEventArgs e)
	{
		if (!OptimizationEnabled)
		{
			MessageBox.Show("Enable optimization mode first.", "Optimization", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		else
		{
			BuildOptimizationRunQueue();
		}
	}

	private void ExportOptimizationCsvButton_Click(object sender, RoutedEventArgs e)
	{
		if (optimizationResults.Count == 0 && optimizationTerminalHistory.Count == 0)
		{
			MessageBox.Show("No optimization results to export.", "Export", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
			FileName = "backtest-optimization-results.csv"
		};
		if (saveFileDialog.ShowDialog() != true)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("CsvSection,Run,Status,Parameters,TotalProfitPt,MaximumDrawdownPt,TotalOrders,AverageProfitPt,ProfitToDrawdown");
		List<OptimizationResult> source = ((optimizationTerminalHistory.Count > 0) ? optimizationTerminalHistory : optimizationResults.Where((OptimizationResult x) =>
		{
			BacktestResultStatus status = x.Status;
			return (uint)(status - 2) <= 2u;
		}).Select(CloneOptimizationTerminalSnapshot).ToList());
		List<OptimizationResult> source2 = (from x in source
			where x.Status == BacktestResultStatus.Finished || x.Status == BacktestResultStatus.NoTrades
			orderby x.TotalProfitPt descending
			select x).ToList();
		int maxKeptOptimizationRuns = MaxKeptOptimizationRuns;
		List<OptimizationResult> list = source2.Take(maxKeptOptimizationRuns).ToList();
		HashSet<int> topRunIndices = new HashSet<int>(list.Select((OptimizationResult x) => x.RunIndex));
		foreach (OptimizationResult item in list)
		{
			AppendOptimizationCsvRow(stringBuilder, item, "TOP");
		}
		foreach (OptimizationResult item2 in from x in source
			orderby x.RunIndex
			where !topRunIndices.Contains(x.RunIndex)
			select x)
		{
			AppendOptimizationCsvRow(stringBuilder, item2, "REST");
		}
		foreach (OptimizationResult item3 in from x in optimizationResults
			where x.Status == BacktestResultStatus.Pending || x.Status == BacktestResultStatus.Running
			orderby x.RunIndex
			select x)
		{
			AppendOptimizationCsvRow(stringBuilder, item3, "OPEN");
		}
		File.WriteAllText(saveFileDialog.FileName, stringBuilder.ToString(), Encoding.UTF8);
		OptimizationStatus = "Exported optimization CSV: " + saveFileDialog.FileName;
	}

	private void SaveOptimizationPresetJsonButton_Click(object sender, RoutedEventArgs e)
	{
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
			FileName = "backtest-optimization-preset.json"
		};
		if (saveFileDialog.ShowDialog() == true)
		{
			string contents = JsonSerializer.Serialize(BuildOptimizationPreset(), BuildJsonOptions());
			File.WriteAllText(saveFileDialog.FileName, contents, Encoding.UTF8);
			OptimizationStatus = "Preset saved: " + saveFileDialog.FileName;
		}
	}

	private void LoadOptimizationPresetJsonButton_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
			CheckFileExists = true
		};
		if (openFileDialog.ShowDialog() != true)
		{
			return;
		}
		try
		{
			LoadOptimizationParametersFromModel();
			OptimizationPreset optimizationPreset = JsonSerializer.Deserialize<OptimizationPreset>(File.ReadAllText(openFileDialog.FileName, Encoding.UTF8), BuildJsonOptions());
			if (optimizationPreset == null)
			{
				MessageBox.Show("Invalid preset file.", "Preset", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
			else
			{
				ApplyOptimizationPreset(optimizationPreset);
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("Cannot load preset: " + ex.Message, "Preset", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void SaveTopOptimizationSetsJsonButton_Click(object sender, RoutedEventArgs e)
	{
		IEnumerable<OptimizationResult> source;
		if (optimizationTerminalHistory.Count <= 0)
		{
			IEnumerable<OptimizationResult> enumerable = optimizationResults;
			source = enumerable;
		}
		else
		{
			IEnumerable<OptimizationResult> enumerable = optimizationTerminalHistory;
			source = enumerable;
		}
		List<OptimizationResult> list = (from x in source
			where x.Status == BacktestResultStatus.Finished
			orderby x.TotalProfitPt descending
			select x).Take(MaxKeptOptimizationRuns).ToList();
		if (list.Count == 0)
		{
			MessageBox.Show("No finished optimization results to export.", "Export", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
			FileName = "backtest-optimization-top-by-sessionprofit.json"
		};
		if (saveFileDialog.ShowDialog() == true)
		{
			TopOptimizationExport topOptimizationExport = new TopOptimizationExport
			{
				Algorithm = (model?.Algo ?? string.Empty)
			};
			for (int num = 0; num < list.Count; num++)
			{
				OptimizationResult optimizationResult = list[num];
				topOptimizationExport.TopBySessionProfit.Add(new TopOptimizationSet
				{
					Rank = num + 1,
					RunIndex = optimizationResult.RunIndex,
					Parameters = optimizationResult.Parameters,
					SessionProfitPt = optimizationResult.TotalProfitPt,
					MaximumDrawdownPt = optimizationResult.MaximumDrawdownPt,
					TotalOrders = optimizationResult.TotalOrders,
					AverageProfitPt = optimizationResult.AverageProfitPt,
					ProfitToDrawdown = optimizationResult.ProfitToDrawdown
				});
			}
			string contents = JsonSerializer.Serialize(topOptimizationExport, BuildJsonOptions());
			File.WriteAllText(saveFileDialog.FileName, contents, Encoding.UTF8);
			OptimizationStatus = $"Top {list.Count} sets saved by SessionProfit: {saveFileDialog.FileName}";
		}
	}

	private void SaveOptimizationRunPresetButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is Button) || !(((Button)sender).DataContext is OptimizationResult optimizationResult))
		{
			return;
		}
		if (optimizationResult.ParameterValues == null || optimizationResult.ParameterValues.Count == 0)
		{
			MessageBox.Show("No stored parameter values for this run. Generate combinations again and run optimization.", "Save preset", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		else
		{
			if (model == null)
			{
				return;
			}
			TabModel tabModel = model.CloneWithTmpFile();
			if (tabModel == null)
			{
				MessageBox.Show("Could not clone the current tab model.", "Save preset", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			if (!TryApplyOptimizationParametersToModel(tabModel, optimizationResult.ParameterValues, out var error))
			{
				MessageBox.Show(error, "Save preset", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory) ?? ".", ".presets");
			try
			{
				Directory.CreateDirectory(text);
			}
			catch
			{
			}
			if (!string.IsNullOrEmpty(Global.LastPresetsFolder))
			{
				text = Global.LastPresetsFolder;
			}
			SaveFileDialog saveFileDialog = new SaveFileDialog
			{
				Filter = "Preset|*.preset|All files (*.*)|*.*",
				FileName = $"optimization-run-{optimizationResult.RunIndex}.preset",
				InitialDirectory = (Directory.Exists(text) ? text : Environment.GetFolderPath(Environment.SpecialFolder.Desktop))
			};
			if (saveFileDialog.ShowDialog() == true)
			{
				Global.LastPresetsFolder = Path.GetDirectoryName(saveFileDialog.FileName) ?? string.Empty;
				PresetModel.FromTradeModel(tabModel).Save(saveFileDialog.FileName);
				if (File.Exists(saveFileDialog.FileName) && new FileInfo(saveFileDialog.FileName).Length > 0)
				{
					OptimizationStatus = "Saved preset: " + saveFileDialog.FileName;
				}
				else
				{
					MessageBox.Show("The preset file was not written (check disk permissions or path).", "Save preset", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				}
			}
		}
	}
}
