using System.ComponentModel;

namespace Sam.Connectors.Models;

public enum RithmicSystem
{
	[Description("Rithmic 01")]
	RITHMIC_01,
	[Description("Rithmic Paper Trading")]
	RITHMIC_PAPER_TRADING,
	[Description("Rithmic 04 Colo")]
	RITHMIC_04_COLO,
	[Description("Rithmic Test")]
	RITHMIC_TEST,
	[Description("TopstepTrader")]
	TOPSTEP_TRADER,
	[Description("MES Capital")]
	MES_CAPITAL,
	[Description("T3 Trading")]
	T3_TRADING,
	[Description("SpeedUp")]
	SPEED_UP,
	[Description("Tradeify")]
	TRADEIFY
}
