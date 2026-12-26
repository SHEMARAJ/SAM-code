using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Sam.Models;

namespace Sam;

public partial class TradeSchedulerControl : UserControl, IComponentConnector
{
	public bool ShowTitle { get; set; }

	public TradeSchedulerControl()
	{
		InitializeComponent();
	}

	private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if (DataContext is TabModel tm)
		{
			TradeSchedulerEditorDialog tradeSchedulerEditorDialog = new TradeSchedulerEditorDialog(tm);
			tradeSchedulerEditorDialog.Owner = Application.Current.MainWindow;
			tradeSchedulerEditorDialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
			tradeSchedulerEditorDialog.ShowDialog();
		}
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		tbTitle.Visibility = ((!ShowTitle) ? Visibility.Collapsed : Visibility.Visible);
	}
}
