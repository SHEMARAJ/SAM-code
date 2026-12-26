using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Markup;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Services;

namespace Sam;

public partial class OrderTypeEditor : Window, IComponentConnector
{
	public OrderTypeBase OrderType { get; set; }

	public int PendingDistance { get; set; }

	public int PendingLifeTime { get; set; }

	public FillPolicyBase? Fill { get; set; }

	public OrderTypeEditor(OrderTypeBase orderType, int pendingDistance, int pendingLifetime, FillPolicyBase? fill)
	{
		InitializeComponent();
		OrderType = orderType;
		PendingDistance = pendingDistance;
		PendingLifeTime = pendingLifetime;
		Fill = fill;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		cbOrderType.Items.Add(Global.LanguageKey("locOrderTypeMarket"));
		cbOrderType.Items.Add(Global.LanguageKey("locOrderTypeLimit"));
		cbOrderType.Items.Add(Global.LanguageKey("locOrderTypeStop"));
		cbOrderType.SelectedIndex = (int)OrderType;
		tbPendingDistance.Text = PendingDistance.ToString();
		tbPendingLifetime.Text = PendingLifeTime.ToString();
		if (Fill.HasValue)
		{
			cbFill.Items.Add("FOK");
			cbFill.Items.Add("IOC");
			cbFill.Items.Add("FILL");
			cbFill.Items.Add("ANY");
			cbFill.SelectedIndex = (int)Fill.Value;
		}
		else
		{
			lbFill.Visibility = Visibility.Collapsed;
			cbFill.Visibility = Visibility.Collapsed;
		}
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuOk_Click(object sender, RoutedEventArgs e)
	{
		OrderType = (OrderTypeBase)cbOrderType.SelectedIndex;
		if (Fill.HasValue)
		{
			Fill = (FillPolicyBase)cbFill.SelectedIndex;
		}
		try
		{
			PendingLifeTime = int.Parse(tbPendingLifetime.Text);
		}
		catch
		{
		}
		try
		{
			PendingDistance = int.Parse(tbPendingDistance.Text);
		}
		catch
		{
		}
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
