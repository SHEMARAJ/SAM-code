using Westernpips.Private7;

namespace Sam.Tabs.TradeTabs.Strategies.Remote;

public record RemoteOpenCommand(FillPolicy Fill, decimal Price, decimal Lot, OrderSide Side, int Slippage, OrderType Type, int LifetimeMs, int Digits, int Magic, int PlacedType, string Comment, string QuoteId, int Track);
