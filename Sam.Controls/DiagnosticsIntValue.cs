using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsIntValue : DiagnosticsValue
{
	private int? _Value;

	public int? Value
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

	public DiagnosticsIntValue(int row, int column, string format)
		: base(row, column, format)
	{
	}

	public new DiagnosticsIntValue Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public new DiagnosticsIntValue Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	public DiagnosticsIntValue Clone()
	{
		return new DiagnosticsIntValue(Row, Column, Format)
		{
			Value = Value
		};
	}
}
