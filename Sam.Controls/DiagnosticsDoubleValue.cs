using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsDoubleValue : DiagnosticsValue
{
	private double? _Value;

	public double? Value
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

	public DiagnosticsDoubleValue(int row, int column, string format)
		: base(row, column, format)
	{
	}

	public new DiagnosticsDoubleValue Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public new DiagnosticsDoubleValue Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	public DiagnosticsDoubleValue Clone()
	{
		return new DiagnosticsDoubleValue(Row, Column, Format)
		{
			Value = Value
		};
	}
}
