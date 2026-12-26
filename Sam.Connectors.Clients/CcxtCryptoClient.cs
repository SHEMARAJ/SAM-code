using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Westernpips.Private7;
using Westernpips.Shared;
using Westernpips.Shared.Concurrent;
using Sam.Connectors.Models;
using ccxt;
using ccxt.pro;

namespace Sam.Connectors.Clients;

public class CcxtCryptoClient(CcxtConnectionModel model) : ConnectorBase
{
	private class SubscribeCommand
	{
		public string Symbol { get; set; }

		public string Id { get; set; }
	}

	private class UnsubscribeCommand
	{
		public string Id { get; set; }
	}

	private class OpenCommand
	{
		public OrderOpenRequest Request { get; set; }

		public TaskCompletionSource<OrderOpenResult> Tcs { get; set; }

		public DateTime SignalTime { get; set; }
	}

	private class CloseCommand
	{
		public OrderCloseRequest Request { get; set; }

		public TaskCompletionSource<OrderCloseResult> Tcs { get; set; }

		public DateTime SignalTime { get; set; }
	}

	private class CancelCommand
	{
		public string OrderId { get; set; }

		public string Symbol { get; set; }
	}

	private Exchange exchange;

	private Exchange feed;

	private TaskPool pool;

	private ConcurrentQueue<object> messages;

	private readonly Dictionary<string, string> symbolToCcxtSymbol = new Dictionary<string, string>();

	private readonly Dictionary<string, TickEventArgs> symbolToTick = new Dictionary<string, TickEventArgs>();

	private readonly object sync = new object();

	private bool loggedIn;

	private bool wsFeed;

	private Dictionary<string, MarketInterface> markets;

	private readonly List<OrderInformation> positions = new List<OrderInformation>();

	public override string ViewId()
	{
		return CcxtExchangeList.DisplayName(model.ExchangeId);
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		if (string.IsNullOrWhiteSpace(model.Password))
		{
			erorrMessage = "API Key is not set";
			return false;
		}
		if (string.IsNullOrWhiteSpace(model.Account))
		{
			erorrMessage = "API Secret is not set";
			return false;
		}
		return true;
	}

