using System;
using System.CodeDom.Compiler;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Dsafa.WpfColorPicker;
using Westernpips.Private7;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class ProviderEditDialog : Window, IComponentConnector
{
	private readonly bool showInternalProviders;

	public bool isSlowProvider;

	public ProviderModel Model { get; private set; }

	public bool MarketOrdersOnly { get; set; }

	public ProviderEditDialog(ProviderModel model, bool showInternalProviders)
	{
		InitializeComponent();
		Model = model.EditClone();
		if (Model.OrderTypeClose == ProviderOrderType.TakeProfitFilter)
		{
			Model.OrderTypeClose = ProviderOrderType.TakeProfit;
			Model.CloseIgnoreWrongSideSignal = true;
		}
		this.showInternalProviders = showInternalProviders;
		DataContext = Model;
		providerControl.InitializeProviderControl(Model, showInternalProviders);
		providerControl.comboProvider.SelectionChanged += (object s, SelectionChangedEventArgs e) =>
		{
			UpdatePlacedTypeVisibility();
		};
	}

	private static bool IsMetatraderConnection(ConnectionModelBase connection)
	{
		if (connection is MT4ConnectionModel || connection is MT5ConnectionModel)
		{
			return true;
		}
		return false;
	}

	private void UpdatePlacedTypeVisibility()
	{
		bool flag = providerControl.comboProvider.SelectedValue is ConnectionModelBase connection && IsMetatraderConnection(connection);
		Visibility visibility = ((!((isSlowProvider && Model.Mode != ProviderMode.TicksFile) & flag)) ? Visibility.Hidden : Visibility.Visible);
		placedTypeBlock.Visibility = visibility;
		UpdateCommentVisibility();
	}

	private void UpdateCommentVisibility()
	{
		bool flag = cbPlacedType.SelectedIndex == 1;
		bool flag2 = (placedTypeBlock.Visibility == Visibility.Visible) & flag;
		commentBlock.Visibility = ((!flag2) ? Visibility.Hidden : Visibility.Visible);
		magicBlock.Visibility = ((!flag2) ? Visibility.Hidden : Visibility.Visible);
	}

	private void CbPlacedType_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		UpdateCommentVisibility();
	}

	private void CbOrderTypeOpen_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		UpdateOrderTypeVisibility();
	}

	private void CbOrderTypeClose_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		UpdateOrderTypeVisibility();
	}

	private void CbCloseDistanceMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (Model != null)
		{
			ProviderModel model = Model;
			model.CloseDistanceMode = cbCloseDistanceMode.SelectedIndex switch
			{
				1 => ProviderCloseDistanceMode.Gap, 
				2 => ProviderCloseDistanceMode.FastPrice, 
				_ => ProviderCloseDistanceMode.Manual, 
			};
			UpdateOrderTypeVisibility();
		}
	}

	private void UpdateOrderTypeVisibility()
	{
		bool flag = cbOrderTypeOpen.SelectedIndex == 0;
		bool flag2 = cbOrderTypeClose.SelectedIndex == 0;
		openSlippageBlock.Visibility = Visibility.Visible;
		openDistanceBlock.Visibility = (flag ? Visibility.Hidden : Visibility.Visible);
		openLifetimeBlock.Visibility = (flag ? Visibility.Hidden : Visibility.Visible);
		closeSlippageBlock.Visibility = (flag2 ? Visibility.Hidden : Visibility.Visible);
		bool flag3 = cbOrderTypeClose.SelectedIndex == 1 || cbOrderTypeClose.SelectedIndex == 3;
		closeDistanceModeBlock.Visibility = ((!flag3) ? Visibility.Hidden : Visibility.Visible);
		closeDistanceBlock.Visibility = ((flag2 || (flag3 && Model != null && Model.CloseDistanceMode != ProviderCloseDistanceMode.Manual)) ? Visibility.Hidden : Visibility.Visible);
		closeLifetimeBlock.Visibility = (flag2 ? Visibility.Hidden : Visibility.Visible);
		int selectedIndex = cbOrderTypeClose.SelectedIndex;
		bool flag4 = selectedIndex >= 1 && selectedIndex <= 3;
		closeIgnoreWrongSideBlock.Visibility = ((!flag4) ? Visibility.Hidden : Visibility.Visible);
	}

	private static ComboBoxItem ComboBoxItemWithTooltip(string text, string tooltip)
	{
		ComboBoxItem comboBoxItem = new ComboBoxItem
		{
			Content = text,
			ToolTip = new ToolTip
			{
				Content = new TextBlock
				{
					Text = tooltip,
					MaxWidth = 320.0,
					TextWrapping = TextWrapping.Wrap
				}
			}
		};
		ToolTipService.SetInitialShowDelay((DependencyObject)(object)comboBoxItem, 0);
		ToolTipService.SetShowDuration((DependencyObject)(object)comboBoxItem, 600000);
		return comboBoxItem;
	}

	private void FormatTicksPath()
	{
		string text = "";
		string symbol = "";
		string name = "";
		try
		{
			text = Path.GetFileName(Model.TicksPath);
			if (text != null && text.EndsWith(".v1.ticks"))
			{
				int num = text.IndexOf("____");
				if (num > 0)
				{
					int num2 = text.IndexOf("____", num + 4);
					if (num2 > num)
					{
						name = text.Substring(num + 4, num2 - num - 4);
						symbol = text.Substring(num2 + 4, text.Length - num2 - 4 - 9);
					}
				}
			}
			else if (text != null)
			{
				int num3 = text.IndexOf(" - ");
				if (num3 > 0)
				{
					int num4 = text.IndexOf("____", num3 + 3);
					if (num4 > num3)
					{
						name = text.Substring(num3 + 3, num4 - num3 - 3);
						symbol = text.Substring(num4 + 4, text.Length - num4 - 4 - 6);
					}
				}
			}
		}
		catch
		{
		}
		Model.Symbol = symbol;
		Model.Name = name;
		tbTicksPath.Text = text;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		if (MarketOrdersOnly)
		{
			Model.OrderTypeOpen = ProviderOrderType.Market;
			Model.OrderTypeClose = ProviderOrderType.Market;
			Model.CloseIgnoreWrongSideSignal = false;
		}
		providerControl.HideLotConfig();
		Visibility visibility = ((!isSlowProvider) ? Visibility.Hidden : Visibility.Visible);
		if (Model.Mode == ProviderMode.TicksFile)
		{
			providerControl.Visibility = Visibility.Hidden;
			fillPolicyBlock.Visibility = Visibility.Hidden;
			orderExecutionBlock.Visibility = Visibility.Hidden;
			tickFileEditor.Visibility = Visibility.Visible;
			FormatTicksPath();
		}
		else
		{
			providerControl.Visibility = Visibility.Visible;
			fillPolicyBlock.Visibility = visibility;
			orderExecutionBlock.Visibility = visibility;
			tickFileEditor.Visibility = Visibility.Hidden;
		}
		commissionBlock.Visibility = visibility;
		cbFill.Items.Add(ComboBoxItemWithTooltip("FOK", "Fill or Kill: request the entire volume immediately or cancel. Availability depends on the connector and broker."));
		cbFill.Items.Add(ComboBoxItemWithTooltip("IOC", "Immediate or Cancel: fill the available volume immediately and cancel the remainder. Availability depends on the connector and broker."));
		cbFill.Items.Add(ComboBoxItemWithTooltip("FILL", "Connector-specific fill policy. Its mapping and handling of unfilled volume depend on the connector and broker; it is not universally a Return policy."));
		cbFill.Items.Add(ComboBoxItemWithTooltip("ANY", "Use the connector's automatic or default fill policy. The resulting policy depends on the connector and broker."));
		cbFill.SelectedIndex = (int)Model.Fill;
		cbCloseDistanceMode.Items.Add(ComboBoxItemWithTooltip("Manual", "Use the saved Pending distance in points to calculate the Limit or TakeProfit closing price."));
		cbCloseDistanceMode.Items.Add(ComboBoxItemWithTooltip("Gap", "For Limit and TakeProfit closes, add the signed signal gap in points to the current closing quote instead of using Pending distance."));
		cbCloseDistanceMode.Items.Add(ComboBoxItemWithTooltip("Fast price", "For Limit and TakeProfit closes, use the strategy's fast bid for a buy position or fast ask for a sell position, rounded to symbol digits. A missing or invalid fast quote rejects the close; there is no manual-distance fallback. Forced market closes bypass this setting. StopLoss and TP/SL use manual Pending distance."));
		cbCloseDistanceMode.SelectedIndex = (int)Model.CloseDistanceMode;
		cbOrderTypeOpen.Items.Add(ComboBoxItemWithTooltip("Market", "Open at market after an opening signal."));
		cbOrderTypeOpen.Items.Add(ComboBoxItemWithTooltip("Limit", "Place a buy limit below the ask or a sell limit above the bid by Pending distance. An unfilled order is cancelled after Pending lifetime."));
		cbOrderTypeOpen.Items.Add(ComboBoxItemWithTooltip("Stop", "Place a buy stop above the ask or a sell stop below the bid by Pending distance. An unfilled order is cancelled after Pending lifetime."));
		cbOrderTypeClose.Items.Add(ComboBoxItemWithTooltip("Market", "Close at market when a close command is issued."));
		cbOrderTypeClose.Items.Add(ComboBoxItemWithTooltip("Limit", "Close with an opposite limit order on netting accounts; hedging accounts fall back to Market where required by the connector. Distance mode determines the price. If unfilled by Pending lifetime, the order is cancelled and the position remains open."));
		cbOrderTypeClose.Items.Add(ComboBoxItemWithTooltip("StopLoss", "Set a stop-loss level at Pending distance against the position. If the position is still open after Pending lifetime, the level is removed. Support depends on the connector."));
		cbOrderTypeClose.Items.Add(ComboBoxItemWithTooltip("TakeProfit", "Set a take-profit level on the profit side of the current closing quote. Distance mode determines the price. If the position is still open after Pending lifetime, the level is removed. Support depends on the connector."));
		cbOrderTypeClose.Items.Add(ComboBoxItemWithTooltip("TP/SL", "Use TakeProfit when the signed gap favors the position; otherwise use StopLoss. The level uses Pending distance and Pending lifetime. Execution and support depend on the connector."));
		if (MarketOrdersOnly)
		{
			while (cbOrderTypeOpen.Items.Count > 1)
			{
				cbOrderTypeOpen.Items.RemoveAt(1);
			}
			while (cbOrderTypeClose.Items.Count > 1)
			{
				cbOrderTypeClose.Items.RemoveAt(1);
			}
			cbOrderTypeOpen.IsEnabled = false;
			cbOrderTypeClose.IsEnabled = false;
		}
		ComboBox comboBox = cbOrderTypeOpen;
		comboBox.SelectedIndex = Model.OrderTypeOpen switch
		{
			ProviderOrderType.Market => 0, 
			ProviderOrderType.Limit => 1, 
			ProviderOrderType.Stop => 2, 
			_ => 0, 
		};
		comboBox = cbOrderTypeClose;
		comboBox.SelectedIndex = Model.OrderTypeClose switch
		{
			ProviderOrderType.Market => 0, 
			ProviderOrderType.Limit => 1, 
			ProviderOrderType.StopLoss => 2, 
			ProviderOrderType.TakeProfit => 3, 
			ProviderOrderType.TakeProfitStopLoss => 4, 
			_ => 0, 
		};
		cbCloseIgnoreWrongSide.Items.Add(ComboBoxItemWithTooltip("Off", "Do not filter close commands by the direction of the signal gap."));
		cbCloseIgnoreWrongSide.Items.Add(ComboBoxItemWithTooltip("On", "For Limit, StopLoss and TakeProfit closes, reject the close command unless the gap is positive for a buy position or negative for a sell position. A zero gap is also rejected. Forced market closes bypass this filter. Signal-driven hedge-leg closes are never rejected: when the gap opposes the position they switch to a StopLoss close at the pending distance instead."));
		cbCloseIgnoreWrongSide.SelectedIndex = (Model.CloseIgnoreWrongSideSignal ? 1 : 0);
		UpdateOrderTypeVisibility();
		cbPlacedType.Items.Add(ComboBoxItemWithTooltip("Manual", "Identify the order source as a manually placed terminal order for supported MT4/MT5 connectors."));
		cbPlacedType.Items.Add(ComboBoxItemWithTooltip("Expert", "Identify the order source as an Expert Advisor (EA). Enables the Comment setting."));
		comboBox = cbPlacedType;
		ProviderPlacedType placedType = Model.PlacedType;
		bool flag = (uint)(placedType - 2) <= 1u;
		comboBox.SelectedIndex = (int)((!flag) ? Model.PlacedType : ProviderPlacedType.Manual);
		UpdatePlacedTypeVisibility();
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		Model.Fill = (FillPolicy)cbFill.SelectedIndex;
		ProviderModel model = Model;
		model.OrderTypeOpen = cbOrderTypeOpen.SelectedIndex switch
		{
			0 => ProviderOrderType.Market, 
			1 => ProviderOrderType.Limit, 
			2 => ProviderOrderType.Stop, 
			_ => ProviderOrderType.Market, 
		};
		model = Model;
		model.OrderTypeClose = cbOrderTypeClose.SelectedIndex switch
		{
			0 => ProviderOrderType.Market, 
			1 => ProviderOrderType.Limit, 
			2 => ProviderOrderType.StopLoss, 
			3 => ProviderOrderType.TakeProfit, 
			4 => ProviderOrderType.TakeProfitStopLoss, 
			_ => ProviderOrderType.Market, 
		};
		Model.CloseIgnoreWrongSideSignal = cbCloseIgnoreWrongSide.SelectedIndex == 1;
		ProviderModel model2 = Model;
		ProviderPlacedType placedType = ((cbPlacedType.SelectedIndex == 1) ? ProviderPlacedType.Expert : ProviderPlacedType.Manual);
		model2.PlacedType = placedType;
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void Border_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		ColorPickerDialog colorPickerDialog = new ColorPickerDialog(Model.BidColor)
		{
			Owner = this
		};
		bool? flag = colorPickerDialog.ShowDialog();
		if (flag.HasValue && flag.Value)
		{
			Model.BidColor = colorPickerDialog.Color;
		}
	}

	private void Border_MouseLeftButtonUpAsk(object sender, MouseButtonEventArgs e)
	{
		ColorPickerDialog colorPickerDialog = new ColorPickerDialog(Model.AskColor)
		{
			Owner = this
		};
		if (colorPickerDialog.ShowDialog() == true)
		{
			Model.AskColor = colorPickerDialog.Color;
		}
	}

	public static void AddProvider(TabModel parentModel, ObservableCollection<ProviderModel> destination, string destinationName, int maxCount, bool showInternalProviders, ProviderMode mode, bool isSlowProvider, bool marketOrdersOnly = false)
	{
		if (destination.Count >= maxCount)
		{
			MessageWindow messageWindow = new MessageWindow($"Maximum count of {destinationName} providers is {maxCount}", MessageWindowType.Information);
			messageWindow.Owner = Application.Current.MainWindow;
			messageWindow.ShowDialog();
			return;
		}
		Color color = Color.FromRgb((byte)Random.Shared.Next(64, 256), (byte)Random.Shared.Next(64, 256), (byte)Random.Shared.Next(64, 256));
		if (isSlowProvider)
		{
			color = destination.Count switch
			{
				0 => Colors.Yellow, 
				1 => Colors.Orange, 
				_ => color, 
			};
		}
		else if (destination == parentModel.FastProviders)
		{
			color = destination.Count switch
			{
				0 => Colors.Red, 
				1 => Colors.Blue, 
				2 => Colors.Green, 
				3 => Colors.Black, 
				4 => Colors.Pink, 
				_ => color, 
			};
		}
		ProviderModel providerModel = new ProviderModel
		{
			Mode = mode,
			BidColor = color,
			AskColor = color
		};
		if (destination == parentModel.FastProviders)
		{
			providerModel.BidWidth = 3;
			providerModel.AskWidth = 3;
		}
		ProviderEditDialog providerEditDialog = new ProviderEditDialog(providerModel, showInternalProviders)
		{
			Owner = Application.Current.MainWindow,
			isSlowProvider = isSlowProvider,
			MarketOrdersOnly = marketOrdersOnly
		};
		if (providerEditDialog.ShowDialog() == true)
		{
			providerEditDialog.Model.Parent = parentModel;
			destination.Add(providerEditDialog.Model);
		}
	}

	private void BuOpenTickFile_Click(object sender, RoutedEventArgs e)
	{
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".traces");
		Directory.CreateDirectory(text);
		if (!string.IsNullOrEmpty(Global.LastTicksFolder))
		{
			text = Global.LastTicksFolder;
		}
		string text2 = Global.OpenFileDialog("Ticks|*.ticks", text);
		if (!string.IsNullOrEmpty(text2))
		{
			Model.TicksPath = text2;
			Global.LastTicksFolder = Path.GetDirectoryName(text2);
			FormatTicksPath();
		}
	}}
