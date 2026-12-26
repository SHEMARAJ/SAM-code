using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public record RemoteHubOpenResult(OrderOpenResult Res, List<OrderInformation> Orders);
