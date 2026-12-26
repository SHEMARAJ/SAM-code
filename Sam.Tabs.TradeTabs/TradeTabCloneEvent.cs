using Sam.Models;

namespace Sam.Tabs.TradeTabs;

public class TradeTabCloneEvent : TradeTabEvent
{
	public TabModel Model { get; }

	public string NameToAdd { get; } = " Clone";

	public TradeTabCloneEvent(TabModel model)
	{
		Model = model;
	}

	public TradeTabCloneEvent(TabModel model, string nameToAdd)
	{
		Model = model;
		NameToAdd = " " + nameToAdd;
	}
}
