using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using QuickFix;
using QuickFix.FIX42;
using QuickFix.Fields;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using Westernpips.Private7;
using Westernpips.Shared.Concurrent;
using Sam.Connectors.Models;

namespace Sam.Connectors.Clients;

internal class CboeItchFixClient : ConnectorBase, IApplication
{
	private class SymbolBook(TickEventArgs tick)
	{
		public class OrderInfo
		{
			public bool Bid;

			public decimal Amount;

			public decimal Price;
		}

		public class PriceInfo
		{
			public decimal Price;

			public decimal Amount;
		}

		public class PriceInfoBidComparer : IComparer<decimal>
		{
			public int Compare(decimal x, decimal y)
			{
				return y.CompareTo(x);
			}
		}

		public class PriceInfoAskComparer : IComparer<decimal>
		{
			public int Compare(decimal x, decimal y)
			{
				return x.CompareTo(y);
			}
		}

		public Dictionary<string, OrderInfo> Orders = new Dictionary<string, OrderInfo>();

		public SortedDictionary<decimal, PriceInfo> Bids = new SortedDictionary<decimal, PriceInfo>(new PriceInfoBidComparer());

		public SortedDictionary<decimal, PriceInfo> Asks = new SortedDictionary<decimal, PriceInfo>(new PriceInfoAskComparer());

		public decimal? Bid;

		public decimal? Ask;

		public TickEventArgs Tick = tick;

		private bool snapshotReceived;

		public TickEventArgs OnTick()
		{
			if (Bid.HasValue && Ask.HasValue && (Bid.Value != Tick.Bid || Ask.Value != Tick.Ask))
			{
				Tick.Bid = Bid.Value;
				Tick.Ask = Ask.Value;
				return Tick;
			}
			return null;
		}

		public void SnapshotReceived()
		{
			snapshotReceived = true;
		}

		public void CancelOrder(string id)
		{
			if (!snapshotReceived || !Orders.TryGetValue(id, out var value))
			{
				return;
			}
			Orders.Remove(id);
			PriceInfo value3;
			if (value.Bid)
			{
				if (Bids.TryGetValue(value.Price, out var value2))
				{
					value2.Amount -= value.Amount;
					if (value2.Amount <= 0m)
					{
						Bids.Remove(value.Price);
						Bid = ((Bids.Count > 0) ? new decimal?(Bids.Keys.First()) : ((decimal?)null));
					}
				}
			}
			else if (Asks.TryGetValue(value.Price, out value3))
			{
				value3.Amount -= value.Amount;
				if (value3.Amount <= 0m)
				{
					Asks.Remove(value.Price);
					Ask = ((Asks.Count > 0) ? new decimal?(Asks.Keys.First()) : ((decimal?)null));
				}
			}
		}

		public void ModifyOrder(string id, decimal amount)
		{
			if (!snapshotReceived || !Orders.TryGetValue(id, out var value))
			{
				return;
			}
			value.Amount -= amount;
			if (value.Amount <= 0m)
			{
				Orders.Remove(id);
			}
			PriceInfo value3;
			if (value.Bid)
			{
				if (Bids.TryGetValue(value.Price, out var value2))
				{
					value2.Amount -= amount;
					if (value2.Amount <= 0m)
					{
						Bids.Remove(value.Price);
						Bid = ((Bids.Count > 0) ? new decimal?(Bids.Keys.First()) : ((decimal?)null));
					}
				}
			}
			else if (Asks.TryGetValue(value.Price, out value3))
			{
				value3.Amount -= amount;
				if (value3.Amount <= 0m)
				{
					Asks.Remove(value.Price);
					Ask = ((Asks.Count > 0) ? new decimal?(Asks.Keys.First()) : ((decimal?)null));
				}
			}
		}

		public void NewOrder(string id, bool bid, decimal price, decimal amount)
		{
			if (!snapshotReceived)
			{
				return;
			}
			OrderInfo value = new OrderInfo
			{
				Amount = amount,
				Price = price,
				Bid = bid
			};
			Orders[id] = value;
			PriceInfo value3;
			if (bid)
			{
				if (Bids.TryGetValue(price, out var value2))
				{
					value2.Amount += amount;
					return;
				}
				Bids[price] = new PriceInfo
				{
					Amount = amount,
					Price = price
				};
				Bid = Bids.Keys.First();
			}
			else if (Asks.TryGetValue(price, out value3))
			{
				value3.Amount += amount;
			}
			else
			{
				Asks[price] = new PriceInfo
				{
					Amount = amount,
					Price = price
				};
				Ask = Asks.Keys.First();
			}
		}
	}

