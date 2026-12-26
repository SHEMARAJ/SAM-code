using System;
using System.Collections.Generic;
using System.Threading;

namespace Sam.Helpers;

public class ThreadSafeQueue<T> : IDisposable where T : class
{
	private readonly List<T> list = new List<T>();

	private AutoResetEvent filledEvent = new AutoResetEvent(initialState: false);

	private int busyCount;

	public void Clear()
	{
		lock (list)
		{
			list.Clear();
		}
	}

	public void Enqueue(T item)
	{
		lock (list)
		{
			list.Add(item);
			busyCount++;
		}
		filledEvent.Set();
	}

	public void Enqueue(T[] items)
	{
		lock (list)
		{
			list.AddRange(items);
			busyCount += items.Length;
		}
		filledEvent.Set();
	}

	public T[] Dequeue(int msTimeout)
	{
		filledEvent.WaitOne(msTimeout);
		lock (list)
		{
			T[] result = list.ToArray();
			list.Clear();
			return result;
		}
	}

	public int Count()
	{
		lock (list)
		{
			return list.Count;
		}
	}

	public void Processed(int count)
	{
		lock (list)
		{
			busyCount -= count;
			if (busyCount < 0)
			{
				busyCount = 0;
			}
		}
	}

	public bool IsBusy()
	{
		lock (list)
		{
			return busyCount > 0;
		}
	}

	public void Dispose()
	{
		if (filledEvent != null)
		{
			filledEvent.Dispose();
			filledEvent = null;
		}
		GC.SuppressFinalize(this);
	}
}
