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

public partial class EditorDukasFix : Window, IEditorBase<DukasFixConnectionModel>, IComponentConnector
{
	public DukasFixConnectionModel Model { get; set; }

	public void Construct(DukasFixConnectionModel source)
	{
		Model = new DukasFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorDukasFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "DUKAS FIX " + Global.LanguageKey("locDlgConnection");
		tLoginQuote.Text = Global.LanguageKey("locLogin");
		tPasswordQuote.Text = Global.LanguageKey("locPassword");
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
