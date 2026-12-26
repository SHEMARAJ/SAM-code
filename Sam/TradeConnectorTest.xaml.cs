using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Serilog;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Connectors;
using Sam.Models;
using Sam.Services;
using Sam.Tabs.TradeTabs;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam;

public partial class TradeConnectorTest : UserControl, ITradeTabInterface, ITradeProcessorListener, IComponentConnector, IStyleConnector
{
	private class DealRow
	{
		public TradeOrderInformation Order { get; set; }

		public string Id { get; set; }
	}

	private Guid _connectorId;

	private ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private ManualResetEvent threadStopped = new ManualResetEvent(initialState: false);

	private volatile bool closingAll;

	private TabModel model;

	private List<IConnector> connectors = new List<IConnector>();

	private List<string> symbols = new List<string>();

	private List<int> digitsList = new List<int>();

	private TradeProcessor[] trade = Array.Empty<TradeProcessor>();

	private ITradeTabEventsReceiver eventsReceiver;

	private double? LastBid;

	private double? LastAsk;

	private DateTime? LastQuoteTime;

	private double parsedVolume = 0.01;

	public TradeConnectorTest(Guid connectorId, TabModel model)
	{
		InitializeComponent();
		_connectorId = connectorId;
		this.model = model;
		DataContext = model;
	}

	public void InitializeTab(ITradeTabEventsReceiver eventsReceiver)
	{
		this.eventsReceiver = eventsReceiver;
	}

