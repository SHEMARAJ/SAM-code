using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;

namespace Sam.Editors;

public partial class EditorCTraderFix : Window, IEditorBase<CTraderFixConnectionModel>, IComponentConnector
{
	public CTraderFixConnectionModel Model { get; set; }

	public void Construct(CTraderFixConnectionModel source)
	{
		Model = new CTraderFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorCTraderFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "CTRADER FIX " + Global.LanguageKey("locDlgConnection");
		tLoginQuote.Text = Global.LanguageKey("locLogin") + " Quote";
		tPasswordQuote.Text = Global.LanguageKey("locPassword") + " Quote";
		tLoginTrade.Text = Global.LanguageKey("locLogin") + " Trade";
		tPasswordTrade.Text = Global.LanguageKey("locPassword") + " Trade";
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
	}

	private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		Process.Start(new ProcessStartInfo
		{
			FileName = "https://docs.google.com/document/d/15mn5fae-PHg7at6DJGRQ1YLp02smIUcTAGfb1oqcxT8/edit?usp=sharing",
			UseShellExecute = true
		});
	}}
