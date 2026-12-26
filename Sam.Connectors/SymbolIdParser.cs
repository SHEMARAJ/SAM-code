namespace Sam.Connectors;

public class SymbolIdParser(string divider = "##")
{
	public SymbolId Parse(string symbolId)
	{
		string[] array = symbolId.Split(divider);
		if (array != null && array.Length >= 2)
		{
			return new SymbolId(array[0], array[1]);
		}
		return new SymbolId(symbolId, "0");
	}

	public bool CanParse(string symbolId)
	{
		return symbolId.Contains(divider);
	}

	public string Combine(string symbol, string id)
	{
		return symbol + divider + id;
	}
}
