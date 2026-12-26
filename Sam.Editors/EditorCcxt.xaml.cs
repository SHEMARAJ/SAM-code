using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;

namespace Sam.Editors;

public partial class EditorCcxt : Window, IEditorBase<CcxtConnectionModel>, IComponentConnector
{
	public CcxtConnectionModel Model { get; set; }

	public void Construct(CcxtConnectionModel source)
	{
		Model = new CcxtConnectionModel();
		Model.From(source);
		Model.TradeTypesSource = Enum.GetValues<CryptoTradeType>().ToList();
		InitializeComponent();
		List<CcxtExchangeList.ExchangeInfo> exchanges = CcxtExchangeList.GetExchanges();
		ComboBox comboBox = (ComboBox)FindName("cbExchange");
		comboBox.ItemsSource = exchanges;
		if (string.IsNullOrEmpty(Model.ExchangeId))
		{
			Model.ExchangeId = exchanges.FirstOrDefault()?.Id;
		}
		else
		{
			comboBox.Visibility = Visibility.Collapsed;
		}
		DataContext = Model;
	}

	public EditorCcxt()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = CcxtExchangeList.DisplayName(Model.ExchangeId) + " " + Global.LanguageKey("locDlgConnection");
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(Model.Password) || string.IsNullOrWhiteSpace(Model.Account))
		{
			MessageWindow.Show("API Key and API Secret are required.", MessageWindowType.Error);
			return;
		}
		if (string.IsNullOrWhiteSpace(Model.Name))
		{
			Model.Name = CcxtExchangeList.DisplayName(Model.ExchangeId) + " " + Model.TradeType;
		}
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}}
