using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Serilog;
using Serilog.Events;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Shared;
using Westernpips.WPF.Charts.Markets;
using Sam.Controls;
using Sam.Helpers;
using Sam.Logging;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs.TradeProcessor;
using Yummy.Utils;

namespace Sam;

public partial class TradeVisualizer : UserControl, IComponentConnector
{
	private class Event
	{
	}

	private enum LogEventLevel
	{
		Info,
		Warning,
		Error
	}

	private class LogEvent(string message, LogEventLevel level, DateTime utcTime) : Event
	{
		public string Message = message;

		public LogEventLevel Level = level;

		public DateTime UtcTime = utcTime;

		public byte[] GetTraceChunk()
		{
			VEncoder vEncoder = new VEncoder();
			vEncoder.Add(1000);
			vEncoder.Add(Message);
			vEncoder.Add((int)Level);
			vEncoder.Add(UtcTime.Ticks);
			return vEncoder.ToArray();
		}

		public static LogEvent FromTraceChunk(byte[] data)
		{
			VDecoder vDecoder = new VDecoder(data);
			vDecoder.ReadInt();
			string message = vDecoder.ReadString();
			LogEventLevel level = (LogEventLevel)vDecoder.ReadInt();
			DateTime utcTime = new DateTime(vDecoder.ReadInt64());
			return new LogEvent(message, level, utcTime);
		}
	}

	private class TickEvent : Event
	{
		public double Bid;

		public double Ask;

		public double BidVolume;

		public double AskVolume;

		public DateTime Time;

		public double TicksDelayMs;

		public int QueueSize;

		public TickEvent()
		{
		}

		public TickEvent(double bid, double ask, double bidVolume, double askVolume, DateTime time, double ticksDelayMs, int queueSize)
		{
			Bid = bid;
			Ask = ask;
			BidVolume = bidVolume;
			AskVolume = askVolume;
			Time = time;
			TicksDelayMs = ticksDelayMs;
			QueueSize = queueSize;
		}

		public void Initialize(double bid, double ask, double bidVolume, double askVolume, DateTime time, double ticksDelayMs, int queueSize)
		{
			Bid = bid;
			Ask = ask;
			BidVolume = bidVolume;
			AskVolume = askVolume;
			Time = time;
			TicksDelayMs = ticksDelayMs;
			QueueSize = queueSize;
		}

		public byte[] GetTraceChunk()
		{
			VEncoder vEncoder = new VEncoder();
			vEncoder.Add(1001);
			vEncoder.Add(Bid);
			vEncoder.Add(Ask);
			vEncoder.Add(BidVolume);
			vEncoder.Add(AskVolume);
			vEncoder.Add(Time.Ticks);
			vEncoder.Add(TicksDelayMs);
			vEncoder.Add(QueueSize);
			return vEncoder.ToArray();
		}

		public static TickEvent FromTraceChunk(byte[] data)
		{
			VDecoder vDecoder = new VDecoder(data);
			int num = vDecoder.ReadInt();
			if (num >= 1000 && num <= 1001)
			{
				double bid = vDecoder.ReadDouble();
				double ask = vDecoder.ReadDouble();
				double bidVolume = vDecoder.ReadDouble();
				double askVolume = vDecoder.ReadDouble();
				DateTime time = new DateTime(vDecoder.ReadInt64());
				double ticksDelayMs = 0.0;
				int queueSize = 0;
				if (num >= 1001)
				{
					ticksDelayMs = vDecoder.ReadDouble();
					queueSize = vDecoder.ReadInt();
				}
				return new TickEvent(bid, ask, bidVolume, askVolume, time, ticksDelayMs, queueSize);
			}
			return null;
		}
	}

	private class TickEventWithConnector : TickEvent
	{
		public int ConnectorNo;

		public TickEventWithConnector()
		{
		}

		public TickEventWithConnector(int connectorNo, double bid, double ask, double bidVolume, double askVolume, DateTime time, double ticksDelayMs, int queueSize)
		{
			Initialize(bid, ask, bidVolume, askVolume, time, ticksDelayMs, queueSize);
			ConnectorNo = connectorNo;
		}

		public void Initialize(int connectorNo, double bid, double ask, double bidVolume, double askVolume, DateTime time, double ticksDelayMs, int queueSize)
		{
			Initialize(bid, ask, bidVolume, askVolume, time, ticksDelayMs, queueSize);
			ConnectorNo = connectorNo;
		}
	}

	private class DiagnosticsEvent : Event
	{
		public ITradeVisualizerDiagnosticsData Diagnostics;

		public DiagnosticsEvent()
		{
		}

		public DiagnosticsEvent(ITradeVisualizerDiagnosticsData diagnostics)
		{
			Diagnostics = diagnostics;
		}

		public void Initialize(ITradeVisualizerDiagnosticsData diagnostics)
		{
			Diagnostics = diagnostics;
		}
	}

	private class OrderEvent(TradeOrderInformation order) : Event
	{
		public TradeOrderInformation Order = order;
	}

	private class TradeSignalEvent(TradeSignal signal) : Event
	{
		public TradeSignal Signal = signal;
	}

	private class OpportunityEvent(TradeOpportunityInformation opp) : Event
	{
		public TradeOpportunityInformation Opportunity = opp;
	}

	private class StopEvent : Event
	{
	}

	private class OrderSeparatorEvent : Event
	{
	}

