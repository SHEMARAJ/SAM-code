using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Sam.Models;

namespace Sam;

public partial class ProviderDescription : UserControl, IComponentConnector
{
	public bool ShowInternalProviders { get; set; }

	public bool IsSlowProvider { get; set; }

	public bool MarketOrdersOnly { get; set; }

	public ProviderDescription()
	{
		InitializeComponent();
	}

	private void BuDeleteProvider_Click(object sender, RoutedEventArgs e)
	{
		if (DataContext is ProviderModel providerModel && new MessageWindow("Are you sure want to disconnect\r\n" + providerModel.Name + "\r\nconnector?", MessageWindowType.Question).ShowDialog() == true)
		{
			providerModel.Parent.Providers.Remove(providerModel);
			providerModel.Parent.FastProviders.Remove(providerModel);
			providerModel.Parent.SlowProviders.Remove(providerModel);
		}
	}

	private void BuEditProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderModel providerModel = DataContext as ProviderModel;
		ProviderEditDialog providerEditDialog = new ProviderEditDialog(providerModel, ShowInternalProviders)
		{
			Owner = Application.Current.MainWindow,
			isSlowProvider = IsSlowProvider,
			MarketOrdersOnly = MarketOrdersOnly
		};
		if (providerEditDialog.ShowDialog() == true)
		{
			providerModel.EditFrom(providerEditDialog.Model);
		}
	}
}
