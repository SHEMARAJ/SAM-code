namespace Sam.Connectors.Details.Rithmic;

public sealed class RithmicConnectionRoute
{
	public required string Domain { get; init; }

	public required string DomainServerAddress { get; init; }

	public required string LicenseServerAddress { get; init; }

	public required string LocationBrokerAddress { get; init; }

	public required string LoggerAddress { get; init; }

	public required string LogType { get; init; }

	public required string AdminDomain { get; init; }

	public required string OrdersConnectionPoint { get; init; }

	public required string MarketConnectionPoint { get; init; }

	public required string PnLConnectionPoint { get; init; }

	public required string HistoryConnectionPoint { get; init; }

	public required string IndicatorConnectionPoint { get; init; }

	public required string RepositoryConnectionPoint { get; init; }
}