	public class CsvResolver
	{
		private static readonly char[] psep = new char[1] { '.' };

		public static int[] GetIndexes(string indexes)
		{
			int num = indexes.Count((char x) => x == '[');
			int[] array = new int[num];
			int startIndex = 0;
			for (int num2 = 0; num2 < num; num2++)
			{
				startIndex = indexes.IndexOf('[', startIndex);
				startIndex++;
				int num3 = indexes.IndexOf(']', startIndex);
				int num4 = int.Parse(indexes.AsSpan(startIndex, num3 - startIndex));
				array[num2] = num4;
				startIndex = num3;
			}
			return array;
		}

		public static object GetPropertyValue(object src, string propName)
		{
			try
			{
				if (src != null)
				{
					if (propName.Contains('.'))
					{
						string[] array = propName.Split(psep, 2);
						return GetPropertyValue(GetPropertyValue(src, array[0]), array[1]);
					}
					int num = propName.IndexOf('[');
					if (num >= 0)
					{
						string indexes = propName.Substring(num);
						propName = propName.Substring(0, num);
						int[] indexes2 = GetIndexes(indexes);
						PropertyInfo property = src.GetType().GetProperty(propName);
						if (property != null)
						{
							object[] array2 = property.GetValue(src) as object[];
							int num2 = 0;
							while (array2 != null && num2 < indexes2.Length)
							{
								if (array2.Length > indexes2[num2])
								{
									object obj = array2[indexes2[num2]];
									num2++;
									if (num2 >= indexes2.Length)
									{
										array2 = null;
										return obj;
									}
									array2 = obj as object[];
								}
								else
								{
									array2 = null;
								}
							}
						}
					}
					else
					{
						PropertyInfo property2 = src.GetType().GetProperty(propName);
						if (property2 != null)
						{
							return property2.GetValue(src);
						}
					}
				}
			}
			catch
			{
			}
			return null;
		}
	}

	private AlgoControlModel control;

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private ITradeVisualizerListener listener;

	private readonly ObservableCollection<object> orders = new ObservableCollection<object>();

	private TradeVisualizerOrdersSummary ordersSummary = new TradeVisualizerOrdersSummary();

	private readonly ObservableCollection<TradeVisualizerOpportunity> opportunities = new ObservableCollection<TradeVisualizerOpportunity>();

	private TradeVisualizerOpportunitySummary opportunitySummary = new TradeVisualizerOpportunitySummary();

	private readonly ObservableCollection<ITradeVisualizerDebugData> debug = new ObservableCollection<ITradeVisualizerDebugData>();

	private readonly List<Event> queue = new List<Event>();

	private readonly Brush logInfoBrush = new SolidColorBrush(Colors.White);

	private readonly Brush logErrorBrush = new SolidColorBrush(Color.FromRgb(243, 86, 81));

	private readonly Brush logWarningBrush = new SolidColorBrush(Colors.LightBlue);

	private FileStream fsTrace;

	private readonly Dictionary<int, FileStream> fsTicks = new Dictionary<int, FileStream>();

	private TabModel tabModel;

	private TabModes mode;

	private Dictionary<int, ProviderModel> providersByConnectorNo = new Dictionary<int, ProviderModel>();

	private Dictionary<int, int> digitsByConnectorNo = new Dictionary<int, int>();

	private ObjectPool<TickEventWithConnector> tickEventPool;

	private ObjectPool<DiagnosticsEvent> diagnosticsEventPool;

	public string CurrentTracePath { get; private set; } = string.Empty;

	public TradeVisualizer()
	{
		InitializeComponent();
		spOppsSummary.DataContext = opportunitySummary;
	}

	private void AdjustDiagnosticsControl(int row, int col)
	{
		row++;
		col++;
		if (diagnosticsControl.RowsCount < row)
		{
			diagnosticsControl.RowsCount = row;
		}
		if (diagnosticsControl.ColumnsCount < col)
		{
			diagnosticsControl.ColumnsCount = col;
		}
	}

	public DiagnosticsStringValue AddDiagnosticsString(int row, int col)
	{
		AdjustDiagnosticsControl(row, col);
		DiagnosticsStringValue diagnosticsStringValue = new DiagnosticsStringValue(row, col);
		diagnosticsControl.Values.Add(diagnosticsStringValue);
		return diagnosticsStringValue;
	}

	public DiagnosticsDoubleValue AddDiagnosticsDouble(int row, int col, string format = "F0")
	{
		AdjustDiagnosticsControl(row, col);
		DiagnosticsDoubleValue diagnosticsDoubleValue = new DiagnosticsDoubleValue(row, col, format);
		diagnosticsControl.Values.Add(diagnosticsDoubleValue);
		return diagnosticsDoubleValue;
	}

	public DiagnosticsDateTimeValue AddDiagnosticsDateTime(int row, int col, string format = "yyyy.MM.dd HH:mm:ss")
	{
		AdjustDiagnosticsControl(row, col);
		DiagnosticsDateTimeValue diagnosticsDateTimeValue = new DiagnosticsDateTimeValue(row, col, format);
		diagnosticsControl.Values.Add(diagnosticsDateTimeValue);
		return diagnosticsDateTimeValue;
	}

