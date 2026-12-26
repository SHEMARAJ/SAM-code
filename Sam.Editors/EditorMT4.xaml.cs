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
using TradingAPI.MT4Server;
using Sam.Connectors;
using Sam.Connectors.Models;
using Sam.Services;

namespace Sam.Editors;

public partial class EditorMT4 : Window, IEditorBase<MT4ConnectionModel>, IComponentConnector
{
	public class IPData
	{
		public string ServerName { get; set; }

		public string ServerNameEx { get; set; }

		public string Address { get; set; }
	}

	public MT4ConnectionModel Model { get; set; }

	public void Construct(MT4ConnectionModel source)
	{
		Model = new MT4ConnectionModel();
		Model.From(source);
		DataContext = Model;
	}

	public EditorMT4()
	{
		InitializeComponent();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = "M4 " + Global.LanguageKey("locDlgConnection");
		analyze.Content = Global.LanguageKey("locAnalyze") + " *.srv(*.ini)";
		if (!string.IsNullOrEmpty(Model?.Name) && Model.Name.Contains("MT4"))
		{
			Model.Name = Model.Name.Replace("MT4", "M4");
		}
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
		string text = Global.OpenFileDialog("SRV(INI)|*.srv;*.ini", Environment.GetFolderPath(Environment.SpecialFolder.MyComputer));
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
			MainServer mainServer = QuoteClient.LoadSrv(fullPath, out var srvList);
			if (srvList != null && srvList.Length != 0)
			{
				Server[] array = srvList;
				for (int i = 0; i < array.Length; i++)
				{
					Server server = array[i];
					list.Add(new IPData
					{
						ServerName = (mainServer.name ?? ""),
						ServerNameEx = (server.Description ?? ""),
						Address = $"{server.Host}:{server.Port}"
					});
				}
			}
			else
			{
				foreach (KeyValuePair<MainServer, Server[]> item in QuoteClient.LoadServersIni(fullPath))
				{
					Server[] array = item.Value;
					for (int i = 0; i < array.Length; i++)
					{
						Server server2 = array[i];
						list.Add(new IPData
						{
							ServerName = (item.Key.name ?? ""),
							ServerNameEx = (server2.Description ?? ""),
							Address = $"{server2.Host}:{server2.Port}"
						});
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
			Model.Server = iPData.Address;
		}
	}

	private void ApplyFilters_Click(object sender, RoutedEventArgs e)
	{
		CollectionViewSource.GetDefaultView(list.ItemsSource).Refresh();
	}}
