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

public partial class EditorMT5EA : Window, IEditorBase<MT5EAConnectionModel>, IComponentConnector
{
	public MT5EAConnectionModel Model { get; set; }

	public void Construct(MT5EAConnectionModel source)
	{
		Model = new MT5EAConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorMT5EA()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "M5EA " + Global.LanguageKey("locDlgConnection");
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
