using System.Collections.Generic;
using System.Diagnostics;

namespace Sam.Services;

[DebuggerDisplay("{Name} - {Id}")]
public class AllowedInstrument : IComparer<AllowedInstrument>
{
	public string Name { get; set; }

	public string Id { get; set; }

	public AllowedInstrument()
	{
	}

	public AllowedInstrument(string name, string id)
	{
		Name = name;
		Id = id;
	}

	public int Compare(AllowedInstrument x, AllowedInstrument y)
	{
		return string.Compare(x.Name, y.Name);
	}
}
