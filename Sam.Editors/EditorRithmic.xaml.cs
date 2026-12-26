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

public partial class EditorRithmic : Window, IEditorBase<RithmicConnectionModel>, IComponentConnector
{
	public RithmicConnectionModel Model { get; set; }

	public void Construct(RithmicConnectionModel source)
	{
		Model = new RithmicConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorRithmic()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "RITHMIC " + Global.LanguageKey("locDlgConnection");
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
