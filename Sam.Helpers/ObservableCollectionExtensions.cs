using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Sam.Helpers;

public static class ObservableCollectionExtensions
{
	public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
	{
		if (collection == null || items == null)
		{
			return;
		}
		foreach (T item in items)
		{
			collection.Add(item);
		}
	}

	public static void RemoveRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
	{
		if (collection == null || items == null)
		{
			return;
		}
		foreach (T item in items)
		{
			collection.Remove(item);
		}
	}

	public static void RemoveRangeByType<T>(this ObservableCollection<T> collection, Type typeToRemove)
	{
		if (collection == null || typeToRemove == null)
		{
			return;
		}
		foreach (T item in collection.Where((T c) => c != null && typeToRemove.IsAssignableFrom(c.GetType())).ToList())
		{
			collection.Remove(item);
		}
	}
}
