using System.IO;
using System.Xml.Serialization;
using Sam.Helpers;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeProcessorSlot
{
	private readonly bool backtest;

	private readonly string storagePath;

	[XmlIgnore]
	public readonly int SlotNumber;

	public double LastDealPrice;

	public SerializableDictionary<string, TradeOrderInformation> Orders = new SerializableDictionary<string, TradeOrderInformation>();

	public TradeProcessorSlot(int number, bool backtest, string storageBasePath)
	{
		SlotNumber = number;
		this.backtest = backtest;
		storagePath = $"{storageBasePath}_{SlotNumber}.xml";
		if (backtest)
		{
			return;
		}
		try
		{
			if (!File.Exists(storagePath))
			{
				return;
			}
			using FileStream stream = new FileStream(storagePath, FileMode.Open);
			if (new XmlSerializer(typeof(TradeProcessorSlot)).Deserialize(stream) is TradeProcessorSlot tradeProcessorSlot)
			{
				Orders = tradeProcessorSlot.Orders;
				LastDealPrice = tradeProcessorSlot.LastDealPrice;
			}
		}
		catch
		{
		}
	}

	public void Save()
	{
		if (backtest)
		{
			return;
		}
		try
		{
			using FileStream stream = new FileStream(storagePath, FileMode.Create);
			new XmlSerializer(typeof(TradeProcessorSlot)).Serialize(stream, this);
		}
		catch
		{
		}
	}
}
