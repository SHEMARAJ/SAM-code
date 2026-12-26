using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Com.Lmax.Api;
using Com.Lmax.Api.Account;
using Com.Lmax.Api.Order;
using Com.Lmax.Api.OrderBook;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class LMaxApiClient(string login, string password, string url) : ConnectorBase
{
	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStopped = new ManualResetEvent(initialState: true);

	private readonly ManualResetEvent threadHeartbeatStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadHeartbeatStopped = new ManualResetEvent(initialState: true);

	private readonly ManualResetEvent loggedIn = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private decimal closePrice;

	private ISession lmax_session;

	private readonly Dictionary<string, TickEventArgs> idToQuote = new Dictionary<string, TickEventArgs>();

	private readonly Dictionary<string, string> symbolToId = new Dictionary<string, string>();

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private readonly object hbLocker = new object();

	private string hearbeatToken;

	private readonly SymbolIdParser sidParser = new SymbolIdParser();

	private bool sidParserMode;

	public override string ViewId()
	{
		return "LMAX API " + login;
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override void Start()
	{
		Stop(wait: true);
		threadStop.Reset();
		threadStopped.Reset();
		threadHeartbeatStop.Reset();
		threadHeartbeatStopped.Reset();
		loggedIn.Reset();
		new Thread(ThreadHeartbeat).Start();
		new Thread(ThreadProc).Start();
	}

	public override void Stop(bool wait)
	{
		threadStop.Set();
		threadHeartbeatStop.Set();
		lock (idToQuote)
		{
			lmax_session?.Stop();
		}
		if (wait)
		{
			threadStopped.WaitOne();
		}
		if (wait)
		{
			threadHeartbeatStopped.WaitOne();
		}
	}

	public override bool IsLoggedIn()
	{
		return loggedIn.WaitOne(0);
	}

	private void ThreadHeartbeat()
	{
		DateTime utcNow = DateTime.UtcNow;
		while (!threadHeartbeatStop.WaitOne(250))
		{
			if (!((DateTime.UtcNow - utcNow).TotalSeconds > 5.0))
			{
				continue;
			}
			utcNow = DateTime.UtcNow;
			lock (idToQuote)
			{
				if (lmax_session != null)
				{
					string token = "token-" + utcNow.ToLongTimeString();
					lock (hbLocker)
					{
						hearbeatToken = token;
					}
					lmax_session.RequestHeartbeat(new HeartbeatRequest(token), () =>
					{
					}, (FailureResponse x) =>
					{
					});
				}
			}
		}
		threadHeartbeatStopped.Set();
	}

	private void ThreadProc()
	{
		LmaxApi lmaxApi = new LmaxApi(url);
		while (!threadStop.WaitOne(250))
		{
			lock (hbLocker)
			{
				hearbeatToken = string.Empty;
				PingMs = null;
			}
			lmaxApi.Login(new LoginRequest(login, password), (ISession _session) =>
			{
				lock (idToQuote)
				{
					lmax_session = _session;
				}
			}, OnLoginFailure);
			lock (idToQuote)
			{
				if (lmax_session != null)
				{
					lmax_session.MarketDataChanged += Session_MarketDataChanged;
					lmax_session.EventStreamFailed += Session_EventStreamFailed;
					lmax_session.EventStreamSessionDisconnected += Session_EventStreamSessionDisconnected;
					lmax_session.HeartbeatReceived += Session_HeartbeatReceived;
					lmax_session.OrderChanged += Lmax_session_OrderChanged;
					lmax_session.Subscribe(new HeartbeatSubscriptionRequest(), OnHeartbeatSubscribeSuccess, OnFailure);
				}
			}
			if (!threadStop.WaitOne(250))
			{
				bool flag = false;
				lock (idToQuote)
				{
					if (lmax_session != null)
					{
						flag = true;
					}
				}
				if (flag)
				{
					loggedIn.Set();
					OnLoggedIn();
					lmax_session.Start();
				}
			}
			int num = 5;
			if (!threadStop.WaitOne(0))
			{
				OnLogWarning(ViewId() + " reconnection in 5 seconds");
			}
			while (!threadStop.WaitOne(1000) && num > 0)
			{
				if (num > 0)
				{
					num--;
				}
			}
			loggedIn.Reset();
			OnLoggedOut();
			lock (idToQuote)
			{
				idToQuote.Clear();
				if (lmax_session != null)
				{
					lmax_session.Logout(OnLogoutSuccess, OnFailure);
					lmax_session.Stop();
					lmax_session = null;
				}
			}
		}
		threadStopped.Set();
	}

	private void OnLoginFailure(FailureResponse failureResponse)
	{
		if (!string.IsNullOrEmpty(failureResponse.Message))
		{
			OnLogError(failureResponse.Message);
		}
	}

	private void OnFailure(FailureResponse failureResponse)
	{
		if (!string.IsNullOrEmpty(failureResponse.Message))
		{
			OnLogError(failureResponse.Message);
		}
	}

	private void Session_MarketDataChanged(OrderBookEvent onOrderBookEvent)
	{
		try
		{
			if (onOrderBookEvent.AskPrices.Count <= 0 || onOrderBookEvent.BidPrices.Count <= 0)
			{
				return;
			}
			TickEventArgs e = null;
			lock (idToQuote)
			{
				e = idToQuote[onOrderBookEvent.InstrumentId.ToString()];
			}
			if (e != null)
			{
				e.Bid = onOrderBookEvent.BidPrices[0].Price;
				e.Ask = onOrderBookEvent.AskPrices[0].Price;
				decimal num = ((e.Ask > 0m) ? (e.Bid / e.Ask) : 0m);
				if (num >= 0.3m && num <= 3m)
				{
					e.BidVolume = onOrderBookEvent.BidPrices[0].Quantity;
					e.AskVolume = onOrderBookEvent.AskPrices[0].Quantity;
					OnTick(e);
				}
			}
		}
		catch
		{
		}
	}

	private void Session_HeartbeatReceived(string token)
	{
		lock (hbLocker)
		{
			_ = token == hearbeatToken;
		}
	}

	private void OnLogoutSuccess()
	{
	}

	private void OnHeartbeatSubscribeSuccess()
	{
	}

	private void OnOrderBookSubscribeSuccess()
	{
	}

	private void Session_EventStreamSessionDisconnected()
	{
		OnLogError(ViewId() + " stream session disconnected");
		lock (idToQuote)
		{
			lmax_session?.Stop();
		}
	}

	private void Session_EventStreamFailed(Exception exception)
	{
		OnLogError(ViewId() + " event stream failed");
		lock (idToQuote)
		{
			lmax_session?.Stop();
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		if (sidParser.CanParse(symbol))
		{
			SymbolId symbolId = sidParser.Parse(symbol);
			symbol = symbolId.Symbol;
			id = symbolId.Id;
			sidParserMode = true;
		}
		lock (idToQuote)
		{
			if (lmax_session != null && int.TryParse(id, out var result))
			{
				symbolToId[sidParserMode ? sidParser.Combine(symbol, id) : symbol] = id;
				if (!idToQuote.ContainsKey(id))
				{
					TickEventArgs value = new TickEventArgs
					{
						Symbol = (sidParserMode ? sidParser.Combine(symbol, id) : symbol),
						SymbolId = id
					};
					idToQuote[id] = value;
					lmax_session.Subscribe(new OrderBookSubscriptionRequest(result), OnOrderBookSubscribeSuccess, OnFailure);
				}
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		if (sidParser.CanParse(symbol))
		{
			id = sidParser.Parse(symbol).Id;
			sidParserMode = true;
		}
		lock (idToQuote)
		{
			if (lmax_session != null)
			{
				idToQuote.ContainsKey(id);
			}
		}
	}

	private void Lmax_session_OrderChanged(Order order)
	{
		lock (idToQuote)
		{
			if (idToQuote.ContainsKey(order.InstrumentId.ToString()))
			{
				TickEventArgs q = idToQuote[order.InstrumentId.ToString()];
				OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Symbol == q.Symbol);
				if (orderInformation != null && order.OrderType == Com.Lmax.Api.Order.OrderType.UNKNOWN)
				{
					Positions.Remove(orderInformation);
					tradeResult = orderInformation;
					closePrice = order.StopReferencePrice.GetValueOrDefault();
					tradeResultReceived.Set();
				}
				if (orderInformation == null && order.OrderType == Com.Lmax.Api.Order.OrderType.MARKET)
				{
					orderInformation = new OrderInformation
					{
						Id = order.InstructionId,
						Symbol = q.Symbol,
						Side = ((order.Quantity < 0m) ? OrderSide.Sell : OrderSide.Buy),
						OpenTime = DateTime.UtcNow,
						Volume = Math.Abs(order.Quantity),
						OpenPrice = order.StopReferencePrice.GetValueOrDefault()
					};
					Positions.Add(orderInformation);
					tradeResult = orderInformation;
					tradeResultReceived.Set();
				}
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (idToQuote)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	private void OnMarketOrderPlaceSuccess(string instructionId)
	{
	}

	private void OnMarketOrderPlaceFailure(FailureResponse response)
	{
		OnLogError(ViewId() + " " + response.Message);
		tradeResult = null;
		tradeResultReceived.Set();
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		tradeResult = null;
		tradeResultReceived.Reset();
		DateTime utcNow = DateTime.UtcNow;
		bool flag = false;
		lock (idToQuote)
		{
			if (lmax_session != null)
			{
				try
				{
					if (symbolToId.TryGetValue(request.Symbol, out var value))
					{
						MarketOrderSpecification marketOrderSpecification = new MarketOrderSpecification(OrderHelper.NextInstructionId(), long.Parse(value), (request.Side == OrderSide.Buy) ? request.Lot : (-request.Lot), TimeInForce.FillOrKill);
						lmax_session.PlaceMarketOrder(marketOrderSpecification, OnMarketOrderPlaceSuccess, OnMarketOrderPlaceFailure);
						flag = true;
					}
				}
				catch
				{
				}
			}
		}
		if (flag)
		{
			int num = 15000;
			while (!tradeResultReceived.WaitOne(250) && !request.CancelToken.WaitOne(0) && IsLoggedIn())
			{
				num -= 250;
				if (num < 0)
				{
					break;
				}
			}
			if (tradeResultReceived.WaitOne(0) && tradeResult != null)
			{
				return new OrderOpenResult
				{
					Id = tradeResult.Id,
					ExecutionTime = DateTime.UtcNow - utcNow,
					OpenPrice = tradeResult.OpenPrice
				};
			}
		}
		return new OrderOpenResult
		{
			Error = "Timeout error"
		};
	}

	private void OnCloseOrderPlaceSuccess(string instructionId)
	{
	}

	private void OnCloseOrderPlaceFailure(FailureResponse response)
	{
		OnLogError(ViewId() + " " + response.Message);
		tradeResult = null;
		tradeResultReceived.Set();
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
		tradeResult = null;
		tradeResultReceived.Reset();
		DateTime utcNow = DateTime.UtcNow;
		bool flag = false;
		lock (idToQuote)
		{
			if (lmax_session != null)
			{
				try
				{
					if (symbolToId.TryGetValue(request.Symbol, out var value))
					{
						ClosingOrderSpecification closingOrderSpecification = new ClosingOrderSpecification(OrderHelper.NextInstructionId(), long.Parse(value), request.OrderId, (request.Side == OrderSide.Buy) ? (-request.Volume) : request.Volume);
						lmax_session.PlaceClosingOrder(closingOrderSpecification, OnCloseOrderPlaceSuccess, OnCloseOrderPlaceFailure);
						flag = true;
					}
				}
				catch
				{
				}
			}
		}
		if (flag)
		{
			int num = 15000;
			while (!tradeResultReceived.WaitOne(250) && IsLoggedIn())
			{
				num -= 250;
				if (num < 0 || request.CancelToken.WaitOne(0))
				{
					break;
				}
			}
			if (tradeResultReceived.WaitOne(0) && tradeResult != null)
			{
				return new OrderCloseResult
				{
					ClosePrice = closePrice,
					ExecutionTime = DateTime.UtcNow - utcNow
				};
			}
		}
		return new OrderCloseResult
		{
			Error = "Timeout error"
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
