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

public partial class EditorMatchTradeFix : Window, IEditorBase<MatchTradeFixConnectionModel>, IComponentConnector
{
	public MatchTradeFixConnectionModel Model { get; set; }

	public void Construct(MatchTradeFixConnectionModel source)
	{
		Model = new MatchTradeFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorMatchTradeFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "MATCHTRADE FIX " + Global.LanguageKey("locDlgConnection");
		tAccount.Text = Global.LanguageKey("locAccount");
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
