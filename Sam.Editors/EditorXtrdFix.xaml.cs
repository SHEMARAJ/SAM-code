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

public partial class EditorXtrdFix : Window, IEditorBase<XtrdFixConnectionModel>, IComponentConnector
{
	public XtrdFixConnectionModel Model { get; set; }

	public void Construct(XtrdFixConnectionModel source)
	{
		Model = new XtrdFixConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorXtrdFix()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "XTRD FIX " + Global.LanguageKey("locDlgConnection");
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
			FileName = "https://docs.google.com/document/d/1XemmoVmZ62-AiClmtowKcFTi8peZhBammhoB9oj9YWg/edit?usp=sharing",
			UseShellExecute = true
		});
	}}
