using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Sam;

public partial class AlgoTradeControl : UserControl, IComponentConnector
{
	public SignalsControl SignalsControl = new SignalsControl();

	public AlgoTradeControl()
	{
		InitializeComponent();
	}

	private void BuSignalLong_Click(object sender, RoutedEventArgs e)
	{
		SignalsControl.OnSignalLong();
	}

	private void BuSingalShort_Click(object sender, RoutedEventArgs e)
	{
		SignalsControl.OnSignalShort();
	}

	private void BuSignalClose_Click(object sender, RoutedEventArgs e)
	{
		SignalsControl.OnSignalClose();
	}}
