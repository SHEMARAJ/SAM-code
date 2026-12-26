using System;
using Yummy.Utils;

namespace Sam;

public interface ITradeVisualizerDiagnosticsData
{
	DateTime GetCurrentTime();

	void Push(VEncoder encoder);

	bool Pop(VDecoder decoder);

	bool CopyTo(ITradeVisualizerDiagnosticsData destination);
}
