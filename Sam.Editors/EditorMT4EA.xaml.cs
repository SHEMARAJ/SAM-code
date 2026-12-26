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

public partial class EditorMT4EA : Window, IEditorBase<MT4EAConnectionModel>, IComponentConnector
{
	public MT4EAConnectionModel Model { get; set; }

	public void Construct(MT4EAConnectionModel source)
	{
		Model = new MT4EAConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorMT4EA()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "M4EA " + Global.LanguageKey("locDlgConnection");
		if (!string.IsNullOrEmpty(Model?.Name) && Model.Name.Contains("MT4"))
		{
			Model.Name = Model.Name.Replace("MT4", "M4");
		}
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
