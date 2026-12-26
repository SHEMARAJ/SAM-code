using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Tabs.TradeTabs.Controllers;

public sealed class SlippageController
{
	private readonly SlippageControlModel settings = new SlippageControlModel();

	private long total;

	private long consecutive;

	private bool triggered;

	public SlippageController(SlippageControlModel model)
	{
		settings.From(model);
	}

	public bool Process(int slippagePt)
	{
		if (triggered)
		{
			return true;
		}
		if (!settings.Enabled || settings.SlippageControlPt <= 0 || (settings.MaxExecutionsCountAboveThreshold <= 0 && settings.MaxConsecutiveExecutionsCountAboveThreshold <= 0))
		{
			return false;
		}
		if (-slippagePt >= settings.SlippageControlPt)
		{
			total++;
			consecutive++;
			triggered = (settings.MaxExecutionsCountAboveThreshold > 0 && total >= settings.MaxExecutionsCountAboveThreshold) || (settings.MaxConsecutiveExecutionsCountAboveThreshold > 0 && consecutive >= settings.MaxConsecutiveExecutionsCountAboveThreshold);
		}
		else
		{
			consecutive = 0L;
		}
		return triggered;
	}
}
