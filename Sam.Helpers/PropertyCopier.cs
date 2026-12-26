using System.Reflection;

namespace Sam.Helpers;

public static class PropertyCopier
{
	public static void Copy<T>(T source, T destination)
	{
		if (source == null || destination == null)
		{
			return;
		}
		PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public);
		foreach (PropertyInfo propertyInfo in properties)
		{
			if (propertyInfo.CanWrite)
			{
				propertyInfo.SetValue(destination, propertyInfo.GetValue(source));
			}
		}
	}
}
