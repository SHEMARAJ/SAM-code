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

public partial class EditorFastMatch : Window, IEditorBase<FastMatchConnectionModel>, IComponentConnector
{
	public FastMatchConnectionModel Model { get; set; }

	public void Construct(FastMatchConnectionModel source)
	{
		Model = new FastMatchConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorFastMatch()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "FASTMATCH " + Global.LanguageKey("locDlgConnection");
		cbType.Items.Add("TCP");
		cbType.Items.Add("UDP");
		cbType.SelectedIndex = ((Model.ConnectionType != FastMatchConnectionType.TCP) ? 1 : 0);
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		Model.ConnectionType = (FastMatchConnectionType)cbType.SelectedIndex;
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
