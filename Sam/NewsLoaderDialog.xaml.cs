using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using Sam.Models;

namespace Sam;

public partial class NewsLoaderDialog : Window, IComponentConnector
{
	public class WebEvent
	{
		[JsonPropertyName("title")]
		public string Title { get; set; }

		[JsonPropertyName("currency")]
		public string Currency { get; set; }

		[JsonPropertyName("date")]
		public DateTime Date { get; set; }

		[JsonPropertyName("impact")]
		public string Impact { get; set; }
	}

	private class EventsFilterModel(bool high, bool medium, bool low)
	{
		public bool High { get; } = high;

		public bool Medium { get; } = medium;

		public bool Low { get; } = low;

		public List<string> Currencies { get; } = new List<string>();

		public bool EventsFilter(object @event)
		{
			if (@event is NewsEventModel newsEventModel)
			{
				if (newsEventModel.Impact == NewsImpact.High && !High)
				{
					return false;
				}
				if (newsEventModel.Impact == NewsImpact.Medium && !Medium)
				{
					return false;
				}
				if (newsEventModel.Impact == NewsImpact.Low && !Low)
				{
					return false;
				}
				return Currencies.Contains(newsEventModel.Currency);
			}
			return false;
		}
	}

	private readonly CancellationTokenSource cts = new CancellationTokenSource();

	private static JsonSerializerOptions jsonOptionsForWebEvents = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase
	};

	private EventsFilterModel filters = new EventsFilterModel(high: true, medium: false, low: false);

	public List<NewsEventModel> SelectedEvents { get; } = new List<NewsEventModel>();

	public NewsLoaderDialog()
	{
		InitializeComponent();
	}

	private async void Window_Loaded(object sender, RoutedEventArgs e)
	{
		cbHigh.IsChecked = true;
		cbMedium.IsChecked = false;
		cbLow.IsChecked = false;
		cbAud.IsChecked = false;
		cbCad.IsChecked = false;
		cbChf.IsChecked = false;
		cbCny.IsChecked = false;
		cbEur.IsChecked = false;
		cbGbp.IsChecked = false;
		cbJpy.IsChecked = false;
		cbNzd.IsChecked = false;
		cbUsd.IsChecked = true;
		await DownloadEvents().ConfigureAwait(continueOnCapturedContext: true);
	}

	private void BuAccept_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		cts.Cancel();
		cts.Dispose();
	}

	private async Task DownloadEvents()
	{
		busyIndicator.Visibility = Visibility.Visible;
		buRefresh.IsEnabled = false;
		List<NewsEventModel> allEvents = new List<NewsEventModel>();
		try
		{
			using HttpClient client = new HttpClient();
			WebEvent[] array = JsonSerializer.Deserialize<WebEvent[]>(await client.GetStringAsync("http://185.38.148.39:8081/api/v1/News", cts.Token).ConfigureAwait(continueOnCapturedContext: false), jsonOptionsForWebEvents);
			foreach (WebEvent webEvent in array)
			{
				if (Enum.TryParse<NewsImpact>(webEvent.Impact, out var result))
				{
					DateTime dateTime = webEvent.Date.ToUniversalTime();
					if (dateTime > DateTime.UtcNow)
					{
						NewsEventModel item = new NewsEventModel
						{
							Title = webEvent.Title,
							Currency = webEvent.Currency.ToUpperInvariant(),
							Impact = result,
							UtcTime = dateTime,
							StartBeforeInSeconds = 30,
							CloseAllAfterInSeconds = 840,
							FinishAfterInSeconds = 900
						};
						allEvents.Add(item);
					}
				}
			}
		}
		catch
		{
		}
		busyIndicator.Visibility = Visibility.Hidden;
		buRefresh.IsEnabled = true;
		filters = new EventsFilterModel(cbHigh.IsChecked == true, cbMedium.IsChecked == true, cbLow.IsChecked == true);
		if (cbAud.IsChecked == true)
		{
			filters.Currencies.Add("AUD");
		}
		if (cbCad.IsChecked == true)
		{
			filters.Currencies.Add("CAD");
		}
		if (cbChf.IsChecked == true)
		{
			filters.Currencies.Add("CHF");
		}
		if (cbCny.IsChecked == true)
		{
			filters.Currencies.Add("CNY");
		}
		if (cbEur.IsChecked == true)
		{
			filters.Currencies.Add("EUR");
		}
		if (cbGbp.IsChecked == true)
		{
			filters.Currencies.Add("GBP");
		}
		if (cbJpy.IsChecked == true)
		{
			filters.Currencies.Add("JPY");
		}
		if (cbNzd.IsChecked == true)
		{
			filters.Currencies.Add("NZD");
		}
		if (cbUsd.IsChecked == true)
		{
			filters.Currencies.Add("USD");
		}
		dgNews.ItemsSource = allEvents;
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(dgNews.ItemsSource);
		((Collection<SortDescription>)(object)defaultView.SortDescriptions).Clear();
		defaultView.Filter = filters.EventsFilter;
		SelectedEvents.Clear();
		if (allEvents.Count <= 0)
		{
			return;
		}
		foreach (NewsEventModel item2 in allEvents)
		{
			if (filters.EventsFilter(item2))
			{
				SelectedEvents.Add(item2);
			}
		}
	}

	private async void Refresh_Click(object sender, RoutedEventArgs e)
	{
		await DownloadEvents().ConfigureAwait(continueOnCapturedContext: false);
	}}
