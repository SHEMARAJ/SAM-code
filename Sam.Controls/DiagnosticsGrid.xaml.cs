using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Sam.Controls;

public partial class DiagnosticsGrid : UserControl, IComponentConnector
{
	public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register("Values", typeof(ObservableCollection<DiagnosticsValue>), typeof(DiagnosticsGrid), new PropertyMetadata((object)new ObservableCollection<DiagnosticsValue>()));

	public static readonly DependencyProperty RowsCountProperty = DependencyProperty.Register("RowsCount", typeof(int), typeof(DiagnosticsGrid), new PropertyMetadata((object)0));

	public static readonly DependencyProperty ColumnsCountProperty = DependencyProperty.Register("ColumnsCount", typeof(int), typeof(DiagnosticsGrid), new PropertyMetadata((object)0));

	public ObservableCollection<DiagnosticsValue> Values
	{
		get
		{
			return (ObservableCollection<DiagnosticsValue>)((DependencyObject)this).GetValue(ValuesProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(ValuesProperty, (object)value);
		}
	}

	public int RowsCount
	{
		get
		{
			return (int)((DependencyObject)this).GetValue(RowsCountProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(RowsCountProperty, (object)value);
		}
	}

	public int ColumnsCount
	{
		get
		{
			return (int)((DependencyObject)this).GetValue(ColumnsCountProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(ColumnsCountProperty, (object)value);
		}
	}

	public DiagnosticsGrid()
	{
		InitializeComponent();
		((DependencyObject)this).SetCurrentValue(ValuesProperty, (object)new ObservableCollection<DiagnosticsValue>());
	}

	static DiagnosticsGrid()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected Obj, but got Unknown
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected Obj, but got Unknown
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected Obj, but got Unknown
	}
}