	public void Start()
	{
		if (model.Started)
		{
			return;
		}
		if (model.Providers.Count < 1)
		{
			MessageBox.Show("Add at least one connector.", "ConnectorTest", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		model.Started = true;
		model.FeederOk = true;
		threadStop.Reset();
		threadStopped.Reset();
		State.TabsConfig.Save();
		AlgoControlModel algoControlModel = model.AlgoControl;
		if (algoControlModel == null)
		{
			algoControlModel = new AlgoControlModel();
			model.AlgoControl = algoControlModel;
		}
		Dictionary<int, ProviderModel> dictionary = new Dictionary<int, ProviderModel>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int i = 0; i < model.Providers.Count; i++)
		{
			dictionary[i] = model.Providers[i];
			dictionary2[i] = GetDigits(model.Providers[i].Symbol);
		}
		visual.Start(model, null, algoControlModel, dictionary, dictionary2);
		new Thread(ThreadProc).Start();
	}

	public void Stop(bool wait)
	{
		if (model.Started)
		{
			threadStop.Set();
			if (wait)
			{
				threadStopped.WaitOne();
			}
			model.Started = false;
			model.FeederOk = false;
			State.TabsConfig.Save();
			model.RestoreScheduler();
		}
	}

	private void ThreadProc()
	{
		ConnectorsFactory.OnFactoryLogMessage += ConnectorsFactory_OnFactoryLogMessage;
		try
		{
			try
			{
				connectors.Clear();
				symbols.Clear();
				digitsList.Clear();
				using ConnectorStartScope connectorStartScope = new ConnectorStartScope();
				foreach (ProviderModel provider in model.Providers)
				{
					provider.Parent = model;
					IConnector connector = connectorStartScope.Open(provider, _connectorId, LogMessage);
					if (connector == null)
					{
						visual.LogError("Connector not found or not started", DateTime.UtcNow);
						((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
						{
							model.Started = false;
							model.FeederOk = false;
							State.TabsConfig.Save();
						}));
						return;
					}
					connector.Tick += Connector_Tick;
					connector.LoggedIn += Connector_LoggedIn;
					connectorStartScope.RememberEvents(connector, Connector_Tick, Connector_LoggedIn);
					connectors.Add(connector);
					symbols.Add(provider.Symbol);
					digitsList.Add(GetDigits(provider.Symbol));
				}
				connectorStartScope.Commit();
				LogInfo(model.Title + " logging in...", DateTime.UtcNow);
				while (!threadStop.WaitOne(100))
				{
					bool flag = true;
					foreach (IConnector connector3 in connectors)
					{
						if (!connector3.IsLoggedIn())
						{
							flag = false;
						}
					}
					if (flag)
					{
						LogInfo(model.Title + " logged in.", DateTime.UtcNow);
						break;
					}
				}
				if (!threadStop.WaitOne(0))
				{
					OnConnectorsLogin(null);
				}
				trade = new TradeProcessor[connectors.Count];
				for (int num = 0; num < trade.Length; num++)
				{
					trade[num] = new TradeProcessor(this, model.Guid, 1, num, connectors[num], model.Providers[num], digitsList[num], Math.Pow(10.0, -digitsList[num]), 0, model.TabMode.IsBacktest());
				}
				LogInfo("Test tab started. Use BUY/SELL buttons.", DateTime.UtcNow);
				while (!threadStop.WaitOne(0))
				{
					Thread.Sleep(100);
				}
				visual.Stop(wait: true);
			}
			catch (Exception ex)
			{
				Log.Error(ex, ex.Message);
			}
			try
			{
				for (int num2 = 0; num2 < connectors.Count; num2++)
				{
					IConnector connector2 = connectors[num2];
					try
					{
						connector2.Tick -= Connector_Tick;
						connector2.LoggedIn -= Connector_LoggedIn;
						ConnectorsFactory.Current.Release(connector2, model.Providers[num2].CacheKey, LogMessage);
					}
					catch
					{
					}
				}
				for (int num3 = 0; num3 < trade.Length; num3++)
				{
					try
					{
						trade[num3]?.Stop(wait: true);
					}
					catch
					{
					}
				}
				trade = Array.Empty<TradeProcessor>();
				threadStopped.Set();
			}
			catch (Exception ex2)
			{
				Log.Error(ex2, ex2.Message);
			}
			finally
			{
				ConnectorsFactory.OnFactoryLogMessage -= ConnectorsFactory_OnFactoryLogMessage;
			}
		}
		catch (Exception ex3)
		{
			Log.Error(ex3, ex3.Message);
		}
	}

	private void OnConnectorsLogin(IConnector specific)
	{
		for (int i = 0; i < connectors.Count; i++)
		{
			if (specific == null || specific == connectors[i])
			{
				connectors[i].Subscribe(symbols[i], model.Providers[i].GetSymbolId());
			}
		}
	}

	private void Connector_LoggedIn(object sender, EventArgs e)
	{
		OnConnectorsLogin(sender as IConnector);
	}

	private void Connector_Tick(object sender, TickEventArgs e)
	{
		if (sender is IConnector connector && connectors.Count > 0 && connector == connectors[0])
		{
			decimal? balance = connector.Balance;
			decimal? equity = connector.Equity;
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
			{
				tbBalance.Text = balance?.ToString(CultureInfo.InvariantCulture) ?? "-";
				tbEquity.Text = equity?.ToString(CultureInfo.InvariantCulture) ?? "-";
			}), Array.Empty<object>());
		}
		if (!(e.Bid > 0m) || !(e.Ask > 0m) || !(sender is IConnector connector2))
		{
			return;
		}
		for (int num = 0; num < connectors.Count; num++)
		{
			if (!(symbols[num] == e.Symbol) || connectors[num] != connector2)
			{
				continue;
			}
			double bid = Math.Round((double)e.Bid, digitsList[num]);
			double ask = Math.Round((double)e.Ask, digitsList[num]);
			DateTime utcNow = DateTime.UtcNow;
			trade[num]?.Tick(bid, ask, utcNow);
			LastBid = bid;
			LastAsk = ask;
			LastQuoteTime = utcNow;
			if (num == 0)
			{
				((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
				{
					tbBid.Text = bid.ToString(CultureInfo.InvariantCulture);
					tbAsk.Text = ask.ToString(CultureInfo.InvariantCulture);
				}), Array.Empty<object>());
			}
		}
	}

	private int GetDigits(string symbol)
	{
		int d = 2;
		((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
		{
			d = tbDigits.Value;
		}));
		return d;
	}

	void ITradeProcessorListener.CommandCompleted(TradeProcessor tradeProcessor, TradeCommand command)
	{
		if (command is TradeCommandOpen tradeCommandOpen)
		{
			if (tradeCommandOpen.ResultOrder != null)
			{
				LogInfo($"[{tradeCommandOpen.SlotNo}] {tradeCommandOpen.ResultOrder.Side.ToString().ToUpper()} {tradeCommandOpen.ResultOrder.Volume:G8} OK at {tradeProcessor.FormatPrice(tradeCommandOpen.ResultOrder.OpenPrice)} with slippage {tradeCommandOpen.ResultOrder.OpenSlippagePt} pt. Execution={tradeCommandOpen.ResultOrder.OpenExecutionTimeMs} ms.", tradeCommandOpen.FinishTime);
			}
			else
			{
				LogError($"[{tradeCommandOpen.SlotNo}] {tradeCommandOpen.CommandSide.ToString().ToUpper()} FAILED. Reason='{tradeCommandOpen.ResultError}' (empty = broker/exchange returned no result). Type={tradeCommandOpen.SentOrderType} Price={tradeProcessor.FormatPrice(tradeCommandOpen.SentPrice)} Volume={tradeCommandOpen.CommandVolume:G8} Fill={tradeCommandOpen.FillPolicy} Connector={tradeProcessor.ConnectorName} Symbol={tradeProcessor.Symbol}.", tradeCommandOpen.FinishTime);
			}
		}
		else if (command is TradeCommandClose tradeCommandClose)
		{
			if (tradeCommandClose.SilentSkip)
			{
				return;
			}
			if (tradeCommandClose.ResultOrder != null)
			{
				LogInfo($"[{tradeCommandClose.ResultOrder.SlotNo}] CLOSE OK at {tradeProcessor.FormatPrice(tradeCommandClose.ResultOrder.ClosePrice)} with slippage {tradeCommandClose.ResultOrder.CloseSlippagePt} pt. Execution={tradeCommandClose.ResultOrder.CloseExecutionTimeMs} ms.", tradeCommandClose.FinishTime);
			}
			else
			{
				LogError($"[{tradeCommandClose.CommandOrder.SlotNo}] CLOSE FAILED. Reason='{tradeCommandClose.ResultError}' (empty = broker/exchange returned no result). OrderId={tradeCommandClose.CommandOrder.Id} Type={tradeCommandClose.SentOrderType} Price={tradeProcessor.FormatPrice(tradeCommandClose.SentPrice)} Volume={tradeCommandClose.CommandOrder.Volume:G8} Connector={tradeProcessor.ConnectorName} Symbol={tradeProcessor.Symbol}.", tradeCommandClose.FinishTime);
			}
		}
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(RefreshDealsList), Array.Empty<object>());
	}

	void ITradeProcessorListener.RequestStop()
	{
		threadStop.Set();
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			Stop(wait: false);
		}), Array.Empty<object>());
	}

	private TradeCommandOpen SendOpen(OrderSide side)
	{
		int num = 0;
		if (trade == null || trade.Length == 0 || trade[num] == null)
		{
			return null;
		}
		double num2 = ParseVolume();
		if (num2 <= 0.0)
		{
			return null;
		}
		double? num3 = ((side == OrderSide.Buy) ? LastAsk : LastBid);
		if (num3.HasValue)
		{
			double valueOrDefault = num3.GetValueOrDefault();
			if (double.IsFinite(valueOrDefault) && !(valueOrDefault <= 0.0))
			{
				DateTime? lastQuoteTime = LastQuoteTime;
				if (!lastQuoteTime.HasValue || DateTime.UtcNow - LastQuoteTime.Value > TimeSpan.FromSeconds(2L))
				{
					LogWarning($"{side.ToString().ToUpper()} {model.Providers[num].Name} {symbols[num]} skipped: quote is stale, wait for fresh tick.", DateTime.UtcNow);
					return null;
				}
				TradeCommandOpen tradeCommandOpen = trade[num].OpenOrder(new TradeCommandOpenRequest
				{
					SlotNo = 0,
					Reason = OrderReason.Manual,
					Fill = model.Providers[num].Fill,
					Side = side,
					FastPrice = valueOrDefault,
					Volume = num2,
					CurrentTime = DateTime.UtcNow,
					ForceMarketOrder = false,
					QuoteId = null,
					GapPt = 0
				});
				LogInfo($"{side.ToString().ToUpper()} {model.Providers[num].Name} {symbols[num]} {tradeCommandOpen.SentOrderType} {num2:G8} at {trade[num].FormatPrice(tradeCommandOpen.SentPrice)}.", DateTime.UtcNow);
				return tradeCommandOpen;
			}
		}
		LogWarning($"{side.ToString().ToUpper()} {model.Providers[num].Name} {symbols[num]} skipped: quote not ready yet.", DateTime.UtcNow);
		return null;
	}

	private double ParseVolume()
	{
		((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
		{
			parsedVolume = tbVolume.Value;
		}));
		return parsedVolume;
	}

	private TradeCommandClose SendClose(TradeOrderInformation order)
	{
		int connectorNo = order.ConnectorNo;
		if (trade == null || connectorNo < 0 || connectorNo >= trade.Length || trade[connectorNo] == null)
		{
			return null;
		}
		TradeCommandClose tradeCommandClose = trade[connectorNo].CloseOrder(new TradeCommandCloseRequest
		{
			Order = order,
			FastPrice = ((order.Side == OrderSide.Buy) ? LastAsk : LastBid),
			Reason = OrderReason.Manual,
			Fill = FillPolicy.ANY,
			CurrentTime = DateTime.UtcNow,
			ForceMarketOrder = true,
			QuoteId = null,
			GapPt = 0
		});
		LogInfo($"CLOSE {order.Side} {trade[connectorNo].ProviderModel.Name} {trade[connectorNo].Symbol} {tradeCommandClose.SentOrderType} {order.Volume:G8} at {trade[connectorNo].FormatPrice(tradeCommandClose.SentPrice)}.", DateTime.UtcNow);
		return tradeCommandClose;
	}

	private void BuStart_Click(object sender, RoutedEventArgs e)
	{
		Start();
	}

	private void BuStop_Click(object sender, RoutedEventArgs e)
	{
		Stop(wait: false);
	}

	private void BuAddProvider_Click(object sender, RoutedEventArgs e)
	{
		ProviderEditDialog.AddProvider(model, model.Providers, "Connector", 10, showInternalProviders: false, ProviderMode.Connector, isSlowProvider: true);
	}

	private void BuBuy_Click(object sender, RoutedEventArgs e)
	{
		SendOpen(OrderSide.Buy);
	}

	private void BuSell_Click(object sender, RoutedEventArgs e)
	{
		SendOpen(OrderSide.Sell);
	}

	private void BuGetOrders_Click(object sender, RoutedEventArgs e)
	{
		for (int i = 0; i < trade.Length; i++)
		{
			if (trade[i] == null)
			{
				continue;
			}
			try
			{
				List<OrderInformation> orders = trade[i].GetOrders();
				LogInfo($"[{trade[i].ConnectorName}] GetOrders: {orders.Count} live order(s).", DateTime.UtcNow);
				foreach (OrderInformation item in orders)
				{
					LogInfo($"  {item.Id} {item.Side} {item.Symbol} {item.Volume:G8} at {trade[i].FormatPrice((double)item.OpenPrice)} magic={item.Magic} open={item.OpenTime:HH:mm:ss}.", DateTime.UtcNow);
				}
			}
			catch (Exception ex)
			{
				LogError("[" + trade[i].ConnectorName + "] GetOrders failed: " + ex.Message, DateTime.UtcNow);
			}
		}
	}

	private void BuCloseAll_Click(object sender, RoutedEventArgs e)
	{
		if (closingAll)
		{
			return;
		}
		closingAll = true;
		List<TradeOrderInformation> list = new List<TradeOrderInformation>();
		for (int i = 0; i < trade.Length; i++)
		{
			if (trade[i] == null)
			{
				continue;
			}
			TradeProcessorSlot[] array = trade[i].GetSlots() ?? Array.Empty<TradeProcessorSlot>();
			foreach (TradeProcessorSlot tradeProcessorSlot in array)
			{
				list.AddRange(tradeProcessorSlot.Orders.Values);
			}
			foreach (OrderInformation live in trade[i].GetOrders())
			{
				if (!list.Any((TradeOrderInformation x) => x.Id == live.Id))
				{
					list.Add(new TradeOrderInformation
					{
						Id = live.Id,
						ConnectorNo = i,
						SlotNo = 0,
						Side = live.Side,
						Volume = (double)live.Volume,
						OpenPrice = (double)live.OpenPrice,
						OpenTime = live.OpenTime
					});
				}
			}
		}
		List<TradeCommandClose> commands = new List<TradeCommandClose>();
		foreach (TradeOrderInformation item in list)
		{
			TradeCommandClose tradeCommandClose = SendClose(item);
			if (tradeCommandClose != null)
			{
				commands.Add(tradeCommandClose);
			}
		}
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(RefreshDealsList), Array.Empty<object>());
		Task.Run(() =>
		{
			RetryCloseAll(commands);
		});
	}

	private void RetryCloseAll(List<TradeCommandClose> pending)
	{
		try
		{
			foreach (TradeCommandClose item in pending)
			{
				TradeOrderInformation order = item.CommandOrder;
				int connectorNo = order.ConnectorNo;
				if (trade == null || connectorNo < 0 || connectorNo >= trade.Length || trade[connectorNo] == null)
				{
					continue;
				}
				TradeCommandClose tradeCommandClose = item;
				while (!threadStop.WaitOne(0))
				{
					while (tradeCommandClose.ResultOrder == null && string.IsNullOrEmpty(tradeCommandClose.ResultError))
					{
						if (threadStop.WaitOne(250))
						{
							return;
						}
					}
					if (tradeCommandClose.ResultOrder != null)
					{
						break;
					}
					while (trade[connectorNo].IsBusy() && !threadStop.WaitOne(100))
					{
					}
					if (threadStop.WaitOne(0))
					{
						return;
					}
					TradeProcessorSlot[] slots = trade[connectorNo].GetSlots();
					if (slots != null)
					{
						TradeOrderInformation tradeOrderInformation = slots.SelectMany((TradeProcessorSlot s) => s.Orders.Values).FirstOrDefault((TradeOrderInformation o) => o.Id == order.Id);
						if (tradeOrderInformation == null)
						{
							break;
						}
						LogWarning($"CLOSE retry {tradeOrderInformation.Side} {trade[connectorNo].ProviderModel.Name} {trade[connectorNo].Symbol} {tradeOrderInformation.Id}.", DateTime.UtcNow);
						TradeCommandClose tradeCommandClose2 = SendClose(tradeOrderInformation);
						if (tradeCommandClose2 == null)
						{
							break;
						}
						tradeCommandClose = tradeCommandClose2;
					}
				}
			}
		}
		finally
		{
			closingAll = false;
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(RefreshDealsList), Array.Empty<object>());
		}
	}

	private void BuCloseDeal_Click(object sender, RoutedEventArgs e)
	{
		if (sender is Button { Tag: DealRow tag })
		{
			SendClose(tag.Order);
		}
	}

	private void RefreshDealsList()
	{
		List<DealRow> list = new List<DealRow>();
		for (int i = 0; i < trade.Length; i++)
		{
			if (trade[i] == null)
			{
				continue;
			}
			TradeProcessorSlot[] slots = trade[i].GetSlots();
			if (slots == null)
			{
				continue;
			}
			TradeProcessorSlot[] array = slots;
			for (int j = 0; j < array.Length; j++)
			{
				foreach (TradeOrderInformation value in array[j].Orders.Values)
				{
					list.Add(new DealRow
					{
						Order = value,
						Id = value.Id
					});
				}
			}
		}
		icDeals.ItemsSource = list;
	}

	public void RestoreNullCombo(ConnectionModelBase cm)
	{
	}

	private void LogMessage(object sender, LogEventArgs e)
	{
		if (e.EventType == LogEventType.Info)
		{
			LogInfo(e.Message, e.TimeUtc);
		}
		else if (e.EventType == LogEventType.Warning)
		{
			LogWarning(e.Message, e.TimeUtc);
		}
		else
		{
			LogError(e.Message, e.TimeUtc);
		}
	}

	private void ConnectorsFactory_OnFactoryLogMessage(Guid tabId, LogEventArgs e)
	{
		if (tabId == _connectorId)
		{
			LogMessage(this, e);
		}
	}

	private void LogInfo(string message, DateTime timeUtc)
	{
		visual.LogInfo(message, timeUtc);
	}

	private void LogWarning(string message, DateTime timeUtc)
	{
		visual.LogWarning(message, timeUtc);
	}

	private void LogError(string message, DateTime timeUtc)
	{
		visual.LogError(message, timeUtc);
	}}
