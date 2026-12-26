using System;

namespace Sam.Connectors;

public class LimitExceededEventArgs : EventArgs
{
	public string FeedName { get; }

	public LimitExceededEventArgs(string feedName)
	{
		FeedName = feedName ?? string.Empty;
	}
}
