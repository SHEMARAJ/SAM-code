using System;

namespace Sam;

public class SignalsControl
{
	private DateTime? longSignalTime;

	private DateTime? shortSignalTime;

	private DateTime? closeSignalTime;

	private readonly object locker = new object();

	public void Start()
	{
		lock (locker)
		{
			longSignalTime = null;
			shortSignalTime = null;
			closeSignalTime = null;
		}
	}

	public void OnSignalLong()
	{
		lock (locker)
		{
			longSignalTime = DateTime.UtcNow;
		}
	}

	public void OnSignalShort()
	{
		lock (locker)
		{
			shortSignalTime = DateTime.UtcNow;
		}
	}

	public void OnSignalClose()
	{
		lock (locker)
		{
			closeSignalTime = DateTime.UtcNow;
		}
	}

	public int GetTradeDirection()
	{
		int num = 0;
		lock (locker)
		{
			if (longSignalTime.HasValue && (DateTime.UtcNow - longSignalTime.Value).TotalSeconds <= 5.0)
			{
				num = 1;
			}
			if (num == 0 && shortSignalTime.HasValue && (DateTime.UtcNow - shortSignalTime.Value).TotalSeconds <= 5.0)
			{
				num = -1;
			}
			if (num != 0)
			{
				longSignalTime = null;
				shortSignalTime = null;
				closeSignalTime = null;
			}
		}
		return num;
	}

	public bool GetCloseSignal()
	{
		bool flag = false;
		lock (locker)
		{
			if (closeSignalTime.HasValue && (DateTime.UtcNow - closeSignalTime.Value).TotalSeconds <= 5.0)
			{
				flag = true;
			}
			if (flag)
			{
				longSignalTime = null;
				shortSignalTime = null;
				closeSignalTime = null;
			}
		}
		return flag;
	}
}
