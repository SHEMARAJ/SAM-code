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

public partial class EditorCboeItchFix : Window, IEditorBase<CboeItchFixConnectionModel>, IComponentConnector
{
	public CboeItchFixConnectionModel Model { get; set; }

	public void Construct(CboeItchFixConnectionModel source)
	{
		Model = new CboeItchFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorCboeItchFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "CBOE ITCH FIX " + Global.LanguageKey("locDlgConnection");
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
	}}
