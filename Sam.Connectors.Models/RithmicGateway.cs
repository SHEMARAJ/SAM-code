using System.ComponentModel;

namespace Sam.Connectors.Models;

public enum RithmicGateway
{
	[Description("Aurora Area")]
	AURORA_AREA,
	[Description("Chicago Area")]
	CHICAGO_AREA,
	[Description("Colo 75")]
	COLO_75,
	[Description("Europe")]
	EUROPE,
	[Description("Frankfurt")]
	FRANKFURT,
	[Description("Singapore")]
	SINGAPORE,
	[Description("Tokyo")]
	TOKYO1,
	[Description("Tokyo 2")]
	TOKYO2,
	[Description("Hong Kong")]
	HONG_KONG,
	[Description("Sydney")]
	SYDNEY,
	[Description("US East")]
	US_EAST,
	[Description("US West")]
	US_WEST,
	[Description("MDP3 Summary")]
	MDP3,
	[Description("Sao Paolo")]
	SAO_PAOLO,
	[Description("Satellite Link")]
	SATELLITE_LINK,
	[Description("Aurora")]
	AURORA,
	[Description("Secaucus")]
	SECAUCUS,
	[Description("Orangeburg")]
	ORANGEBURG
}
