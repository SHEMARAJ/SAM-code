namespace Sam;

internal class ConnectorsConfig(int minCount, int maxCount, bool visible, string name, int connectorNoOffset, bool showInternalProviders)
{
	public int MinimumCount { get; } = minCount;

	public int MaximumCount { get; } = maxCount;

	public bool Visible { get; } = visible;

	public string Name { get; } = name;

	public int ConnectorNoOffset { get; } = connectorNoOffset;

	public bool ShowInternalProviders { get; } = showInternalProviders;
}
