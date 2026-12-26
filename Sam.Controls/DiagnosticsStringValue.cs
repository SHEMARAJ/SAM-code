using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsStringValue : DiagnosticsValue
{
	private string _Value;

	public string Value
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

	public DiagnosticsStringValue(int row, int column)
		: base(row, column, null)
	{
	}

	public DiagnosticsStringValue SetValue(string value)
	{
		Value = value;
		return this;
	}

	public new DiagnosticsStringValue Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public new DiagnosticsStringValue Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	public DiagnosticsStringValue Clone()
	{
		return new DiagnosticsStringValue(Row, Column)
		{
			Value = Value
		};
	}
}
