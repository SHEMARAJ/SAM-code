namespace Sam;

internal class AlgoTriggers
{
	public bool GapBuyAllowed = true;

	public bool GapSellAllowed = true;

	public int IncreaseToxicOnConnectorNo;

	public int IncreaseOpportunitiesOnConnectorNo;

	public int IncreasePositionsOnConnectorNo;

	public void ResetAllIncreaseCounters()
	{
		IncreaseOpportunitiesOnConnectorNo = 0;
		IncreaseToxicOnConnectorNo = 0;
		IncreasePositionsOnConnectorNo = 0;
	}
}
