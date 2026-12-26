namespace Sam.Tabs.TradeTabs;

public interface ITradeTabEventsReceiver
{
	void OnTradeTabEvent(TradeTabEvent @event);
}