	private Exchange CreateExchange()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			["apiKey"] = model.Password,
			["secret"] = model.Account,
			["enableRateLimit"] = true
		};
		if (!string.IsNullOrEmpty(model.Secret2))
		{
			dictionary["password"] = model.Secret2;
		}
		if (!string.IsNullOrEmpty(model.Uid))
		{
			dictionary["uid"] = model.Uid;
		}
		if (!string.IsNullOrEmpty(model.Login))
		{
			dictionary["login"] = model.Login;
		}
		switch (model.TradeType)
		{
		case CryptoTradeType.SWAP:
		case CryptoTradeType.FUTURE:
			dictionary["options"] = new Dictionary<string, object> { ["defaultType"] = "swap" };
			break;
		case CryptoTradeType.COINM:
			dictionary["options"] = new Dictionary<string, object> { ["defaultType"] = "inverse" };
			break;
		}
		Type type = CcxtExchangeList.FindExchangeType(model.ExchangeId);
		if (type == null)
		{
			throw new Exception("Unknown ccxt exchange '" + model.ExchangeId + "'");
		}
		return (Exchange)Activator.CreateInstance(type, dictionary);
	}

	private Exchange CreateFeedExchange()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object> { ["enableRateLimit"] = true };
		switch (model.TradeType)
		{
		case CryptoTradeType.SWAP:
		case CryptoTradeType.FUTURE:
			dictionary["options"] = new Dictionary<string, object> { ["defaultType"] = "swap" };
			break;
		case CryptoTradeType.COINM:
			dictionary["options"] = new Dictionary<string, object> { ["defaultType"] = "inverse" };
			break;
		}
		Type type = CcxtExchangeList.FindExchangeType("pro." + model.ExchangeId);
		if (type != null)
		{
			wsFeed = true;
			return (Exchange)Activator.CreateInstance(type, dictionary);
		}
		wsFeed = false;
		return CreateExchange();
	}

	public override void Start()
	{
		if (pool != null)
		{
			return;
		}
		lock (sync)
		{
			if (pool == null)
			{
				pool = new TaskPool();
				messages = new ConcurrentQueue<object>();
				pool.Run(BackgroundTask);
			}
		}
	}

	private async Task BackgroundTask(ITaskPool taskPool)
	{
		try
		{
			exchange = CreateExchange();
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
			return;
		}
		try
		{
			Dictionary<string, MarketInterface> dictionary = await exchange.LoadMarkets().ConfigureAwait(continueOnCapturedContext: false);
			markets = dictionary ?? new Dictionary<string, MarketInterface>(dictionary);
		}
		catch (Exception ex2)
		{
			OnLogError(ViewId() + " loadMarkets: " + ex2.Message);
			exchange = null;
			return;
		}
		try
		{
			feed = CreateFeedExchange();
		}
		catch (Exception ex3)
		{
			OnLogWarning(ViewId() + " feed: " + ex3.Message);
			feed = exchange;
			wsFeed = false;
		}
		if (feed != exchange)
		{
			try
			{
				await feed.LoadMarkets().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex4)
			{
				OnLogWarning(ViewId() + " feed loadMarkets: " + ex4.Message);
			}
		}
		lock (sync)
		{
			loggedIn = true;
		}
		try
		{
			Balances balances = await exchange.FetchBalance().ConfigureAwait(continueOnCapturedContext: false);
			if (balances.total != null && balances.total.TryGetValue("USDT", out var value))
			{
				Balance = Convert.ToDecimal(value);
			}
		}
		catch (Exception ex5)
		{
			OnLogWarning(ViewId() + " fetchBalance: " + ex5.Message);
		}
		OnLoggedIn();
		Task.Run((Func<Task?>)QuoteFeedLoop);
		DateTime lastBalanceUpdate = DateTime.UtcNow;
		while (taskPool.Active)
		{
			object obj = messages.TryDequeue(100);
			if (obj is SubscribeCommand sc)
			{
				await SubscribeMarket(sc).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (obj is UnsubscribeCommand unsubscribeCommand)
			{
				lock (symbolToTick)
				{
					symbolToTick.Remove(unsubscribeCommand.Id);
				}
				await UnwatchMarket(unsubscribeCommand).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (obj is OpenCommand oc)
			{
				OrderOpenResult result = await HandleOpen(oc).ConfigureAwait(continueOnCapturedContext: false);
				oc.Tcs?.TrySetResult(result);
			}
			else if (obj is CloseCommand cc)
			{
				OrderCloseResult result2 = await HandleClose(cc).ConfigureAwait(continueOnCapturedContext: false);
				cc.Tcs?.TrySetResult(result2);
			}
			else if (obj is CancelCommand canc)
			{
				await HandleCancel(canc).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				if (obj != null || !((DateTime.UtcNow - lastBalanceUpdate).TotalMinutes >= 1.0))
				{
					continue;
				}
				lastBalanceUpdate = DateTime.UtcNow;
				try
				{
					Balances balances2 = await exchange.FetchBalance().ConfigureAwait(continueOnCapturedContext: false);
					if (balances2.total != null && balances2.total.TryGetValue("USDT", out var value2))
					{
						Balance = Convert.ToDecimal(value2);
					}
				}
				catch
				{
				}
			}
		}
		lock (sync)
		{
			loggedIn = false;
		}
		lock (symbolToTick)
		{
			symbolToTick.Clear();
		}
		lock (positions)
		{
			positions.Clear();
		}
		OnLoggedOut();
	}

	private string MakeCcxtSymbol(string symbol)
	{
		if (markets != null && markets.ContainsKey(symbol))
		{
			return symbol;
		}
		string text = symbol.Replace("-", "/").Replace("_", "/");
		if (markets != null && markets.ContainsKey(text))
		{
			return text;
		}
		if (markets != null)
		{
			string text2 = symbol.ToUpperInvariant();
			foreach (string key in markets.Keys)
			{
				if (string.Equals(key, text2, StringComparison.OrdinalIgnoreCase) || key.Replace("/", "").Replace(":", "").Equals(text2, StringComparison.OrdinalIgnoreCase))
				{
					return key;
				}
			}
		}
		return symbol;
	}

	private string FilterSymbolByTradeType(string ccxtSymbol)
	{
		if (markets == null || model.TradeType == CryptoTradeType.SPOT || model.TradeType == CryptoTradeType.MARGIN)
		{
			return ccxtSymbol;
		}
		if (markets.ContainsKey(ccxtSymbol + ":USDT") && markets[ccxtSymbol + ":USDT"].swap)
		{
			return ccxtSymbol + ":USDT";
		}
		if (markets.ContainsKey(ccxtSymbol + ":USD") && markets[ccxtSymbol + ":USD"].swap)
		{
			return ccxtSymbol + ":USD";
		}
		return ccxtSymbol;
	}

	private async Task UnwatchMarket(UnsubscribeCommand uc)
	{
		if (!wsFeed || feed == null)
		{
			return;
		}
		try
		{
			if (symbolToCcxtSymbol.Remove(uc.Id, out var value))
			{
				await feed.unWatchOrderBook(value).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			OnLogWarning(ViewId() + " unwatch: " + ex.Message);
		}
	}

	private static bool TryParseLevel(object level, out decimal price, out decimal volume)
	{
		price = 0m;
		volume = 0m;
		if (!(level is IList { Count: >=2 } list))
		{
			return false;
		}
		try
		{
			price = Convert.ToDecimal(list[0]);
			volume = Convert.ToDecimal(list[1]);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private async Task SubscribeMarket(SubscribeCommand sc)
	{
		string value = FilterSymbolByTradeType(MakeCcxtSymbol(sc.Symbol));
		lock (symbolToTick)
		{
			if (symbolToTick.ContainsKey(sc.Id))
			{
				return;
			}
			symbolToTick[sc.Id] = new TickEventArgs
			{
				Symbol = sc.Symbol,
				SymbolId = sc.Id
			};
			symbolToCcxtSymbol[sc.Id] = value;
		}
		await PollQuote(sc).ConfigureAwait(continueOnCapturedContext: false);
	}

	private async Task QuoteFeedLoop()
	{
		while (true)
		{
			ITaskPool taskPool = pool;
			if (taskPool == null || !taskPool.Active)
			{
				break;
			}
			SubscribeCommand[] array;
			lock (symbolToTick)
			{
				array = symbolToTick.Keys.Select((string id) => new SubscribeCommand
				{
					Id = id,
					Symbol = symbolToTick[id].Symbol
				}).ToArray();
			}
			SubscribeCommand[] array2 = array;
			foreach (SubscribeCommand sc in array2)
			{
				ITaskPool taskPool2 = pool;
				if (taskPool2 == null || !taskPool2.Active)
				{
					return;
				}
				await PollQuote(sc).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private async Task PollQuote(SubscribeCommand sc)
	{
		string ccxtSymbol = FilterSymbolByTradeType(MakeCcxtSymbol(sc.Symbol));
		try
		{
			object bids;
			object asks;
			if (wsFeed)
			{
				IOrderBook orderBook = await feed.WatchOrderBook(ccxtSymbol).ConfigureAwait(continueOnCapturedContext: false);
				if (orderBook == null)
				{
					return;
				}
				bids = orderBook.bids;
				asks = orderBook.asks;
			}
			else
			{
				ccxt.OrderBook orderBook2 = await feed.FetchOrderBook(ccxtSymbol).ConfigureAwait(continueOnCapturedContext: false);
				bids = orderBook2.bids;
				asks = orderBook2.asks;
			}
			decimal bid = 0m;
			decimal ask = 0m;
			decimal bidVolume = 0m;
			decimal askVolume = 0m;
			if (bids is IList { Count: >0 } list && TryParseLevel(list[0], out var price, out var volume))
			{
				bid = price;
				bidVolume = volume;
			}
			if (asks is IList { Count: >0 } list2 && TryParseLevel(list2[0], out var price2, out var volume2))
			{
				ask = price2;
				askVolume = volume2;
			}
			TickEventArgs value;
			lock (symbolToTick)
			{
				if (!symbolToTick.TryGetValue(sc.Id, out value))
				{
					return;
				}
			}
			value.Bid = bid;
			value.Ask = ask;
			value.BidVolume = bidVolume;
			value.AskVolume = askVolume;
			decimal num = ((value.Ask > 0m) ? (value.Bid / value.Ask) : 0m);
			if (num >= 0.3m && num <= 3m)
			{
				OnTick(value);
			}
		}
		catch (Exception ex) when (((ITaskPool)pool)?.Active ?? false)
		{
			OnLogWarning(ViewId() + " " + ccxtSymbol + ": " + ex.Message);
		}
		catch
		{
		}
	}

	private double AmountToPrecision(string symbol, double value)
	{
		try
		{
			double num = 0.0;
			try
			{
				num = double.Parse(exchange.amountToPrecision(symbol, 1.0), CultureInfo.InvariantCulture);
			}
			catch
			{
			}
			double num2 = double.Parse(exchange.amountToPrecision(symbol, value), CultureInfo.InvariantCulture);
			if (num > 0.0 && num2 < value)
			{
				num2 = double.Parse(exchange.amountToPrecision(symbol, value + num), CultureInfo.InvariantCulture);
			}
			return num2;
		}
		catch
		{
			return value;
		}
	}

	private static string DumpInfo(object info)
	{
		if (info == null)
		{
			return "<null>";
		}
		if (info is IDictionary<string, object> source)
		{
			return "{" + string.Join(", ", source.Select((KeyValuePair<string, object> kv) => $"{kv.Key}={kv.Value}")) + "}";
		}
		return info.ToString();
	}

	private double? PriceToPrecision(string symbol, double? value)
	{
		if (!value.HasValue)
		{
			return null;
		}
		try
		{
			return double.Parse(exchange.priceToPrecision(symbol, value.Value), CultureInfo.InvariantCulture);
		}
		catch
		{
			return value;
		}
	}

	private async Task<bool> WaitForOrderFill(string orderId, string symbol, int lifeTimeMs, Func<bool> aborted)
	{
		DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(1000, lifeTimeMs));
		while (DateTime.UtcNow < deadline)
		{
			await Task.Delay(100).ConfigureAwait(continueOnCapturedContext: false);
			if (aborted())
			{
				return false;
			}
			try
			{
				Order order = await exchange.FetchOrder(orderId, symbol).ConfigureAwait(continueOnCapturedContext: false);
				if (order.status == "closed")
				{
					return true;
				}
				bool flag;
				switch (order.status)
				{
				case "canceled":
				case "rejected":
				case "expired":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					return false;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	private async Task<OrderOpenResult> HandleOpen(OpenCommand command)
	{
		OrderOpenRequest request = command.Request;
		try
		{
			string side = ((request.Side == OrderSide.Buy) ? "buy" : "sell");
			string symbol = FilterSymbolByTradeType(MakeCcxtSymbol(request.Symbol));
			Dictionary<string, object> dictionary = null;
			string type;
			switch (request.Type)
			{
			case OrderType.Limit:
				type = "limit";
				break;
			case OrderType.Stop:
			case OrderType.StopLoss:
			case OrderType.TakeProfit:
				type = "market";
				dictionary = new Dictionary<string, object> { ["triggerPrice"] = PriceToPrecision(symbol, (double)request.Price) };
				break;
			default:
				type = "market";
				break;
			}
			double amount = AmountToPrecision(symbol, (double)request.Lot);
			double? price = ((type == "limit") ? PriceToPrecision(symbol, (double)request.Price) : ((double?)null));
			if (dictionary == null)
			{
				dictionary = new Dictionary<string, object>();
			}
			CryptoTradeType tradeType = model.TradeType;
			bool flag = (uint)(tradeType - 2) <= 2u;
			if (flag && !dictionary.ContainsKey("positionIdx"))
			{
				dictionary["positionIdx"] = ((request.Side == OrderSide.Buy) ? 1 : 2);
			}
			Order order = await exchange.CreateOrder(symbol, type, side, amount, price, dictionary).ConfigureAwait(continueOnCapturedContext: false);
			if (string.IsNullOrEmpty(order.id))
			{
				OnLogError($"{ViewId()} OPEN FAIL symbol={symbol} {side} {type} lot={request.Lot}: exchange returned no order id (status='{order.status}' info={DumpInfo(order.info)}).", DateTime.UtcNow);
				return new OrderOpenResult
				{
					Error = "Exchange returned no order id (status '" + order.status + "')."
				};
			}
			switch (order.status)
			{
			case "rejected":
			case "expired":
			case "canceled":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				OnLogError($"{ViewId()} OPEN REJECTED symbol={symbol} {side} {type} lot={request.Lot} id={order.id} status={order.status} info={DumpInfo(order.info)}.", DateTime.UtcNow);
				return new OrderOpenResult
				{
					Error = $"Order {order.status} by exchange (id {order.id})."
				};
			}
			if (type == "limit" && order.status != "closed" && order.status != "filled")
			{
				if (!(await WaitForOrderFill(order.id, symbol, request.LifeTimeMs, () => pool == null || (request.CancelToken != null && request.CancelToken.WaitOne(0))).ConfigureAwait(continueOnCapturedContext: false)))
				{
					bool cancelled = (request.CancelToken != null && request.CancelToken.WaitOne(0)) || pool == null;
					if (!cancelled)
					{
						try
						{
							await exchange.CancelOrder(order.id, symbol).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
					OnLogWarning($"{ViewId()} OPEN TIMEOUT symbol={symbol} {side} limit {request.Lot} id={order.id}", DateTime.UtcNow);
					return new OrderOpenResult
					{
						Error = (cancelled ? "Cancelled" : "Timed out")
					};
				}
				try
				{
					order = await exchange.FetchOrder(order.id, symbol).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			if (type == "market" && !order.average.HasValue && !order.price.HasValue)
			{
				try
				{
					await Task.Delay(150).ConfigureAwait(continueOnCapturedContext: false);
					order = await exchange.FetchOrder(order.id, symbol).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			decimal openPrice = Convert.ToDecimal(order.average ?? order.price.GetValueOrDefault());
			OrderInformation item = new OrderInformation
			{
				Id = order.id,
				Symbol = request.Symbol,
				Side = request.Side,
				OpenPrice = openPrice,
				Volume = (decimal)(order.filled ?? order.amount ?? ((double)request.Lot)),
				OpenTime = (order.timestamp.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds(order.timestamp.Value).UtcDateTime : DateTime.UtcNow),
				Magic = request.Magic,
				Track = request.Track
			};
			lock (positions)
			{
				positions.Add(item);
			}
			OnLogInfo($"{ViewId()} OPEN OK symbol={symbol} {side} {type} {request.Lot} id={order.id}", DateTime.UtcNow);
			return new OrderOpenResult
			{
				Id = order.id,
				OpenPrice = openPrice,
				ExecutionTime = DateTime.UtcNow - command.SignalTime,
				PendingExecutionTime = ((type == "limit") ? (DateTime.UtcNow - command.SignalTime) : TimeSpan.Zero)
			};
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " OPEN FAIL " + request.Symbol + ": " + ex.Message);
			return new OrderOpenResult
			{
				Error = ex.Message
			};
		}
	}

	private async Task<OrderCloseResult> HandleClose(CloseCommand command)
	{
		OrderCloseRequest request = command.Request;
		try
		{
			string text = ((request.Side == OrderSide.Buy) ? "buy" : "sell");
			string type = ((request.Type == OrderType.Limit) ? "limit" : "market");
			string symbol = FilterSymbolByTradeType(MakeCcxtSymbol(request.Symbol));
			string closeSide = ((text == "buy") ? "sell" : "buy");
			Dictionary<string, object> dictionary = ((model.TradeType != CryptoTradeType.SPOT && model.TradeType != CryptoTradeType.MARGIN) ? new Dictionary<string, object> { ["reduceOnly"] = true } : null);
			CryptoTradeType tradeType = model.TradeType;
			if ((uint)(tradeType - 2) <= 2u)
			{
				if (dictionary == null)
				{
					dictionary = new Dictionary<string, object>();
				}
				dictionary["positionIdx"] = ((text == "buy") ? 1 : 2);
			}
			Order order = await exchange.CreateOrder(symbol, type, closeSide, AmountToPrecision(symbol, (double)request.Volume), (type == "limit") ? PriceToPrecision(symbol, (double)request.Price) : ((double?)null), dictionary).ConfigureAwait(continueOnCapturedContext: false);
			if (string.IsNullOrEmpty(order.id))
			{
				OnLogError($"{ViewId()} CLOSE FAIL symbol={symbol} {closeSide} {type} vol={request.Volume}: exchange returned no order id (status='{order.status}' info={DumpInfo(order.info)}).", DateTime.UtcNow);
				return new OrderCloseResult
				{
					Error = "Exchange returned no order id (status '" + order.status + "')."
				};
			}
			if (type == "limit" && order.status != "closed" && order.status != "filled")
			{
				if (!(await WaitForOrderFill(order.id, symbol, request.LifetimeMs, () => pool == null || (request.CancelToken != null && request.CancelToken.WaitOne(0))).ConfigureAwait(continueOnCapturedContext: false)))
				{
					bool cancelled = (request.CancelToken != null && request.CancelToken.WaitOne(0)) || pool == null;
					if (!cancelled)
					{
						try
						{
							await exchange.CancelOrder(order.id, symbol).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
					OnLogWarning($"{ViewId()} CLOSE TIMEOUT symbol={symbol} {closeSide} limit {request.Volume} id={order.id}", DateTime.UtcNow);
					return new OrderCloseResult
					{
						Error = (cancelled ? "Cancelled" : "Timed out")
					};
				}
				try
				{
					order = await exchange.FetchOrder(order.id, symbol).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			decimal closePrice = Convert.ToDecimal(order.average ?? order.price.GetValueOrDefault());
			ReducePosition(request.OrderId, (decimal)(order.filled ?? order.amount ?? ((double)request.Volume)));
			OnLogInfo($"{ViewId()} CLOSE OK symbol={symbol} {closeSide} {type} {request.Volume} id={order.id}", DateTime.UtcNow);
			return new OrderCloseResult
			{
				ClosePrice = closePrice,
				ExecutionTime = DateTime.UtcNow - command.SignalTime,
				PendingExecutionTime = ((type == "limit") ? (DateTime.UtcNow - command.SignalTime) : TimeSpan.Zero)
			};
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " CLOSE FAIL " + request.Symbol + ": " + ex.Message);
			return new OrderCloseResult
			{
				Error = ex.Message
			};
		}
	}

	private void ReducePosition(string orderId, decimal volume)
	{
		if (string.IsNullOrEmpty(orderId))
		{
			return;
		}
		lock (positions)
		{
			OrderInformation orderInformation = positions.FirstOrDefault((OrderInformation p) => p.Id == orderId);
			if (orderInformation != null)
			{
				if (volume >= orderInformation.Volume)
				{
					positions.Remove(orderInformation);
				}
				else
				{
					orderInformation.Volume -= volume;
				}
			}
		}
	}

	private async Task HandleCancel(CancelCommand canc)
	{
		try
		{
			await exchange.CancelOrder(canc.OrderId, canc.Symbol).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " CANCEL FAIL " + canc.OrderId + ": " + ex.Message);
		}
	}

	public override void Stop(bool wait)
	{
		TaskPool taskPool;
		ConcurrentQueue<object> concurrentQueue;
		lock (sync)
		{
			taskPool = pool;
			concurrentQueue = messages;
			pool = null;
			messages = null;
		}
		taskPool?.Dispose();
		concurrentQueue?.Dispose();
	}

	public override bool IsLoggedIn()
	{
		lock (sync)
		{
			return loggedIn;
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		messages?.Enqueue(new SubscribeCommand
		{
			Symbol = symbol,
			Id = id
		});
	}

	public override void Unsubscribe(string symbol, string id)
	{
		messages?.Enqueue(new UnsubscribeCommand
		{
			Id = id
		});
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (positions)
		{
			if (symbol == null)
			{
				return positions.ToList();
			}
			return positions.Where((OrderInformation p) => p.Symbol == symbol).ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		if (messages == null)
		{
			return new OrderOpenResult
			{
				Error = "Connection is not started"
			};
		}
		TaskCompletionSource<OrderOpenResult> taskCompletionSource = new TaskCompletionSource<OrderOpenResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		messages.Enqueue(new OpenCommand
		{
			Request = request,
			Tcs = taskCompletionSource,
			SignalTime = DateTime.UtcNow
		});
		while (!taskCompletionSource.Task.IsCompleted)
		{
			if (request.CancelToken != null && request.CancelToken.WaitOne(0))
			{
				return new OrderOpenResult
				{
					Error = "Cancelled"
				};
			}
			if (pool == null)
			{
				return new OrderOpenResult
				{
					Error = "Connection is closed"
				};
			}
			Thread.Sleep(50);
		}
		try
		{
			return taskCompletionSource.Task.Result;
		}
		catch (Exception ex)
		{
			return new OrderOpenResult
			{
				Error = ex.Message
			};
		}
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		if (messages == null)
		{
			return new OrderCloseResult
			{
				Error = "Connection is not started"
			};
		}
		TaskCompletionSource<OrderCloseResult> taskCompletionSource = new TaskCompletionSource<OrderCloseResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		messages.Enqueue(new CloseCommand
		{
			Request = request,
			Tcs = taskCompletionSource,
			SignalTime = DateTime.UtcNow
		});
		while (!taskCompletionSource.Task.IsCompleted)
		{
			if (request.CancelToken != null && request.CancelToken.WaitOne(0))
			{
				return new OrderCloseResult
				{
					Error = "Cancelled"
				};
			}
			if (pool == null)
			{
				return new OrderCloseResult
				{
					Error = "Connection is closed"
				};
			}
			Thread.Sleep(50);
		}
		try
		{
			return taskCompletionSource.Task.Result;
		}
		catch (Exception ex)
		{
			return new OrderCloseResult
			{
				Error = ex.Message
			};
		}
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		messages?.Enqueue(new CancelCommand
		{
			OrderId = request.Id,
			Symbol = request.Symbol
		});
		return true;
	}
}
