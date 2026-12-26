namespace Sam.Controls;

public static class NumericStringExtensions
{
	public static string RemoveEndingZerosAndPoint(this string str)
	{
		string text = str;
		if (text.IndexOf('.') >= 0)
		{
			while (text.Length > 0)
			{
				if (text[text.Length - 1] == '.')
				{
					text = text.Substring(0, text.Length - 1);
					break;
				}
				if (text[text.Length - 1] != '0')
				{
					break;
				}
				text = text.Substring(0, text.Length - 1);
			}
		}
		return text;
	}

	public static string RemoveStartZeros(this string str)
	{
		string text = str;
		int num = text.IndexOf('-');
		int num2 = ((num >= 0) ? (num + 1) : 0);
		while (num2 < text.Length && text[num2] == '0')
		{
			bool flag = true;
			if (num2 < text.Length - 1 && (text[num2 + 1] == '.' || text[num2 + 1] == ','))
			{
				flag = false;
			}
			if (!flag)
			{
				break;
			}
			text = text.Remove(num2, 1);
		}
		return text;
	}

	public static string RemoveMinusIfEmpty(this string str)
	{
		if (str.Length > 0 && str[0] == '-' && str.Length == 1)
		{
			return "";
		}
		return str;
	}

	public static string RemoveNumericStartAndEnd(this string str)
	{
		str = str.RemoveEndingZerosAndPoint();
		str = str.RemoveStartZeros();
		str = str.RemoveMinusIfEmpty();
		return str;
	}
}
