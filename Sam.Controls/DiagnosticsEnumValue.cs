using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsEnumValue<T> : DiagnosticsValue where T : struct, IConvertible
{
	private T? _Value;

	public T? Value
	{
		get
		{
			return _Value;
		}
		set
		{
			if (!Same(_Value, value))
			{
				_Value = value;
				OnPropertyChanged("Value");
			}
		}
	}

	public DiagnosticsEnumValue(int row, int column)
		: base(row, column, null)
	{
	}

	public new DiagnosticsEnumValue<T> Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public new DiagnosticsEnumValue<T> Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	private static bool Same(T? a1, T? a2)
	{
		if (!a1.HasValue && !a2.HasValue)
		{
			return true;
		}
		if (a1.HasValue && a2.HasValue)
		{
			return a1.Value.ToInt32(CultureInfo.InvariantCulture) == a2.Value.ToInt32(CultureInfo.InvariantCulture);
		}
		return false;
	}

	public DiagnosticsEnumValue<T> Clone()
	{
		return new DiagnosticsEnumValue<T>(Row, Column)
		{
			Value = Value
		};
	}
}
