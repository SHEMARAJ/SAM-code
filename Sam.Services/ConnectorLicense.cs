using System;
using System.Collections.Generic;

namespace Sam.Services;

public class ConnectorLicense
{
	public string BrokerCode { get; set; }

	public List<AllowedInstrument> Instruments { get; set; }

	public string DisplayName { get; set; }

	public Type Type { get; set; }
}
