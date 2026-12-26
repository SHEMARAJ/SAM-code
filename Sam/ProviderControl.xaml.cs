using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class ProviderControl : UserControl, IComponentConnector
{
	private ProviderModel model;

	public ProviderControl()
	{
		InitializeComponent();
	}

	public void HideLotConfig()
	{
		labelLotStep.Visibility = Visibility.Hidden;
		labelMinLot.Visibility = Visibility.Hidden;
		editLotStep.Visibility = Visibility.Hidden;
		editMinLot.Visibility = Visibility.Hidden;
		Grid.SetColumnSpan(comboProvider, 10);
	}

	public void InitializeProviderControl(ProviderModel model, bool showInternalProviders)
	{
		this.model = model;
		DataContext = model;
		comboProvider.DisplayMemberPath = "Name";
		IEnumerable<ConnectionModelBase> enumerable;
		if (!showInternalProviders)
		{
			IEnumerable<ConnectionModelBase> connections = State.ConnectionsConfig.Connections;
			enumerable = connections;
		}
		else
		{
			enumerable = State.FastFeeds.Concat(State.ConnectionsConfig.Connections);
		}
		IEnumerable<ConnectionModelBase> enumerable2 = enumerable;
		comboProvider.ItemsSource = enumerable2;
		ConnectionModelBase connectionModelBase = enumerable2.FirstOrDefault((ConnectionModelBase x) => x.Name == model.Name);
		if (connectionModelBase != null)
		{
			comboProvider.SelectedValue = connectionModelBase;
		}
		else
		{
			comboProvider.SelectedIndex = 0;
		}
		ProviderChanged();
	}

	private void ComboProvider_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		ProviderChanged();
	}

	private void ComboSymbol_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		SymbolChanged();
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
		if (comboProvider.SelectedValue == null)
		{
			comboProvider.SelectedValue = cm;
		}
		else
		{
			ProviderChanged();
		}
	}

	private void ProviderChanged()
	{
		if (comboProvider.SelectedValue is ConnectionModelBase connectionModelBase)
		{
			model.Name = connectionModelBase.Name;
			List<AllowedInstrument> allowedInstruments = State.GetAllowedInstruments(connectionModelBase.GetBrokerCode());
			if (allowedInstruments.Count > 0)
			{
				comboSymbol.Visibility = Visibility.Visible;
				editSymbol.Visibility = Visibility.Collapsed;
				comboSymbol.ItemsSource = allowedInstruments;
				comboSymbol.DisplayMemberPath = "Name";
				AllowedInstrument allowedInstrument = allowedInstruments.FirstOrDefault((AllowedInstrument x) => x.Id == model.Symbol || x.Name == model.Symbol);
				if (allowedInstrument != null)
				{
					comboSymbol.SelectedValue = allowedInstrument;
				}
				else
				{
					comboSymbol.SelectedIndex = 0;
				}
			}
			else
			{
				comboSymbol.Visibility = Visibility.Collapsed;
				editSymbol.Visibility = Visibility.Visible;
				comboSymbol.ItemsSource = null;
				comboSymbol.SelectedValue = null;
			}
		}
		Grid.SetColumnSpan(comboSymbol, 10);
		Grid.SetColumnSpan(editSymbol, 10);
		SymbolChanged();
	}

	private void SymbolChanged()
	{
		if (comboSymbol.SelectedValue is AllowedInstrument)
		{
			model.Symbol = (comboSymbol.SelectedValue as AllowedInstrument).Id;
		}
	}}
