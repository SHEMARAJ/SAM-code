using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Windows;
using System.Windows.Markup;
using Sam.Models;

namespace Sam;

public partial class NewsEventEditorDialog : Window, IComponentConnector
{
	public NewsEventModel Event { get; } = new NewsEventModel();

	public NewsEventEditorDialog(NewsEventModel source)
	{
		InitializeComponent();
		Event.From(source);
		DataContext = Event;
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
