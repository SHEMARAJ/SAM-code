using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class SelectConnectorDialog : Window, IComponentConnector
{
	public class ConnectorRow
	{
		public bool IsSeparator { get; set; }

		public string DisplayText { get; set; }

		public ConnectionModelBase Connector { get; set; }

		public string BrokerDisplayName => DisplayText;
	}

	private List<(ConnectionModelBase Connector, ConnectorType Group)> allItems;

	private readonly Dictionary<string, Button> filterButtons = new Dictionary<string, Button>();

	private string activeFilter = "All";

	private bool searching;

	private static readonly Brush normalBrush = new SolidColorBrush(Color.FromRgb(0, 35, 68));

	private static readonly Brush hoverBrush = new SolidColorBrush(Color.FromRgb(239, 247, 128));

	private static readonly Brush activeBrush = Brushes.White;

	public ConnectionModelBase SelectedConnector { get; private set; }

	public SelectConnectorDialog()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		allItems = new List<(ConnectionModelBase, ConnectorType)>();
		foreach (var (connectorType2, list2) in State.ConnectorTypesLicensing)
		{
			if (connectorType2 == ConnectorType.FastFeed)
			{
				continue;
			}
			foreach (Type item2 in list2)
			{
				if (connectorType2 == ConnectorType.Crypto && item2 == typeof(CcxtConnectionModel))
				{
					foreach (CcxtExchangeList.ExchangeInfo exchange in CcxtExchangeList.GetExchanges())
					{
						CcxtConnectionModel item = new CcxtConnectionModel
						{
							ExchangeId = exchange.Id
						};
						allItems.Add((item, connectorType2));
					}
				}
				else
				{
					allItems.Add((Activator.CreateInstance(item2) as ConnectionModelBase, connectorType2));
				}
			}
		}
		BuildFilterBar();
		HighlightActiveFilter("All");
		ApplyFilter("All");
	}

	private void BuildFilterBar()
	{
		string[] array = new string[5] { "All", "M Connectors", "Fix", "Crypto", "Others" };
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		string[] array2 = array;
		foreach (string text in array2)
		{
			Button button = new Button
			{
				Content = text,
				Tag = text,
				Margin = new Thickness(0.0, 0.0, 4.0, 0.0),
				Padding = new Thickness(8.0, 2.0, 8.0, 2.0),
				FontSize = 14.0
			};
			button.Click += FilterButton_Click;
			button.MouseEnter += FilterButton_MouseEnter;
			button.MouseLeave += FilterButton_MouseLeave;
			filterButtons[text] = button;
			stackPanel.Children.Add(button);
		}
		filterBar.Children.Clear();
		filterBar.Children.Add(stackPanel);
	}

	private void HighlightActiveFilter(string filter)
	{
		activeFilter = filter;
		foreach (var (text2, button2) in filterButtons)
		{
			if (!button2.IsMouseOver || !(text2 != activeFilter))
			{
				button2.Foreground = ((text2 == activeFilter) ? activeBrush : normalBrush);
			}
		}
	}

	private void FilterButton_MouseEnter(object sender, MouseEventArgs e)
	{
		if (sender is Button { Tag: string tag } button && tag != activeFilter)
		{
			button.Foreground = hoverBrush;
		}
	}

	private void FilterButton_MouseLeave(object sender, MouseEventArgs e)
	{
		if (sender is Button { Tag: string tag } button && tag != activeFilter)
		{
			button.Foreground = normalBrush;
		}
	}

	private void FilterButton_Click(object sender, RoutedEventArgs e)
	{
		if (sender is Button { Tag: string tag })
		{
			searching = false;
			HighlightActiveFilter(tag);
			ApplyFilter(tag);
		}
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (IsLoaded)
		{
			tbSearchHint.Visibility = ((!string.IsNullOrEmpty(tbSearch.Text)) ? Visibility.Collapsed : Visibility.Visible);
			if (!string.IsNullOrEmpty(tbSearch.Text) && activeFilter != "All")
			{
				searching = true;
				HighlightActiveFilter("All");
			}
			ApplyFilter((searching || !string.IsNullOrEmpty(tbSearch.Text)) ? "All" : activeFilter);
		}
	}

	private void ApplyFilter(string filter)
	{
		string text = tbSearch?.Text?.Trim() ?? string.Empty;
		List<ConnectorRow> list = new List<ConnectorRow>();
		if (filter == "All")
		{
			ConnectorType? connectorType = null;
			foreach (var (connector, connectorType2) in allItems)
			{
				if (string.IsNullOrEmpty(text) || MatchSearch(connector, text))
				{
					if (connectorType != connectorType2)
					{
						list.Add(new ConnectorRow
						{
							IsSeparator = true,
							DisplayText = GroupTitle(connectorType2)
						});
						connectorType = connectorType2;
					}
					list.Add(new ConnectorRow
					{
						Connector = connector,
						DisplayText = RowText(connector)
					});
				}
			}
		}
		else
		{
			foreach (var allItem in allItems)
			{
				var (connector2, _) = allItem;
				if (MatchesFilter(allItem.Group, filter) && (string.IsNullOrEmpty(text) || MatchSearch(connector2, text)))
				{
					list.Add(new ConnectorRow
					{
						Connector = connector2,
						DisplayText = RowText(connector2)
					});
				}
			}
		}
		dgConnectors.ItemsSource = list;
	}

	private static bool MatchSearch(ConnectionModelBase connector, string search)
	{
		return RowText(connector)?.Contains(search, StringComparison.InvariantCultureIgnoreCase) ?? false;
	}

	private static bool MatchesFilter(ConnectorType group, string filter)
	{
		return filter switch
		{
			"M Connectors" => group == ConnectorType.Metatrader, 
			"Fix" => group == ConnectorType.FIX, 
			"Crypto" => group == ConnectorType.Crypto, 
			"Others" => group == ConnectorType.Others, 
			_ => true, 
		};
	}

	private static string GroupTitle(ConnectorType group)
	{
		return group switch
		{
			ConnectorType.Metatrader => "M Connectors", 
			ConnectorType.FIX => "Fix", 
			ConnectorType.Crypto => "Crypto", 
			ConnectorType.Others => "Others", 
			_ => group.ToString(), 
		};
	}

	private static string RowText(ConnectionModelBase connector)
	{
		if (!(connector is CcxtConnectionModel ccxtConnectionModel))
		{
			return connector.BrokerDisplayName;
		}
		return CcxtExchangeList.DisplayName(ccxtConnectionModel.ExchangeId);
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		SelectedConnector = (dgConnectors.SelectedItem as ConnectorRow)?.Connector;
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		SelectedConnector = null;
		DialogResult = false;
	}

	private void Connectors_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		SelectedConnector = (dgConnectors.SelectedItem as ConnectorRow)?.Connector;
		DialogResult = true;
	}}
