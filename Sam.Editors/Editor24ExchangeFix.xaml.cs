using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;

namespace Sam.Editors;

public partial class Editor24ExchangeFix : Window, IEditorBase<Exchange24FixConnectionModel>, IComponentConnector
{
	public Exchange24FixConnectionModel Model { get; set; }

	public void Construct(Exchange24FixConnectionModel source)
	{
		Model = new Exchange24FixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public Editor24ExchangeFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "24EXCHANGE FIX " + Global.LanguageKey("locDlgConnection");
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
