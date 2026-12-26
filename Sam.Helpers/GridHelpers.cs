using System.Windows;
using System.Windows.Controls;

namespace Sam.Helpers;

public class GridHelpers
{
	public static readonly DependencyProperty RowCountProperty = DependencyProperty.RegisterAttached("RowCount", typeof(int), typeof(GridHelpers), new PropertyMetadata((object)(-1), (PropertyChangedCallback)RowCountChanged));

	public static readonly DependencyProperty ColumnCountProperty = DependencyProperty.RegisterAttached("ColumnCount", typeof(int), typeof(GridHelpers), new PropertyMetadata((object)(-1), (PropertyChangedCallback)ColumnCountChanged));

	public static int GetRowCount(DependencyObject obj)
	{
		return (int)obj.GetValue(RowCountProperty);
	}

	public static void SetRowCount(DependencyObject obj, int value)
	{
		obj.SetValue(RowCountProperty, (object)value);
	}

	public static void RowCountChanged(DependencyObject obj, DependencyPropertyChangedEventArgs e)
	{
		if (obj is Grid && (int)e.NewValue >= 0)
		{
			Grid grid = (Grid)(object)obj;
			grid.RowDefinitions.Clear();
			for (int i = 0; i < (int)e.NewValue; i++)
			{
				grid.RowDefinitions.Add(new RowDefinition
				{
					Height = GridLength.Auto
				});
			}
		}
	}

	public static int GetColumnCount(DependencyObject obj)
	{
		return (int)obj.GetValue(ColumnCountProperty);
	}

	public static void SetColumnCount(DependencyObject obj, int value)
	{
		obj.SetValue(ColumnCountProperty, (object)value);
	}

	public static void ColumnCountChanged(DependencyObject obj, DependencyPropertyChangedEventArgs e)
	{
		if (obj is Grid && (int)e.NewValue >= 0)
		{
			Grid grid = (Grid)(object)obj;
			grid.ColumnDefinitions.Clear();
			for (int i = 0; i < (int)e.NewValue; i++)
			{
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
			}
		}
	}

	static GridHelpers()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected Obj, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected Obj, but got Unknown
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Expected Obj, but got Unknown
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
	}
}
