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

public partial class EditorFortexFix : Window, IEditorBase<FortexFixConnectionModel>, IComponentConnector
{
	public FortexFixConnectionModel Model { get; set; }

	public void Construct(FortexFixConnectionModel source)
	{
		Model = new FortexFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorFortexFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "FORTEX FIX " + Global.LanguageKey("locDlgConnection");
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
		if (string.IsNullOrWhiteSpace(Model.Account))
		{
			MessageWindow messageWindow = new MessageWindow("Account is required", MessageWindowType.Error);
			messageWindow.Owner = this;
			messageWindow.ShowDialog();
		}
		else
		{
			DialogResult = true;
		}
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
