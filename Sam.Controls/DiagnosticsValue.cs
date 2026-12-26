using System;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace Sam.Controls;

public class DiagnosticsValue : INotifyPropertyChanged
{
	private int _Row;

	private int _Column;

	private string _Format;

	private FontWeight _Weight = FontWeights.Normal;

	private Brush _Foreground = Brushes.AliceBlue;

	public int Row
	{
		get
		{
			return _Row;
		}
		set
		{
			if (_Row != value)
			{
				_Row = value;
				OnPropertyChanged("Row");
			}
		}
	}

	public int Column
	{
		get
		{
			return _Column;
		}
		set
		{
			if (_Column != value)
			{
				_Column = value;
				OnPropertyChanged("Column");
			}
		}
	}

	public string Format
	{
		get
		{
			return _Format;
		}
		set
		{
			if (_Format != value)
			{
				_Format = value;
				OnPropertyChanged("Format");
			}
		}
	}

	public FontWeight Weight
	{
		get
		{
			return _Weight;
		}
		set
		{
			if (_Weight != value)
			{
				_Weight = value;
				OnPropertyChanged("Weight");
			}
		}
	}

	public Brush Foreground
	{
		get
		{
			return _Foreground;
		}
		set
		{
			if (_Foreground != value)
			{
				_Foreground = value;
				OnPropertyChanged("Foreground");
			}
		}
	}

	public event PropertyChangedEventHandler PropertyChanged;

	protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = "")
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected virtual void OnPropertyChanged<TProperty>(Expression<Func<TProperty>> projection)
	{
		MemberExpression memberExpression = (MemberExpression)projection.Body;
		OnPropertyChangedExplicit(memberExpression.Member.Name);
	}

	private void OnPropertyChangedExplicit(string propertyName)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	public DiagnosticsValue Bold()
	{
		Weight = FontWeights.Bold;
		return this;
	}

	public DiagnosticsValue Color(Brush color)
	{
		Foreground = color;
		return this;
	}

	public DiagnosticsValue(int row, int column, string format)
	{
		Row = row;
		Column = column;
		Format = format;
	}
}
