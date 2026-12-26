using Sam.Connectors;

namespace Sam.Tabs.TradeTabs;

public interface ITradeTabInterface
{
	void InitializeTab(ITradeTabEventsReceiver eventsReceiver);

	void RestoreNullCombo(ConnectionModelBase cm);

	void Start();

	void Stop(bool wait);
}
