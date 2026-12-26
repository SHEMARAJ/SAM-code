namespace Sam.Tabs.TradeTabs.TradeProcessor;

public interface ITradeProcessorListener
{
	void CommandCompleted(TradeProcessor trade, TradeCommand command);

	void RequestStop()
	{
	}
}
