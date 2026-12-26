using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Sam;

public partial class Dashboard : UserControl, IComponentConnector
{
	private bool wasFirstLoad;

	private bool loaded;

	private int selectedIndex;

	public Dashboard()
	{
		InitializeComponent();
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		if (!wasFirstLoad)
		{
			wasFirstLoad = true;
			tabs.SelectionChanged += Tabs_SelectionChanged;
		}
		loaded = true;
		tabs.SelectedIndex = selectedIndex;
	}

	private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (loaded)
		{
			selectedIndex = tabs.SelectedIndex;
		}
	}

	private void UserControl_Unloaded(object sender, RoutedEventArgs e)
	{
		loaded = false;
	}
}
