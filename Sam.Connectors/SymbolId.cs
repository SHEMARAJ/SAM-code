namespace Sam.Connectors;

public class SymbolId(string symbol, string id)
{
	public string Symbol { get; } = symbol;

	public string Id { get; } = id;

	public int IntId()
	{
		if (int.TryParse(Id, out var result))
		{
			return result;
		}
		return 0;
	}
}
