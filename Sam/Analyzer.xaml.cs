using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using Westernpips.WPF.Charts.Markets;

namespace Sam;

public partial class Analyzer : Window, IComponentConnector
{
	private readonly string path;

	private readonly byte[] tmp = new byte[8];

	public Analyzer(string path)
	{
		InitializeComponent();
		this.path = path;
	}

	private double ReadDouble(FileStream fs)
	{
		if (fs.Read(tmp, 0, 8) == 8)
		{
			return BitConverter.ToDouble(tmp, 0);
		}
		return 0.0;
	}

	private long ReadLong(FileStream fs)
	{
		if (fs.Read(tmp, 0, 8) == 8)
		{
			return BitConverter.ToInt64(tmp, 0);
		}
		return 0L;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "Analyzer - " + Path.GetFileNameWithoutExtension(Path.GetDirectoryName(path));
		chartGroup.Clear();
		chartGroup.Settings.ScaleDateFormat2 = "HH:mm:ss.ffffff";
		chartGroup.Settings.Foreground = Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue);
		chartGroup.Settings.Background = Color.FromRgb(0, 35, 68);
		chartGroup.Settings.NavigatorBackground = Color.FromRgb(0, 109, 197);
		chartGroup.Settings.NavigatorThumb = Color.FromRgb(32, 141, 229);
		chartGroup.Settings.TransparentPanel = Color.FromRgb(0, 35, 68);
		chartGroup.Settings.ChartBackground = Color.FromRgb(82, 187, 234);
		chartGroup.Settings.GridPen = Color.FromArgb(50, 0, 35, 68);
		chartGroup.Settings.MaximumItems = 10000;
		chartGroup.Settings.MaximumVisibleItems = 1000;
		List<DoubleTimeValue> list = new List<DoubleTimeValue>();
		List<DoubleTimeValue> list2 = new List<DoubleTimeValue>();
		List<DoubleTimeValue> list3 = new List<DoubleTimeValue>();
		List<DoubleTimeValue> list4 = new List<DoubleTimeValue>();
		List<DoubleTimeValue> list5 = new List<DoubleTimeValue>();
		List<DoubleTimeValue> list6 = new List<DoubleTimeValue>();
		ChartGroup.InternalChart internalChart = chartGroup.CreateChart("Price", autoscale: true, 1.0, 7);
		int doubleTimeFlowNo = internalChart.AddDoubleTimeFlow("FastBid", TimeFrame.Tick, Color.FromRgb(191, 215, 48), 2, fill: false);
		int doubleTimeFlowNo2 = internalChart.AddDoubleTimeFlow("SlowBid", TimeFrame.Tick, Color.FromArgb(100, 191, 215, 48), 2, fill: false);
		int doubleTimeFlowNo3 = internalChart.AddDoubleTimeFlow("FastAsk", TimeFrame.Tick, Color.FromRgb(212, 102, 0), 2, fill: false);
		int doubleTimeFlowNo4 = internalChart.AddDoubleTimeFlow("SlowAsk", TimeFrame.Tick, Color.FromArgb(100, 212, 215, 48), 2, fill: false);
		ChartGroup.InternalChart internalChart2 = chartGroup.CreateChart("Gap", autoscale: true, 1.0, 7);
		int doubleTimeFlowNo5 = internalChart2.AddDoubleTimeFlow("GapBuy", TimeFrame.Tick, Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue), 2, fill: false);
		int doubleTimeFlowNo6 = internalChart2.AddDoubleTimeFlow("GapSell", TimeFrame.Tick, Color.FromArgb(100, byte.MaxValue, byte.MaxValue, byte.MaxValue), 2, fill: false);
		using (FileStream fs = new FileStream(path, FileMode.Open))
		{
			while (true)
			{
				double value = ReadDouble(fs);
				double value2 = ReadDouble(fs);
				double value3 = ReadDouble(fs);
				double value4 = ReadDouble(fs);
				double value5 = ReadDouble(fs);
				double value6 = ReadDouble(fs);
				long num = ReadLong(fs);
				if (num == 0L)
				{
					break;
				}
				DateTime time = new DateTime(num);
				list.Add(new DoubleTimeValue(value, time));
				list2.Add(new DoubleTimeValue(value2, time));
				list3.Add(new DoubleTimeValue(value3, time));
				list4.Add(new DoubleTimeValue(value4, time));
				list5.Add(new DoubleTimeValue(value5, time));
				list6.Add(new DoubleTimeValue(value6, time));
			}
		}
		internalChart.AddDoubleTimeValuesTo(doubleTimeFlowNo, list.ToArray());
		internalChart.AddDoubleTimeValuesTo(doubleTimeFlowNo2, list3.ToArray());
		internalChart.AddDoubleTimeValuesTo(doubleTimeFlowNo3, list2.ToArray());
		internalChart.AddDoubleTimeValuesTo(doubleTimeFlowNo4, list4.ToArray());
		internalChart2.AddDoubleTimeValuesTo(doubleTimeFlowNo5, list5.ToArray());
		internalChart2.AddDoubleTimeValuesTo(doubleTimeFlowNo6, list6.ToArray());
	}}
