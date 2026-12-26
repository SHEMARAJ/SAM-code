using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;
using mtapi.mt5;

namespace Sam.Editors;

public partial class EditorMT5 : Window, IEditorBase<MT5ConnectionModel>, IComponentConnector
{
	public class IPData
	{
		public string ServerName { get; set; }

		public string ServerNameEx { get; set; }

		public string Address { get; set; }
	}

	public MT5ConnectionModel Model { get; set; }

	public void Construct(MT5ConnectionModel source)
	{
		Model = new MT5ConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorMT5()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "M5 " + Global.LanguageKey("locDlgConnection");
		analyze.Content = Global.LanguageKey("locAnalyze") + " servers.dat";
		ApplyCollectionView(new List<IPData>());
	}

	private void ApplyCollectionView(List<IPData> data)
	{
		list.ItemsSource = data;
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(list.ItemsSource);
		((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
		defaultView.Filter = RowFilter;
		defaultView.Refresh();
	}

	private bool RowFilter(object o)
	{
		if (o is IPData iPData)
		{
			try
			{
				bool flag = true;
				if (!string.IsNullOrEmpty(tbNameFilter.Text))
				{
					flag = iPData.ServerName.Contains(tbNameFilter.Text, StringComparison.InvariantCultureIgnoreCase);
				}
				if (!flag)
				{
					flag = iPData.ServerNameEx.Contains(tbNameFilter.Text, StringComparison.InvariantCultureIgnoreCase);
				}
				return flag;
			}
			catch
			{
			}
		}
		return false;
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

	private void Analyze_Click(object sender, RoutedEventArgs e)
	{
		string text = Global.OpenFileDialog("DAT|*.dat", Environment.GetFolderPath(Environment.SpecialFolder.MyComputer));
		if (!string.IsNullOrEmpty(text))
		{
			List<IPData> data = ScanDat(text);
			ApplyCollectionView(data);
		}
	}

	public static List<IPData> ScanDat(string fullPath)
	{
		List<IPData> list = new List<IPData>();
		try
		{
			Server[] array = MT5API.LoadServersDat(fullPath);
			foreach (Server server in array)
			{
				Access[] accesses = server.Accesses;
				foreach (Access access in accesses)
				{
					AddressRec[] addresses = access.Addresses;
					foreach (AddressRec addressRec in addresses)
					{
						IPData item = new IPData
						{
							ServerName = ((server.ServerInfoEx != null) ? server.ServerInfoEx.ServerName : ""),
							ServerNameEx = ((access.AccessRec != null) ? access.AccessRec.ServerName : ""),
							Address = addressRec.Address
						};
						list.Add(item);
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private void Scan_Click(object sender, RoutedEventArgs e)
	{
		List<IPData> list = new List<IPData>();
		List<Broker.Company> list2 = new List<Broker.Company>();
		try
		{
			IList<Broker.Company> collection = Broker.Search(tbScanName.Text);
			list2.AddRange(collection);
		}
		catch
		{
		}
		foreach (Broker.Company item in list2)
		{
			foreach (Broker.Result result in item.results)
			{
				foreach (string item2 in result.access)
				{
					list.Add(new IPData
					{
						ServerName = result.name,
						Address = item2
					});
				}
			}
		}
		ApplyCollectionView(list);
	}

	private void List_SelectionChanged_1(object sender, SelectionChangedEventArgs e)
	{
		if (list.SelectedValue is IPData iPData)
		{
			Model.Srv = iPData.Address;
		}
	}

	private void ApplyFilters_Click(object sender, RoutedEventArgs e)
	{
		CollectionViewSource.GetDefaultView(list.ItemsSource).Refresh();
	}}
