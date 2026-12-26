using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public record RemoteHubCloseResult(OrderCloseResult Res, List<OrderInformation> Orders);
