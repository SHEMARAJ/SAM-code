using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Windows;
using System.Windows.Markup;
using Sam.Models;

namespace Sam;

public partial class SchedulerPeriodEditorDialog : Window, IComponentConnector
{
	public SchedulerPeriodModel Period { get; } = new SchedulerPeriodModel();

	public SchedulerPeriodEditorDialog(SchedulerPeriodModel source)
	{
		InitializeComponent();
		Period.From(source);
		DataContext = Period;
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