	public DiagnosticsIntValue AddDiagnosticsInt(int row, int col, string format = null)
	{
		AdjustDiagnosticsControl(row, col);
		DiagnosticsIntValue diagnosticsIntValue = new DiagnosticsIntValue(row, col, format);
		diagnosticsControl.Values.Add(diagnosticsIntValue);
		return diagnosticsIntValue;
	}

	public DiagnosticsEnumValue<T> AddDiagnosticsEnum<T>(int row, int col) where T : struct, IConvertible
	{
		AdjustDiagnosticsControl(row, col);
		DiagnosticsEnumValue<T> diagnosticsEnumValue = new DiagnosticsEnumValue<T>(row, col);
		diagnosticsControl.Values.Add(diagnosticsEnumValue);
		return diagnosticsEnumValue;
	}

	private static void ClearChart(ChartGroup cg, TabModes mode)
	{
		cg.Clear();
		cg.Settings.FirstShowMaximumBars = 150;
		cg.Settings.ShowLegend = false;
		cg.Settings.ShiftOnUpdate = true;
		cg.Settings.ScaleDateFormat2 = "HH:mm:ss.ffffff";
		cg.Settings.Foreground = Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue);
		cg.Settings.Background = Color.FromRgb(0, 35, 68);
		cg.Settings.NavigatorBackground = Color.FromRgb(0, 109, 197);
		cg.Settings.NavigatorThumb = Color.FromRgb(32, 141, 229);
		cg.Settings.TransparentPanel = Color.FromRgb(0, 35, 68);
		cg.Settings.ChartBackground = Color.FromRgb(82, 187, 234);
		cg.Settings.GridPen = Color.FromArgb(50, 0, 35, 68);
		cg.Settings.MaximumItems = (mode.IsStandard() ? new int?(10000) : ((int?)null));
		cg.Settings.MaximumVisibleItems = (mode.IsStandard() ? new int?(1000) : ((int?)null));
	}

	public ChartGroup.InternalChart CreateChartPane(string name, int digits, double scale)
	{
		return vmChart.CreateChart(name, autoscale: true, scale, digits);
	}

	public void AddDebugColumn<TItem>(string header, TItem item, string propertyName)
	{
		DiagnosticsValue diagnosticsValue = item.GetType().GetProperty(propertyName).GetValue(item) as DiagnosticsValue;
		Binding binding = new Binding(propertyName + ".Value")
		{
			ConverterCulture = CultureInfo.InvariantCulture
		};
		if (!string.IsNullOrEmpty(diagnosticsValue.Format))
		{
			binding.StringFormat = diagnosticsValue.Format;
		}
		DataGridTextColumn item2 = new DataGridTextColumn
		{
			Header = header,
			Binding = binding,
			IsReadOnly = true
		};
		dgDebug.Columns.Add(item2);
	}

	public void AddDebugColumn<TItem>(string header, TItem item, string propertyName, int elementIndex)
	{
		DiagnosticsValue diagnosticsValue = (item.GetType().GetProperty(propertyName).GetValue(item) as IList)[elementIndex] as DiagnosticsValue;
		Binding binding = new Binding($"{propertyName}[{elementIndex}].Value")
		{
			ConverterCulture = CultureInfo.InvariantCulture
		};
		if (!string.IsNullOrEmpty(diagnosticsValue.Format))
		{
			binding.StringFormat = diagnosticsValue.Format;
		}
		DataGridTextColumn item2 = new DataGridTextColumn
		{
			Header = header,
			Binding = binding,
			IsReadOnly = true
		};
		dgDebug.Columns.Add(item2);
	}

	public void AddDebugColumn<TItem>(string header, TItem item, string propertyName, int elementIndex1, int elementIndex2)
	{
		DiagnosticsValue diagnosticsValue = ((item.GetType().GetProperty(propertyName).GetValue(item) as IList)[elementIndex1] as IList)[elementIndex2] as DiagnosticsValue;
		Binding binding = new Binding($"{propertyName}[{elementIndex1}][{elementIndex2}].Value")
		{
			ConverterCulture = CultureInfo.InvariantCulture
		};
		if (!string.IsNullOrEmpty(diagnosticsValue.Format))
		{
			binding.StringFormat = diagnosticsValue.Format;
		}
		DataGridTextColumn item2 = new DataGridTextColumn
		{
			Header = header,
			Binding = binding,
			IsReadOnly = true
		};
		dgDebug.Columns.Add(item2);
	}

	public TradeVisualizerOrdersSummary GetOrdersSummary()
	{
		return ordersSummary;
	}

	public void Start(TabModel model, ITradeVisualizerListener listener, AlgoControlModel control, Dictionary<int, ProviderModel> providersByConnectorNo, Dictionary<int, int> digitsByConnectorNo)
	{
		tickEventPool = null;
		diagnosticsEventPool = null;
		tabModel = model;
		model.DashStart();
		mode = model.TabMode;
		this.listener = listener;
		this.control = control;
		this.providersByConnectorNo = providersByConnectorNo.ToDictionary();
		this.digitsByConnectorNo = digitsByConnectorNo.ToDictionary();
		logControl.Text = "";
		queue.Clear();
		orders.Clear();
		dgOrders.ItemsSource = orders;
		ordersSummary = new TradeVisualizerOrdersSummary();
		spOrdersSummary.ItemsSource = ordersSummary.List;
		opportunities.Clear();
		dgOpps.ItemsSource = opportunities;
		opportunitySummary = new TradeVisualizerOpportunitySummary();
		spOppsSummary.DataContext = opportunitySummary;
		debug.Clear();
		diagnosticsControl.Values.Clear();
		diagnosticsControl.RowsCount = 0;
		diagnosticsControl.ColumnsCount = 0;
		dgDebug.Columns.Clear();
		dgDebug.ItemsSource = debug;
		ClearChart(vmChart, mode);
		tiChart.Visibility = ((!control.ViewChart) ? Visibility.Collapsed : Visibility.Visible);
		tiOrders.Visibility = ((!control.ViewOrders) ? Visibility.Collapsed : Visibility.Visible);
		tiOpps.Visibility = ((!control.ViewOrders) ? Visibility.Collapsed : Visibility.Visible);
		tiDebug.Visibility = ((!control.ViewDebug) ? Visibility.Collapsed : Visibility.Visible);
		fsTicks.Clear();
		if (control.SaveTrace)
		{
			string path = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".traces");
			path = Path.Combine(path, model.Algo.ToString(), RemoveInvalidChars(model.Title.Trim()));
			CreateFolder(path);
			string text = DateTime.UtcNow.ToString("yyyyMMddTHHmmss");
			listener.SaveTraceInfo(Path.Combine(path, text + ".xml"));
			CurrentTracePath = Path.Combine(path, text + ".trace");
			fsTrace = new FileStream(CurrentTracePath, FileMode.Create);
			foreach (KeyValuePair<int, ProviderModel> item in providersByConnectorNo)
			{
				int key = item.Key;
				ProviderModel value = item.Value;
				string filename = $"{text}_{key}____{value.Name}____{value.Symbol}.v1.ticks";
				fsTicks[key] = new FileStream(Path.Combine(path, RemoveInvalidChars(filename)), FileMode.Create);
			}
		}
		else
		{
			fsTrace = null;
			CurrentTracePath = string.Empty;
		}
		if (mode.IsStandard())
		{
			LogInfo(model.Title + " started", DateTime.UtcNow);
		}
		threadStop.Reset();
		threadStopped.Reset();
		new Thread(ThreadProc).Start();
		static void CreateFolder(string _folder)
		{
			if (!Directory.Exists(_folder))
			{
				Directory.CreateDirectory(_folder);
			}
		}
		static string RemoveInvalidChars(string text2)
		{
			return string.Concat(text2.Split(Path.GetInvalidFileNameChars()));
		}
	}

	public ObjectPool<TDiagnostics> InitializeDiagnosticsPool<TDiagnostics>(TabModel model, ThreadSafeQueue<AlgoEvent> eventsQueue, Func<TDiagnostics> diagnosticsFactory) where TDiagnostics : class
	{
		int num = 10240;
		if (model.TabMode.IsBacktest())
		{
			num = Math.Max(num, eventsQueue.Count() + 128);
		}
		tickEventPool = new ObjectPool<TickEventWithConnector>(num, () => new TickEventWithConnector());
		diagnosticsEventPool = new ObjectPool<DiagnosticsEvent>(num, () => new DiagnosticsEvent());
		return new ObjectPool<TDiagnostics>(num, diagnosticsFactory);
	}

	private static List<AlgoBacktestTickEvent> LoadTicks(string path, int connectorNo, AlgoControlModel cm)
	{
		DateTime? startTime = cm.GetStartTime();
		DateTime? stopTime = cm.GetStopTime();
		List<AlgoBacktestTickEvent> list = new List<AlgoBacktestTickEvent>();
		try
		{
			byte[] array = new byte[4];
			byte[] array2 = new byte[4];
			using FileStream fileStream = new FileStream(path, FileMode.Open);
			while (fileStream.Position < fileStream.Length)
			{
				if (fileStream.Read(array, 0, 4) != 4 || fileStream.Read(array2, 0, 4) != 4)
				{
					continue;
				}
				int num = BitConverter.ToInt32(array2, 0);
				byte[] array3 = new byte[num];
				if (fileStream.Read(array3, 0, num) != num || BitConverter.ToInt32(array, 0) != 100)
				{
					continue;
				}
				TickEvent tickEvent = TickEvent.FromTraceChunk(array3);
				if (tickEvent == null)
				{
					continue;
				}
				bool flag = true;
				if (startTime.HasValue)
				{
					DateTime time = tickEvent.Time;
					DateTime? dateTime = startTime;
					if (time < dateTime)
					{
						flag = false;
					}
				}
				if (stopTime.HasValue)
				{
					DateTime time = tickEvent.Time;
					DateTime? dateTime = stopTime;
					if (time > dateTime)
					{
						flag = false;
					}
				}
				if (flag)
				{
					list.Add(new AlgoBacktestTickEvent(connectorNo, tickEvent.Bid, tickEvent.Ask, tickEvent.Time, tickEvent.TicksDelayMs, tickEvent.QueueSize));
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public static List<AlgoEvent> PlayTicks(List<string> paths, List<int> connectorNums, AlgoControlModel cm)
	{
		List<AlgoBacktestTickEvent> list = new List<AlgoBacktestTickEvent>();
		AlgoBacktestTickEvent[] array = new AlgoBacktestTickEvent[paths.Count];
		for (int i = 0; i < paths.Count; i++)
		{
			List<AlgoBacktestTickEvent> list2 = LoadTicks(paths[i], connectorNums[i], cm);
			if (list2.Count > 0)
			{
				array[i] = list2[list2.Count - 1];
			}
			else
			{
				array[i] = null;
			}
			list.AddRange(list2);
		}
		list.Sort((AlgoBacktestTickEvent a, AlgoBacktestTickEvent b) => a.Time.CompareTo(b.Time));
		List<AlgoEvent> list3 = new List<AlgoEvent>();
		list3.AddRange(list);
		if (list.Count > 0)
		{
			list3.Add(new AlgoBacktestExitAllEvent());
			DateTime time = list[list.Count - 1].Time;
			time = time.AddMilliseconds(500.0);
			for (int num = 0; num < 10; num++)
			{
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					if (array[num2] != null)
					{
						list3.Add(array[num2] = new AlgoBacktestTickEvent(array[num2].ConnectorNo, array[num2].Bid, array[num2].Ask, time, 0.0, 0));
					}
				}
				time = time.AddMilliseconds(500.0);
			}
		}
		return list3;
	}

	public void PlayTrace(string tracePath)
	{
		if (threadStopped.WaitOne(0))
		{
			threadStop.Reset();
			threadStopped.Reset();
			new Thread(ThreadProc).Start();
		}
		byte[] array = new byte[4];
		byte[] array2 = new byte[4];
		using FileStream fileStream = new FileStream(tracePath, FileMode.Open);
		while (fileStream.Position < fileStream.Length && fileStream.Read(array, 0, 4) == 4 && fileStream.Read(array2, 0, 4) == 4)
		{
			int num = BitConverter.ToInt32(array2, 0);
			byte[] array3 = new byte[num];
			if (fileStream.Read(array3, 0, num) != num)
			{
				break;
			}
			switch (BitConverter.ToInt32(array, 0))
			{
			case 1:
				try
				{
					ITradeVisualizerDiagnosticsData diagnosticsFromTrace = listener.GetDiagnosticsFromTrace(array3);
					if (diagnosticsFromTrace != null)
					{
						Diagnostics(diagnosticsFromTrace);
					}
				}
				catch
				{
				}
				break;
			case 2:
				try
				{
					TradeOrderInformation tradeOrderInformation = TradeOrderInformation.FromTraceChunk(array3);
					if (tradeOrderInformation != null)
					{
						Order(tradeOrderInformation);
					}
				}
				catch
				{
				}
				break;
			case 3:
				try
				{
					TradeSignal tradeSignal = Sam.TradeSignal.FromTraceChunk(array3);
					if (tradeSignal != null)
					{
						TradeSignal(tradeSignal);
					}
				}
				catch
				{
				}
				break;
			case 1000:
				try
				{
					LogEvent logEvent = LogEvent.FromTraceChunk(array3);
					if (logEvent != null)
					{
						lock (queue)
						{
							queue.Add(logEvent);
						}
					}
				}
				catch
				{
				}
				break;
			case 2000:
				try
				{
					TradeOpportunityInformation tradeOpportunityInformation = TradeOpportunityInformation.FromTraceChunk(array3);
					if (tradeOpportunityInformation != null)
					{
						Opportunity(tradeOpportunityInformation);
					}
				}
				catch
				{
				}
				break;
			}
		}
		SelectChart();
		GenerateStopEvent();
	}

	public void Stop(bool wait)
	{
		if (wait)
		{
			int num = 0;
			while (queue.Count > 0 && num < 5000)
			{
				Thread.Sleep(10);
				num += 10;
			}
		}
		threadStop.Set();
		if (wait)
		{
			threadStopped.WaitOne();
		}
	}

	public void GenerateStopEvent()
	{
		lock (queue)
		{
			queue.Add(new StopEvent());
		}
	}

	public void LogMessage(object sender, LogEventArgs e)
	{
		if (e.EventType == LogEventType.Info)
		{
			LogInfo(e.Message, e.TimeUtc);
		}
		else if (e.EventType == LogEventType.Warning)
		{
			LogWarning(e.Message, e.TimeUtc);
		}
		else
		{
			LogError(e.Message, e.TimeUtc);
		}
	}

	public void LogInfo(string message, DateTime timeUtc)
	{
		lock (queue)
		{
			queue.Add(new LogEvent(message, LogEventLevel.Info, timeUtc));
		}
	}

	public void LogError(string message, DateTime timeUtc)
	{
		lock (queue)
		{
			queue.Add(new LogEvent(message, LogEventLevel.Error, timeUtc));
		}
	}

	public void LogWarning(string message, DateTime timeUtc)
	{
		lock (queue)
		{
			queue.Add(new LogEvent(message, LogEventLevel.Warning, timeUtc));
		}
	}

	public void Tick(int connectorNo, double bid, double ask, double bidVolume, double askVolume, DateTime time, double ticksDelayMs, int queueSize)
	{
		lock (queue)
		{
			if (tickEventPool != null)
			{
				TickEventWithConnector tickEventWithConnector = tickEventPool.Get();
				tickEventWithConnector.Initialize(connectorNo, bid, ask, bidVolume, askVolume, time, ticksDelayMs, queueSize);
				queue.Add(tickEventWithConnector);
			}
			else
			{
				queue.Add(new TickEventWithConnector(connectorNo, bid, ask, bidVolume, askVolume, time, ticksDelayMs, queueSize));
			}
		}
	}

	public void Diagnostics(ITradeVisualizerDiagnosticsData diagnostics)
	{
		lock (queue)
		{
			if (diagnosticsEventPool != null)
			{
				DiagnosticsEvent diagnosticsEvent = diagnosticsEventPool.Get();
				diagnosticsEvent.Initialize(diagnostics);
				queue.Add(diagnosticsEvent);
			}
			else
			{
				queue.Add(new DiagnosticsEvent(diagnostics));
			}
		}
	}

	public void Order(TradeOrderInformation order)
	{
		lock (queue)
		{
			queue.Add(new OrderEvent(order));
		}
	}

	public void OrderSeparator()
	{
		lock (queue)
		{
			queue.Add(new OrderSeparatorEvent());
		}
	}

	public void Opportunity(TradeOpportunityInformation opp)
	{
		lock (queue)
		{
			queue.Add(new OpportunityEvent(opp));
		}
	}

	public void TradeSignal(TradeSignal signal)
	{
		lock (queue)
		{
			queue.Add(new TradeSignalEvent(signal));
		}
	}

	private void SafeInvoke(Action action)
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			try
			{
				if (!State.Closing)
				{
					action();
				}
			}
			catch (Exception ex)
			{
				try
				{
					Serilog.Log.Error(ex, ex.Message);
					RobotLog.Write(tabModel?.Title, Serilog.Events.LogEventLevel.Error, $"[TradeVisualizer.SafeInvoke] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
				}
				catch
				{
				}
			}
		}), Array.Empty<object>());
	}

	private static void Save(FileStream fs, byte[] data)
	{
		fs.Write(data, 0, data.Length);
	}

	private static void SaveChunk(int type, byte[] chunk, FileStream fs)
	{
		if (chunk != null)
		{
			Save(fs, BitConverter.GetBytes(type));
			Save(fs, BitConverter.GetBytes(chunk.Length));
			Save(fs, chunk);
		}
	}

	private void ThreadProc()
	{
		List<ITradeVisualizerDiagnosticsData> list = new List<ITradeVisualizerDiagnosticsData>();
		Queue<TradeOrderInformation> queue = new Queue<TradeOrderInformation>();
		Queue<TradeSignal> queue2 = new Queue<TradeSignal>();
		Queue<TradeOpportunityInformation> queue3 = new Queue<TradeOpportunityInformation>();
		bool flag = false;
		int millisecondsTimeout = (mode.IsBacktest() ? 1 : (mode.IsStandard() ? 250 : 1250));
		while (!threadStop.WaitOne(millisecondsTimeout))
		{
			try
			{
				Event[] array = null;
				lock (this.queue)
				{
					if (this.queue.Count > 0)
					{
						array = this.queue.ToArray();
						this.queue.Clear();
					}
				}
				if (array != null)
				{
					DiagnosticsEvent lastDiagnosticsEvent = null;
					for (int i = 0; i < array.Length; i++)
					{
						if (array[i] is LogEvent logEvent)
						{
							if (logEvent.Level == LogEventLevel.Info)
							{
								Log(logEvent, logInfoBrush);
							}
							else if (logEvent.Level == LogEventLevel.Error)
							{
								Log(logEvent, logErrorBrush);
							}
							else if (logEvent.Level == LogEventLevel.Warning)
							{
								Log(logEvent, logWarningBrush);
							}
							if (fsTrace != null)
							{
								byte[] traceChunk = logEvent.GetTraceChunk();
								SaveChunk(1000, traceChunk, fsTrace);
							}
						}
						else if (array[i] is DiagnosticsEvent diagnosticsEvent)
						{
							lastDiagnosticsEvent = diagnosticsEvent;
							if (control.ViewChart || control.ViewDebug)
							{
								list.Add(diagnosticsEvent.Diagnostics);
							}
							if (fsTrace != null)
							{
								byte[] chunk = listener.PrepareDiagnosticsToTrace(diagnosticsEvent.Diagnostics);
								SaveChunk(1, chunk, fsTrace);
							}
						}
						else if (array[i] is OrderSeparatorEvent)
						{
							if (!control.ViewOrders)
							{
								continue;
							}
							SafeInvoke(() =>
							{
								if (orders.Count > 0)
								{
									ObservableCollection<object> observableCollection = orders;
									if (!(observableCollection[observableCollection.Count - 1] is TradeVisualizerOrderSeparator))
									{
										orders.Add(new TradeVisualizerOrderSeparator());
									}
								}
							});
						}
						else if (array[i] is OrderEvent orderEvent)
						{
							if (control.ViewOrders)
							{
								int connectorNo = orderEvent.Order.ConnectorNo;
								if (digitsByConnectorNo.TryGetValue(connectorNo, out var value) && providersByConnectorNo.TryGetValue(connectorNo, out var value2))
								{
									TradeVisualizerOrder tvo = new TradeVisualizerOrder(orderEvent.Order, value, value2.Symbol, -value2.CommissionPt);
									SafeInvoke(() =>
									{
										orders.Add(tvo);
										ordersSummary.AddOrder(tvo);
									});
								}
							}
							if (fsTrace != null)
							{
								byte[] traceChunk2 = orderEvent.Order.GetTraceChunk();
								SaveChunk(2, traceChunk2, fsTrace);
							}
							if (control.ViewChart)
							{
								queue.Enqueue(orderEvent.Order);
							}
						}
						else if (array[i] is OpportunityEvent opportunityEvent)
						{
							if (control.ViewOrders)
							{
								TradeVisualizerOpportunity tvo2 = new TradeVisualizerOpportunity(opportunityEvent.Opportunity);
								SafeInvoke(() =>
								{
									opportunities.Add(tvo2);
									opportunitySummary.AddOpportunity(tvo2);
								});
							}
							if (fsTrace != null)
							{
								byte[] traceChunk3 = opportunityEvent.Opportunity.GetTraceChunk();
								SaveChunk(2000, traceChunk3, fsTrace);
							}
							if (control.ViewChart)
							{
								queue3.Enqueue(opportunityEvent.Opportunity);
							}
						}
						else if (array[i] is TradeSignalEvent tradeSignalEvent)
						{
							if (control.ViewChart)
							{
								queue2.Enqueue(tradeSignalEvent.Signal);
							}
							if (fsTrace != null)
							{
								byte[] traceChunk4 = tradeSignalEvent.Signal.GetTraceChunk();
								SaveChunk(3, traceChunk4, fsTrace);
							}
						}
						else if (array[i] is TickEventWithConnector tickEventWithConnector)
						{
							if (fsTicks.TryGetValue(tickEventWithConnector.ConnectorNo, out var value3))
							{
								SaveChunk(100, tickEventWithConnector.GetTraceChunk(), value3);
							}
						}
						else if (array[i] is StopEvent)
						{
							flag = true;
						}
					}
					if (lastDiagnosticsEvent != null)
					{
						SafeInvoke(() =>
						{
							listener.ShowDiagnostics(lastDiagnosticsEvent.Diagnostics);
						});
					}
					if (list.Count > 0)
					{
						if (control.ViewChart)
						{
							DateTime currentTime = list[list.Count - 1].GetCurrentTime();
							ITradeVisualizerDiagnosticsData[] chartDataToShow = list.ToArray();
							List<TradeOrderInformation> chartPositionsToShow = new List<TradeOrderInformation>();
							List<TradeSignal> tradeSignalsToShow = new List<TradeSignal>();
							List<TradeOpportunityInformation> chartOpportunitiesToShow = new List<TradeOpportunityInformation>();
							while (queue.Count > 0)
							{
								TradeOrderInformation tradeOrderInformation = queue.Peek();
								if (tradeOrderInformation.CloseTime > currentTime || tradeOrderInformation.OpenTime > currentTime)
								{
									break;
								}
								chartPositionsToShow.Add(queue.Dequeue());
							}
							while (queue2.Count > 0 && !(queue2.Peek().Time > currentTime))
							{
								tradeSignalsToShow.Add(queue2.Dequeue());
							}
							while (queue3.Count > 0)
							{
								TradeOpportunityInformation tradeOpportunityInformation = queue3.Peek();
								if (tradeOpportunityInformation.CloseTime > currentTime || tradeOpportunityInformation.OpenTime > currentTime)
								{
									break;
								}
								chartOpportunitiesToShow.Add(queue3.Dequeue());
							}
							SafeInvoke(() =>
							{
								vmChart.BeginGlobalTransaction();
								listener.ShowChart(chartDataToShow, chartPositionsToShow.ToArray(), tradeSignalsToShow.ToArray(), chartOpportunitiesToShow.ToArray());
								vmChart.EndGlobalTransaction();
							});
						}
						if (control.ViewDebug)
						{
							ITradeVisualizerDebugData[] debugData = listener.GetDebug(list);
							SafeInvoke(() =>
							{
								ITradeVisualizerDebugData[] array2 = debugData;
								foreach (ITradeVisualizerDebugData item in array2)
								{
									debug.Add(item);
								}
							});
						}
						list.Clear();
					}
				}
				if (flag)
				{
					break;
				}
			}
			catch (Exception ex)
			{
				try
				{
					Serilog.Log.Error(ex, ex.Message);
					RobotLog.Write(tabModel?.Title, Serilog.Events.LogEventLevel.Error, $"[TradeVisualizer.ThreadProc] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
				}
				catch
				{
				}
			}
		}
		try
		{
			Interlocked.Exchange(ref fsTrace, null)?.Dispose();
		}
		catch (Exception exception)
		{
			Serilog.Log.Error(exception, "Failed to close visualizer trace");
		}
		foreach (KeyValuePair<int, FileStream> fsTick in fsTicks)
		{
			try
			{
				fsTick.Value.Flush();
				fsTick.Value.Close();
				fsTick.Value.Dispose();
			}
			catch
			{
			}
		}
		fsTicks.Clear();
		try
		{
			if (flag)
			{
				listener.OnStop();
			}
		}
		catch (Exception exception2)
		{
			Serilog.Log.Error(exception2, "Failed to notify visualizer listener on stop");
		}
		finally
		{
			threadStopped.Set();
		}
	}

	private void Log1(LogEvent le, Brush color)
	{
		string message = le.UtcTime.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "> " + le.Message + "\r\n";
		((DispatcherObject)Application.Current).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			try
			{
				Run run = new Run(message)
				{
					Tag = DateTime.UtcNow,
					Foreground = color
				};
				if (logControl.Inlines.Count == 0)
				{
					logControl.Inlines.Add(run);
				}
				else
				{
					logControl.Inlines.InsertBefore(logControl.Inlines.FirstInline, run);
				}
			}
			catch (Exception)
			{
			}
		}), Array.Empty<object>());
	}

	private void Log(LogEvent le, Brush color)
	{
		string message = le.UtcTime.ToString("yyyy.MM.dd HH:mm:ss.ffffff") + "> " + le.Message + "\r\n";
		Serilog.Events.LogEventLevel level = le.Level switch
		{
			LogEventLevel.Error => Serilog.Events.LogEventLevel.Error, 
			LogEventLevel.Warning => Serilog.Events.LogEventLevel.Warning, 
			_ => Serilog.Events.LogEventLevel.Information, 
		};
		try
		{
			RobotLog.Write(tabModel?.Title, level, le.Message);
		}
		catch
		{
		}
		SafeInvoke(() =>
		{
			Run run = new Run(message)
			{
				Tag = DateTime.UtcNow,
				Foreground = color
			};
			if (logControl.Inlines.Count == 0)
			{
				logControl.Inlines.Add(run);
			}
			else
			{
				logControl.Inlines.InsertBefore(logControl.Inlines.FirstInline, run);
			}
		});
	}

	public void SelectChart()
	{
		SelectTabItem(tiChart);
	}

	private void SelectTabItem(TabItem ti)
	{
		int num = tabs.Items.IndexOf(ti);
		if (num >= 0)
		{
			ti.IsSelected = true;
			tabs.SelectedIndex = num;
			tabs.SelectedItem = ti;
		}
	}

	private void DgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (dgOrders.SelectedValue is TradeVisualizerOrder tradeVisualizerOrder)
		{
			SelectTabItem(tiChart);
			vmChart.ShowDate(tradeVisualizerOrder.OpenTime);
			e.Handled = true;
		}
	}

	private void DgOpps_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (dgOpps.SelectedValue is TradeVisualizerOpportunity tradeVisualizerOpportunity)
		{
			SelectTabItem(tiChart);
			vmChart.ShowDate(tradeVisualizerOpportunity.OpenTime);
			e.Handled = true;
		}
	}

	private void DgDebug_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (dgDebug.SelectedValue is ITradeVisualizerDebugData tradeVisualizerDebugData)
		{
			SelectTabItem(tiChart);
			vmChart.ShowDate(tradeVisualizerDebugData.GetCurrentTime());
			e.Handled = true;
		}
	}

	private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		Clipboard.SetText(logControl.Text);
	}

	private void ShowHideCSVButton()
	{
		bool flag = tabs.SelectedItem == tiOrders || tabs.SelectedItem == tiOpps || tabs.SelectedItem == tiDebug;
		buSaveToCSV.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		ShowHideCSVButton();
	}

	private void BuSaveToCSV_Click(object sender, RoutedEventArgs e)
	{
		DataGrid dataGrid = null;
		IList list = null;
		if (tabs.SelectedItem == tiOrders)
		{
			dataGrid = dgOrders;
			list = orders;
		}
		if (tabs.SelectedItem == tiOpps)
		{
			dataGrid = dgOpps;
			list = opportunities;
		}
		if (tabs.SelectedItem == tiDebug)
		{
			dataGrid = dgDebug;
			list = debug;
		}
		if (dataGrid == null || list == null)
		{
			return;
		}
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".csv");
		try
		{
			Directory.CreateDirectory(text);
		}
		catch
		{
		}
		string text2 = Global.SaveFileDialog("CSV|*.csv", text);
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		CircularProgressBar element = new CircularProgressBar
		{
			Opacity = 0.5
		};
		rootGrid.Children.Add(element);
		DoEvents();
		StringBuilder stringBuilder = new StringBuilder();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		List<string> list4 = new List<string>();
		foreach (DataGridColumn column in dataGrid.Columns)
		{
			if (column is DataGridTextColumn { Binding: Binding binding } dataGridTextColumn)
			{
				list2.Add(dataGridTextColumn.Header.ToString());
				list3.Add(binding.Path.Path);
				string text3 = binding.StringFormat;
				if (text3 != null && text3.StartsWith("{0:"))
				{
					text3 = text3.Substring(3);
					string text4 = text3;
					text3 = text4.Substring(0, text4.Length - 1);
				}
				list4.Add(text3);
			}
		}
		stringBuilder.AppendLine(string.Join(';', list2));
		for (int i = 0; i < list.Count; i++)
		{
			object obj2 = list[i];
			if (obj2 == null || obj2 is TradeVisualizerOrderSeparator)
			{
				continue;
			}
			for (int j = 0; j < list3.Count; j++)
			{
				if (j > 0)
				{
					stringBuilder.Append(';');
				}
				object propertyValue = CsvResolver.GetPropertyValue(obj2, list3[j]);
				if (propertyValue is IFormattable formattable && list4[j] != null)
				{
					stringBuilder.Append(formattable.ToString(list4[j], CultureInfo.InvariantCulture));
				}
				else if (propertyValue != null)
				{
					stringBuilder.Append(propertyValue.ToString());
				}
			}
			stringBuilder.AppendLine();
			if ((i & 0xFFF) == 4095)
			{
				DoEvents();
			}
		}
		File.WriteAllText(text2, stringBuilder.ToString());
		rootGrid.Children.Remove(element);
	}

	public static void DoEvents()
	{
		((DispatcherObject)Application.Current).Dispatcher.Invoke((DispatcherPriority)4, (Delegate)(Action)(() =>
		{
		}));
	}}
