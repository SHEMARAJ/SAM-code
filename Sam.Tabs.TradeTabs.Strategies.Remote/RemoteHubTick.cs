using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public record RemoteHubTick(decimal Bid, decimal Ask, decimal? Equity, List<OrderInformation> Orders);
