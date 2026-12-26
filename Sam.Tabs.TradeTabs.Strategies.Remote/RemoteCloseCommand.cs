using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public record RemoteCloseCommand(FillPolicy Fill, string OrderId, decimal Price, decimal Volume, OrderSide Side, int Slippage, OrderType Type, int LifetimeMs, int Digits, int Magic, int PlacedType, string Comment, string QuoteId);
