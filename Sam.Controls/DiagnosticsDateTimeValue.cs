using System;
using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsDateTimeValue : DiagnosticsValue
{
	private DateTime? _Value;

	public DateTime? Value
	{
		get
		{
			return _Value;
		}
		set
		{
			if (_Value != value)
			{
				_Value = value;
				OnPropertyChanged("Value");
			}
		}
	}

	public DiagnosticsDateTimeValue(int row, int column, string format)
		: base(row, column, format)
	{
	}

	public new DiagnosticsDateTimeValue Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public new DiagnosticsDateTimeValue Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	public DiagnosticsDateTimeValue Clone()
	{
		return new DiagnosticsDateTimeValue(Row, Column, Format)
		{
			Value = Value
		};
	}
}