	private record SubscribeCommand(bool Subscribe, string Symbol);

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStoppedIncoming = new ManualResetEvent(initialState: true);

	private readonly ManualResetEvent threadStoppedOutgoing = new ManualResetEvent(initialState: true);

	private readonly Dictionary<string, SymbolBook> symbolToTick = new Dictionary<string, SymbolBook>();

	private readonly CboeItchFixConnectionModel model;

	private ConcurrentQueue<object> outgoing = new ConcurrentQueue<object>();

	private TcpClient tcpClient;

	private readonly string config;

	private SocketInitiator initiator;

	private SessionID lastLoggedSessionIdTR;

	private bool itchLoggedIn;

	private readonly object loginLock = new object();

	private readonly object tradeLock = new object();

	private readonly ManualResetEvent tradeResultReceived = new ManualResetEvent(initialState: false);

	private OrderInformation tradeResult;

	private readonly List<OrderInformation> Positions = new List<OrderInformation>();

	private int uniqueOrderCounter;

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "CBOE ITCHFIX " + model.Login;
	}

	public CboeItchFixClient(CboeItchFixConnectionModel model, string config)
	{
		this.model = new CboeItchFixConnectionModel();
		this.model.From(model);
		this.config = config;
	}

	public override void Start()
	{
		Stop(wait: true);
		threadStop.Reset();
		threadStoppedIncoming.Reset();
		threadStoppedOutgoing.Reset();
		outgoing = new ConcurrentQueue<object>();
		new Thread(ThreadOutgoing).Start();
		if (!model.TradeSession)
		{
			return;
		}
		try
		{
			SessionSettings settings = new SessionSettings(config);
			IMessageStoreFactory storeFactory = new FileStoreFactory(settings);
			if (model.UseLogging)
			{
				ILogFactory logFactoryNullable = new FileLogFactory(settings);
				initiator = new SocketInitiator(this, storeFactory, settings, logFactoryNullable);
			}
			else
			{
				initiator = new SocketInitiator(this, storeFactory, settings);
			}
			initiator.Start();
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public override void Stop(bool wait)
	{
		threadStop.Set();
		if (model.TradeSession)
		{
			try
			{
				if (initiator != null)
				{
					initiator.Stop(!wait);
					initiator.Dispose();
					lock (loginLock)
					{
						lastLoggedSessionIdTR = null;
					}
				}
			}
			catch (Exception ex)
			{
				OnLogError(ViewId() + " " + ex.Message);
			}
		}
		initiator = null;
		threadStoppedIncoming.WaitOne();
		threadStoppedOutgoing.WaitOne();
		outgoing.Dispose();
	}

	public override bool IsLoggedIn()
	{
		lock (loginLock)
		{
			return itchLoggedIn && (!model.TradeSession || lastLoggedSessionIdTR != null);
		}
	}

	private void ThreadIncoming()
	{
		byte[] array = new byte[65536];
		byte[] array2 = new byte[65536];
		int num = 0;
		NetworkStream stream = tcpClient.GetStream();
		while (!threadStop.WaitOne(0))
		{
			try
			{
				int num2 = stream.Read(array, 0, 65536);
				for (int i = 0; i < num2; i++)
				{
					if (num < array2.Length)
					{
						array2[num++] = array[i];
						if (array[i] == 10)
						{
							TranslatePacket(array2, 0, num);
							num = 0;
						}
					}
				}
			}
			catch
			{
			}
		}
		threadStoppedIncoming.Set();
	}

	private void ThreadOutgoing()
	{
		DateTime dateTime = DateTime.UtcNow;
		DateTime dateTime2 = DateTime.UtcNow.AddDays(-1.0);
		tcpClient = new TcpClient
		{
			NoDelay = true
		};
		tcpClient.Client.ReceiveTimeout = 10000;
		tcpClient.Client.SendTimeout = 10000;
		try
		{
			tcpClient.Connect(new IPEndPoint(IPAddress.Parse(model.HostQuote), model.PortQuote));
		}
		catch
		{
		}
		new Thread(ThreadIncoming).Start();
		while (!threadStop.WaitOne(100))
		{
			DateTime utcNow = DateTime.UtcNow;
			if (itchLoggedIn)
			{
				if ((utcNow - dateTime).TotalSeconds >= 1.0)
				{
					byte[] array = CreateHeartbeatPacket().ToArray();
					try
					{
						tcpClient.GetStream().Write(array, 0, array.Length);
					}
					catch
					{
					}
					dateTime = utcNow;
				}
			}
			else if ((utcNow - dateTime2).TotalSeconds > 5.0)
			{
				byte[] array2 = CreateLoginPacket().ToArray();
				try
				{
					tcpClient.GetStream().Write(array2, 0, array2.Length);
				}
				catch
				{
				}
				dateTime2 = utcNow;
			}
			if (!(outgoing.TryDequeue(0) is SubscribeCommand subscribeCommand))
			{
				continue;
			}
			byte[][] array3 = CreateBookSubscribePackets(subscribeCommand.Subscribe, subscribeCommand.Symbol).ToArray();
			foreach (byte[] array4 in array3)
			{
				try
				{
					tcpClient.GetStream().Write(array4, 0, array4.Length);
				}
				catch
				{
				}
			}
		}
		if (itchLoggedIn)
		{
			byte[] array5 = CreateLogoutPacket().ToArray();
			try
			{
				tcpClient.GetStream().Write(array5, 0, array5.Length);
			}
			catch
			{
			}
		}
		try
		{
			tcpClient.Close();
			tcpClient.Dispose();
		}
		catch
		{
		}
		threadStoppedOutgoing.Set();
	}

	private List<byte> CreateLoginPacket()
	{
		List<byte> list = new List<byte>();
		list.Add(76);
		string s = model.Login.PadRight(40);
		string s2 = model.Password.PadRight(40);
		list.AddRange(Encoding.ASCII.GetBytes(s));
		list.AddRange(Encoding.ASCII.GetBytes(s2));
		list.Add(84);
		list.Add(32);
		list.Add(48);
		list.AddRange(Encoding.ASCII.GetBytes("      "));
		list.Add(48);
		list.Add(10);
		return list;
	}

	private static List<byte> CreateHeartbeatPacket()
	{
		return new List<byte> { 82, 10 };
	}

	private static List<byte[]> CreateBookSubscribePackets(bool subscribe, string symbol)
	{
		List<byte[]> list = new List<byte[]>();
		List<byte> list2 = new List<byte>();
		list2.Add((byte)(subscribe ? 65 : 66));
		list2.AddRange(Encoding.ASCII.GetBytes(symbol.PadRight(7)));
		list2.Add(10);
		list.Add(list2.ToArray());
		if (subscribe)
		{
			byte b = 77;
			byte[] bytes = Encoding.ASCII.GetBytes(symbol.PadRight(7));
			int num = 2 + bytes.Length;
			List<byte> list3 = new List<byte>(num);
			CollectionsMarshal.SetCount(list3, num);
			Span<byte> span = CollectionsMarshal.AsSpan(list3);
			int num2 = 0;
			span[num2] = b;
			num2++;
			ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(bytes);
			readOnlySpan.CopyTo(span.Slice(num2, readOnlySpan.Length));
			num2 += readOnlySpan.Length;
			span[num2] = 10;
			list2 = list3;
			list.Add(list2.ToArray());
		}
		return list;
	}

	private static List<byte> CreateLogoutPacket()
	{
		return new List<byte> { 79, 10 };
	}

	private void TranslatePacket(byte[] data, int offset, int len)
	{
		byte b = data[offset];
		switch (b)
		{
		case 72:
			return;
		case 74:
			lock (loginLock)
			{
				itchLoggedIn = false;
			}
			OnLoggedOut();
			return;
		case 65:
			if (len == 12)
			{
				lock (loginLock)
				{
					itchLoggedIn = true;
				}
				if (!model.TradeSession || lastLoggedSessionIdTR != null)
				{
					OnLoggedIn();
				}
				return;
			}
			break;
		}
		if (b == 69 && len >= 101)
		{
			string message = Encoding.ASCII.GetString(data, offset + 1, 100);
			OnLogError(message);
		}
		else
		{
			if (b != 83 || len < 11)
			{
				return;
			}
			byte b2 = data[10];
			if (b2 == 83)
			{
				if (len == 22)
				{
					return;
				}
				try
				{
					int num = int.Parse(Encoding.ASCII.GetString(data, 11, 6));
					if (len == num + 18 && int.Parse(Encoding.ASCII.GetString(data, 17, 4)) == 1)
					{
						string key = Encoding.ASCII.GetString(data, 21, 7);
						lock (symbolToTick)
						{
							if (symbolToTick.TryGetValue(key, out var value))
							{
								value.SnapshotReceived();
								int num2 = 28;
								int num3 = int.Parse(Encoding.ASCII.GetString(data, num2, 4));
								num2 += 4;
								for (int i = 0; i < num3; i++)
								{
									decimal price = decimal.Parse(Encoding.ASCII.GetString(data, num2, 10), CultureInfo.InvariantCulture);
									num2 += 10;
									int num4 = int.Parse(Encoding.ASCII.GetString(data, num2, 4));
									num2 += 4;
									for (int j = 0; j < num4; j++)
									{
										decimal amount = decimal.Parse(Encoding.ASCII.GetString(data, num2, 16), CultureInfo.InvariantCulture);
										num2 += 16;
										string id = Encoding.ASCII.GetString(data, num2, 15).Trim();
										num2 += 15;
										value.NewOrder(id, bid: true, price, amount);
									}
								}
								int num5 = int.Parse(Encoding.ASCII.GetString(data, num2, 4));
								num2 += 4;
								for (int k = 0; k < num5; k++)
								{
									decimal price2 = decimal.Parse(Encoding.ASCII.GetString(data, num2, 10), CultureInfo.InvariantCulture);
									num2 += 10;
									int num6 = int.Parse(Encoding.ASCII.GetString(data, num2, 4));
									num2 += 4;
									for (int l = 0; l < num6; l++)
									{
										decimal amount2 = decimal.Parse(Encoding.ASCII.GetString(data, num2, 16), CultureInfo.InvariantCulture);
										num2 += 16;
										string id2 = Encoding.ASCII.GetString(data, num2, 15).Trim();
										num2 += 15;
										value.NewOrder(id2, bid: false, price2, amount2);
									}
								}
								OnTick(value);
							}
						}
					}
				}
				catch
				{
				}
			}
			if (b2 == 78)
			{
				try
				{
					int num7 = 11;
					bool bid = data[num7] == 66;
					num7++;
					string key2 = Encoding.ASCII.GetString(data, num7, 7);
					num7 += 7;
					string id3 = Encoding.ASCII.GetString(data, num7, 15).Trim();
					num7 += 15;
					decimal price3 = decimal.Parse(Encoding.ASCII.GetString(data, num7, 10), CultureInfo.InvariantCulture);
					num7 += 10;
					decimal amount3 = decimal.Parse(Encoding.ASCII.GetString(data, num7, 16), CultureInfo.InvariantCulture);
					num7 += 16;
					lock (symbolToTick)
					{
						if (symbolToTick.TryGetValue(key2, out var value2))
						{
							value2.NewOrder(id3, bid, price3, amount3);
							OnTick(value2);
						}
					}
				}
				catch
				{
				}
			}
			if (b2 == 77)
			{
				try
				{
					int num8 = 11;
					string key3 = Encoding.ASCII.GetString(data, num8, 7);
					num8 += 7;
					string id4 = Encoding.ASCII.GetString(data, num8, 15).Trim();
					num8 += 15;
					decimal amount4 = decimal.Parse(Encoding.ASCII.GetString(data, num8, 16), CultureInfo.InvariantCulture);
					num8 += 16;
					lock (symbolToTick)
					{
						if (symbolToTick.TryGetValue(key3, out var value3))
						{
							value3.ModifyOrder(id4, amount4);
							OnTick(value3);
						}
					}
				}
				catch
				{
				}
			}
			if (b2 != 88)
			{
				return;
			}
			try
			{
				int num9 = 11;
				string key4 = Encoding.ASCII.GetString(data, num9, 7);
				num9 += 7;
				string id5 = Encoding.ASCII.GetString(data, num9, 15).Trim();
				num9 += 15;
				lock (symbolToTick)
				{
					if (symbolToTick.TryGetValue(key4, out var value4))
					{
						value4.CancelOrder(id5);
						OnTick(value4);
					}
				}
			}
			catch
			{
			}
		}
	}

	private void OnTick(SymbolBook book)
	{
		TickEventArgs e = book.OnTick();
		if (e != null)
		{
			OnTick(e);
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (symbolToTick)
		{
			if (!symbolToTick.ContainsKey(symbol))
			{
				TickEventArgs tick = new TickEventArgs
				{
					Symbol = symbol
				};
				symbolToTick[symbol] = new SymbolBook(tick);
				outgoing.Enqueue(new SubscribeCommand(Subscribe: true, symbol));
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (symbolToTick)
		{
			if (symbolToTick.TryGetValue(symbol, out var _))
			{
				symbolToTick.Remove(symbol);
				outgoing.Enqueue(new SubscribeCommand(Subscribe: false, symbol));
			}
		}
	}

	private string GenerateClOrdId(string side)
	{
		string result = side + DateTime.UtcNow.ToString("yyyyMMddHHmmss" + uniqueOrderCounter.ToString("00"));
		uniqueOrderCounter++;
		if (uniqueOrderCounter >= 100)
		{
			uniqueOrderCounter = 0;
		}
		return result;
	}

	public void OnCreate(SessionID sessionID)
	{
	}

	public void OnLogon(SessionID sessionID)
	{
		bool flag = false;
		lock (loginLock)
		{
			lastLoggedSessionIdTR = sessionID;
			flag = itchLoggedIn;
		}
		if (flag)
		{
			OnLoggedIn();
		}
	}

	public void OnLogout(SessionID sessionID)
	{
		lock (loginLock)
		{
			lastLoggedSessionIdTR = null;
		}
		lock (Positions)
		{
			Positions.Clear();
		}
		OnLoggedOut();
	}

	public void FromAdmin(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public void ToAdmin(QuickFix.Message message, SessionID sessionID)
	{
		if (message.Header.GetString(35) == "A")
		{
			message.SetField(new Username(model.LoginTrade));
			message.SetField(new Password(model.PasswordTrade));
			message.SetField(new ResetSeqNumFlag(val: true));
		}
	}

	public void FromApp(QuickFix.Message message, SessionID sessionID)
	{
		Crack(message, sessionID);
	}

	public void ToApp(QuickFix.Message message, SessionID sessionID)
	{
	}

	private void Crack(QuickFix.Message message, SessionID sessionID)
	{
		if (message is ExecutionReport ex)
		{
			OnExecutionReport(ex, sessionID);
		}
	}

	private void OnExecutionReport(ExecutionReport ex, SessionID _)
	{
		char c = ex.GetChar(39);
		string pid = ex.Symbol.Value;
		bool flag = ex.GetString(11)[0] == 'C';
		OrderSide orderSide = ((ex.Side.Value != '1') ? OrderSide.Sell : OrderSide.Buy);
		lock (Positions)
		{
			bool flag2 = false;
			if ((c == '2' || c == '4') && ex.IsSetAvgPx() && ex.IsSetCumQty())
			{
				decimal value = ex.CumQty.Value;
				if (value > 0m)
				{
					OrderInformation orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == pid);
					if (orderInformation == null && !flag)
					{
						orderInformation = new OrderInformation
						{
							Id = pid,
							Symbol = pid,
							Side = orderSide,
							OpenTime = DateTime.UtcNow
						};
						Positions.Add(orderInformation);
					}
					if (orderInformation != null)
					{
						orderInformation.OpenPrice = ex.GetDecimal(6);
						if (orderInformation.Side != orderSide)
						{
							orderInformation.Volume -= value;
							if (orderInformation.Volume <= 0m)
							{
								Positions.Remove(orderInformation);
							}
						}
						else
						{
							orderInformation.Volume = value;
						}
						flag2 = true;
						tradeResult = orderInformation;
						tradeResultReceived.Set();
					}
				}
			}
			if ((c == '4' || c == '8') && !flag2)
			{
				tradeResult = null;
				tradeResultReceived.Set();
			}
			if (c == 'C' && !flag2)
			{
				tradeResult = null;
				tradeResultReceived.Set();
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		lock (Positions)
		{
			return Positions.Where((OrderInformation x) => x.Symbol == symbol).ToList();
		}
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			string text = GenerateClOrdId("O");
			char c = '1';
			if (request.Type == OrderType.Limit)
			{
				c = '2';
			}
			if (request.Type == OrderType.Stop)
			{
				c = '3';
			}
			NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(text), new HandlInst('1'), new Symbol(request.Symbol), new Side((request.Side == OrderSide.Buy) ? '1' : '2'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
			newOrderSingle.SetField(new OrderQty(request.Lot));
			if (request.Fill == FillPolicy.IOC)
			{
				newOrderSingle.SetField(new TimeInForce('3'));
			}
			else if (request.Fill == FillPolicy.FILL)
			{
				newOrderSingle.SetField(new TimeInForce('0'));
			}
			else
			{
				newOrderSingle.SetField(new TimeInForce('3'));
			}
			if (c == '2')
			{
				newOrderSingle.SetField(new Price(request.Price));
			}
			if (c == '3')
			{
				newOrderSingle.SetField(new StopPx(request.Price));
			}
			if (!string.IsNullOrEmpty(request.QuoteId))
			{
				newOrderSingle.SetField(new QuoteID(request.QuoteId));
			}
			tradeResult = null;
			tradeResultReceived.Reset();
			try
			{
				if (lastLoggedSessionIdTR != null)
				{
					Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
					while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
					{
					}
					if (tradeResultReceived.WaitOne(0) && tradeResult != null)
					{
						return new OrderOpenResult
						{
							Id = text,
							ExecutionTime = DateTime.UtcNow - utcNow,
							OpenPrice = tradeResult.OpenPrice
						};
					}
				}
			}
			catch (Exception ex)
			{
				return new OrderOpenResult
				{
					Error = ex.Message
				};
			}
		}
		return new OrderOpenResult
		{
			Error = "Timeout error."
		};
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
		DateTime utcNow = DateTime.UtcNow;
		lock (tradeLock)
		{
			OrderInformation orderInformation = null;
			lock (Positions)
			{
				orderInformation = Positions.FirstOrDefault((OrderInformation x) => x.Id == request.OrderId);
			}
			if (orderInformation != null)
			{
				char c = '1';
				if (request.Type == OrderType.Limit)
				{
					c = '2';
				}
				if (request.Type == OrderType.Stop)
				{
					c = '3';
				}
				NewOrderSingle newOrderSingle = new NewOrderSingle(new ClOrdID(GenerateClOrdId("C")), new HandlInst('1'), new Symbol(request.Symbol), new Side((orderInformation.Side == OrderSide.Buy) ? '2' : '1'), new TransactTime(DateTime.UtcNow, showMilliseconds: true), new OrdType(c));
				newOrderSingle.SetField(new OrderQty(request.Volume));
				if (request.Fill == FillPolicy.IOC)
				{
					newOrderSingle.SetField(new TimeInForce('3'));
				}
				else if (request.Fill == FillPolicy.FOK)
				{
					newOrderSingle.SetField(new TimeInForce('0'));
				}
				else
				{
					newOrderSingle.SetField(new TimeInForce('3'));
				}
				if (c == '2')
				{
					newOrderSingle.SetField(new Price(request.Price));
				}
				if (c == '3')
				{
					newOrderSingle.SetField(new StopPx(request.Price));
				}
				if (!string.IsNullOrEmpty(request.QuoteId))
				{
					newOrderSingle.SetField(new QuoteID(request.QuoteId));
				}
				tradeResult = null;
				tradeResultReceived.Reset();
				try
				{
					if (lastLoggedSessionIdTR != null)
					{
						Session.SendToTarget(newOrderSingle, lastLoggedSessionIdTR);
						while (!tradeResultReceived.WaitOne(250) && IsLoggedIn() && !request.CancelToken.WaitOne(0))
						{
						}
						if (tradeResultReceived.WaitOne(0) && tradeResult != null)
						{
							return new OrderCloseResult
							{
								ClosePrice = tradeResult.OpenPrice,
								ExecutionTime = DateTime.UtcNow - utcNow
							};
						}
					}
				}
				catch (Exception ex)
				{
					return new OrderCloseResult
					{
						Error = ex.Message
					};
				}
			}
		}
		return new OrderCloseResult
		{
			Error = "Timeout error."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}

	public void SendCancelOrderRequest(string clientOrderId, string symbol, OrderSide side)
	{
		if (!string.IsNullOrEmpty(clientOrderId))
		{
			OrderCancelRequest orderCancelRequest = new OrderCancelRequest();
			orderCancelRequest.SetField(new OrigClOrdID(clientOrderId));
			orderCancelRequest.SetField(new ClOrdID(GenerateClOrdId("")));
			orderCancelRequest.SetField(new TransactTime(DateTime.UtcNow, showMilliseconds: true));
			orderCancelRequest.SetField(new Symbol(symbol));
			orderCancelRequest.SetField(new Side((side == OrderSide.Buy) ? '2' : '1'));
			Session.SendToTarget(orderCancelRequest, lastLoggedSessionIdTR);
		}
	}
}
