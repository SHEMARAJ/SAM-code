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

public partial class EditorSaxoAPI : Window, IEditorBase<SaxoAPIConnectionModel>, IComponentConnector
{
	public SaxoAPIConnectionModel Model { get; set; }

	public void Construct(SaxoAPIConnectionModel source)
	{
		Model = new SaxoAPIConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorSaxoAPI()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "SAXO API " + Global.LanguageKey("locDlgConnection");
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
