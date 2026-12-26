using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Westernpips.Private7;
using Westernpips.Shared.Concurrent;
using Sam.Connectors.Models;

namespace Sam.Connectors.Clients;

public class FastMatchClient(string ip, int port, string login, string password, FastMatchConnectionType connectionType) : ConnectorBase
{
	private record SubscribeCommand(bool Subscribe, string Symbol, uint SubscribeId);

	private readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent threadStoppedIncoming = new ManualResetEvent(initialState: true);

	private readonly ManualResetEvent threadStoppedOutgoing = new ManualResetEvent(initialState: true);

	private readonly ManualResetEvent loggedIn = new ManualResetEvent(initialState: false);

	private string sessionId;

	private string nextSeqNumber;

	private uint udpNo;

	private uint currentSubscribeId;

	private readonly Dictionary<string, TickEventArgs> symbolToTick = new Dictionary<string, TickEventArgs>();

	private readonly Dictionary<short, TickEventArgs> idToTick = new Dictionary<short, TickEventArgs>();

	private TcpClient tcpClient;

	private UdpClient udpClient;

	private ConcurrentQueue<object> outgoing = new ConcurrentQueue<object>();

	private readonly DateTime unixTimeBegin = new DateTime(1970, 1, 1);

	private readonly long unixMsDivider = 10000000L;

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "FASTMATCH " + login;
	}

	public override void Start()
	{
		Stop(wait: true);
		threadStop.Reset();
		threadStoppedIncoming.Reset();
		threadStoppedOutgoing.Reset();
		outgoing = new ConcurrentQueue<object>();
		new Thread(ThreadOutgoing).Start();
	}

	public override void Stop(bool wait)
	{
		threadStop.Set();
		threadStoppedIncoming.WaitOne();
		threadStoppedOutgoing.WaitOne();
		outgoing.Dispose();
	}

	public override bool IsLoggedIn()
	{
		return loggedIn.WaitOne(0);
	}

	private void ThreadIncoming()
	{
		IPEndPoint remoteEP = new IPEndPoint(0L, 0);
		byte[] array = new byte[65536];
		NetworkStream networkStream = null;
		if (connectionType == FastMatchConnectionType.TCP)
		{
			try
			{
				networkStream = tcpClient.GetStream();
			}
			catch
			{
			}
		}
		while (!threadStop.WaitOne(0))
		{
			try
			{
				if (networkStream == null)
				{
					byte[] array2 = udpClient.Receive(ref remoteEP);
					if (array2 != null && array2.Length >= 6)
					{
						int num = BitConverter.ToInt16(array, 4);
						if (num > 0 && array2.Length == num + 6)
						{
							TranslatePacket(array2, 6, num);
						}
					}
				}
				else if (networkStream.Read(array, 0, 2) == 2)
				{
					int num2 = BitConverter.ToInt16(array, 0);
					if (num2 > 0 && networkStream.Read(array, 0, num2) == num2)
					{
						TranslatePacket(array, 0, num2);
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
		IPEndPoint endPoint = new IPEndPoint(IPAddress.Parse(ip), port);
		DateTime dateTime = DateTime.UtcNow;
		DateTime dateTime2 = DateTime.UtcNow.AddDays(-1.0);
		loggedIn.Reset();
		udpNo = 0u;
		nextSeqNumber = "                   1";
		currentSubscribeId = 1u;
		if (connectionType == FastMatchConnectionType.UDP)
		{
			udpClient = new UdpClient();
			udpClient.Client.ReceiveTimeout = 10000;
			udpClient.Client.SendTimeout = 10000;
		}
		else
		{
			tcpClient = new TcpClient
			{
				NoDelay = true
			};
			tcpClient.Client.ReceiveTimeout = 10000;
			tcpClient.Client.SendTimeout = 10000;
			try
			{
				tcpClient.Connect(new IPEndPoint(IPAddress.Parse(ip), port));
			}
			catch
			{
			}
		}
		new Thread(ThreadIncoming).Start();
		while (!threadStop.WaitOne(100))
		{
			DateTime utcNow = DateTime.UtcNow;
			if (loggedIn.WaitOne(0))
			{
				if ((utcNow - dateTime).TotalSeconds >= 0.5)
				{
					byte[] array = CreateHeartbeatPacket().ToArray();
					try
					{
						if (connectionType == FastMatchConnectionType.UDP)
						{
							udpClient.Send(array, endPoint);
						}
						else
						{
							tcpClient.GetStream().Write(array, 0, array.Length);
						}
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
					if (connectionType == FastMatchConnectionType.UDP)
					{
						udpClient.Send(array2, endPoint);
					}
					else
					{
						tcpClient.GetStream().Write(array2, 0, array2.Length);
					}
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
			byte[] array3 = CreateBookSubscribePacket(subscribeCommand.Subscribe, subscribeCommand.Symbol, subscribeCommand.SubscribeId).ToArray();
			try
			{
				if (connectionType == FastMatchConnectionType.UDP)
				{
					udpClient.Send(array3, endPoint);
				}
				else
				{
					tcpClient.GetStream().Write(array3, 0, array3.Length);
				}
			}
			catch
			{
			}
		}
		if (loggedIn.WaitOne(0))
		{
			byte[] array4 = CreateLogoutPacket().ToArray();
			try
			{
				if (connectionType == FastMatchConnectionType.UDP)
				{
					udpClient.Send(array4, endPoint);
				}
				else
				{
					tcpClient.GetStream().Write(array4, 0, array4.Length);
				}
			}
			catch
			{
			}
		}
		try
		{
			if (connectionType == FastMatchConnectionType.UDP)
			{
				udpClient.Close();
				udpClient.Dispose();
			}
			else
			{
				tcpClient.Close();
				tcpClient.Dispose();
			}
		}
		catch
		{
		}
		threadStoppedOutgoing.Set();
	}

	private uint Next_udp_no()
	{
		uint result = udpNo;
		if (udpNo == uint.MaxValue)
		{
			udpNo = 0u;
			return result;
		}
		udpNo++;
		return result;
	}

	private List<byte> CreateLoginPacket()
	{
		List<byte> list = new List<byte>();
		if (connectionType == FastMatchConnectionType.UDP)
		{
			list.AddRange(BitConverter.GetBytes(Next_udp_no()));
		}
		list.AddRange(BitConverter.GetBytes((short)49));
		list.Add(76);
		list.AddRange(BitConverter.GetBytes((short)1));
		list.AddRange(Encoding.UTF8.GetBytes(login));
		list.AddRange(Encoding.UTF8.GetBytes(password));
		string s = DateTime.UtcNow.ToString("yyyy-MM-dd");
		list.AddRange(Encoding.UTF8.GetBytes(s));
		list.AddRange(Encoding.UTF8.GetBytes(nextSeqNumber));
		return list;
	}

	private List<byte> CreateHeartbeatPacket()
	{
		List<byte> list = new List<byte>();
		if (connectionType == FastMatchConnectionType.UDP)
		{
			list.AddRange(BitConverter.GetBytes(Next_udp_no()));
		}
		list.AddRange(BitConverter.GetBytes((short)1));
		list.Add(82);
		return list;
	}

	private long Timestamp()
	{
		return (DateTime.UtcNow - unixTimeBegin).Ticks / unixMsDivider;
	}

	private List<byte> CreateBookSubscribePacket(bool subscribe, string symbol, uint subscribeId)
	{
		List<byte> list = new List<byte>();
		if (connectionType == FastMatchConnectionType.UDP)
		{
			list.AddRange(BitConverter.GetBytes(Next_udp_no()));
		}
		list.AddRange(BitConverter.GetBytes((short)42));
		list.Add(85);
		list.AddRange(BitConverter.GetBytes(Timestamp()));
		list.Add(0);
		list.Add(1);
		list.Add(83);
		List<byte> list2 = Encoding.UTF8.GetBytes(symbol).ToList();
		while (list2.Count < 12)
		{
			list2.Add(0);
		}
		list.AddRange(list2);
		list.Add(53);
		list.AddRange(BitConverter.GetBytes(subscribeId));
		list.AddRange(Encoding.UTF8.GetBytes(sessionId));
		if (subscribe)
		{
			list.Add(49);
		}
		else
		{
			list.Add(50);
		}
		list.Add(50);
		list.Add(49);
		return list;
	}

	private List<byte> CreateLogoutPacket()
	{
		List<byte> list = new List<byte>();
		if (connectionType == FastMatchConnectionType.UDP)
		{
			list.AddRange(BitConverter.GetBytes(Next_udp_no()));
		}
		list.AddRange(BitConverter.GetBytes((short)1));
		list.Add(79);
		return list;
	}

	private void TranslatePacket(byte[] data, int offset, int len)
	{
		byte b = data[offset];
		switch (b)
		{
		case 72:
			return;
		case 90:
			loggedIn.Reset();
			OnLoggedOut();
			return;
		case 65:
			if (len == 31)
			{
				sessionId = Encoding.UTF8.GetString(data, offset + 1, 10);
				nextSeqNumber = Encoding.UTF8.GetString(data, offset + 11, 20);
				loggedIn.Set();
				OnLoggedIn();
				return;
			}
			break;
		}
		if (b == 83 && len == 42 && data[offset + 11] == 82 && data[offset + 40] == 49)
		{
			string text = Encoding.UTF8.GetString(data, offset + 12, 12);
			text = text.Replace("\0", "");
			short key = BitConverter.ToInt16(data, offset + 24);
			lock (symbolToTick)
			{
				if (symbolToTick.TryGetValue(text, out var value))
				{
					value.SymbolId = key.ToString();
					idToTick[key] = value;
				}
				return;
			}
		}
		if (b != 83 || len <= 14)
		{
			return;
		}
		try
		{
			int num = offset + 11;
			while (num < len)
			{
				if (data[num] == 66)
				{
					short key2 = BitConverter.ToInt16(data, num + 1);
					TickEventArgs e = null;
					lock (symbolToTick)
					{
						if (idToTick.TryGetValue(key2, out var value2))
						{
							e = value2;
						}
					}
					num += 3;
					byte b2 = data[num];
					num++;
					BitConverter.ToUInt32(data, num);
					num += 4;
					for (int i = 0; i < b2; i++)
					{
						if (data[num] == 80)
						{
							num += 21;
							decimal num2 = (decimal)BitConverter.ToUInt32(data, num) / 100000.0m;
							num += 4;
							bool flag = data[num] == 49;
							num += 3;
							if (e != null)
							{
								if (flag)
								{
									e.Bid = num2;
								}
								else
								{
									e.Ask = num2;
								}
							}
						}
						else
						{
							if (data[num] != 67)
							{
								return;
							}
							num += 5;
						}
					}
					if (e != null && e.Bid > 0m && e.Ask > 0m)
					{
						OnTick(e);
					}
					continue;
				}
				if (data[num] != 85)
				{
					break;
				}
				short key3 = BitConverter.ToInt16(data, num + 1);
				lock (symbolToTick)
				{
					if (idToTick.TryGetValue(key3, out var value3))
					{
						value3.Bid = (decimal)BitConverter.ToUInt32(data, num + 3) / 100000.0m;
						value3.Ask = (decimal)BitConverter.ToUInt32(data, num + 7) / 100000.0m;
						OnTick(value3);
					}
				}
				num += 11;
			}
		}
		catch
		{
		}
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (symbolToTick)
		{
			if (!symbolToTick.ContainsKey(symbol))
			{
				TickEventArgs value = new TickEventArgs
				{
					Symbol = symbol,
					SubscriptionId = currentSubscribeId.ToString()
				};
				symbolToTick[symbol] = value;
				outgoing.Enqueue(new SubscribeCommand(Subscribe: true, symbol, currentSubscribeId++));
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (symbolToTick)
		{
			if (symbolToTick.TryGetValue(symbol, out var value))
			{
				symbolToTick.Remove(symbol);
				if (!string.IsNullOrEmpty(value.SymbolId))
				{
					short key = short.Parse(value.SymbolId);
					idToTick.Remove(key);
				}
				outgoing.Enqueue(new SubscribeCommand(Subscribe: false, value.Symbol, uint.Parse(value.SubscriptionId)));
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		return new List<OrderInformation>();
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		return new OrderOpenResult
		{
			Error = "Not implemented."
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
		return new OrderCloseResult
		{
			Error = "Not implemented."
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
