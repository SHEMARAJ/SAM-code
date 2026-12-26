using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sam.Controls;

public class DoubleTextBox : TextBox
{
	private string freeze_text;

	public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(double), typeof(DoubleTextBox), (PropertyMetadata)(object)new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, ValueChanged, ValueCoerce), (ValidateValueCallback)ValueValidate);

	public static readonly DependencyProperty PowerProperty = DependencyProperty.Register("Power", typeof(int), typeof(DoubleTextBox), new PropertyMetadata((object)0, (PropertyChangedCallback)PowerChanged, (CoerceValueCallback)PowerCoerce), (ValidateValueCallback)PowerValidate);

	public static readonly DependencyProperty FractionalPartProperty = DependencyProperty.Register("FractionalPart", typeof(int), typeof(DoubleTextBox), new PropertyMetadata((object)1, (PropertyChangedCallback)FractionalPartChanged, (CoerceValueCallback)FractionalPartCoerce), (ValidateValueCallback)FractionalPartValidate);

	private Key lastKeyDown;

	private static readonly char[] m_allowed_chars = new char[12]
	{
		'0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
		'.', '-'
	};

	public double Value
	{
		get
		{
			return (double)((DependencyObject)this).GetValue(ValueProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(ValueProperty, (object)value);
		}
	}

	public int Power
	{
		get
		{
			return (int)((DependencyObject)this).GetValue(PowerProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(PowerProperty, (object)value);
		}
	}

	public int FractionalPart
	{
		get
		{
			return (int)((DependencyObject)this).GetValue(FractionalPartProperty);
		}
		set
		{
			((DependencyObject)this).SetValue(FractionalPartProperty, (object)value);
		}
	}

	public DoubleTextBox()
	{
		CommandBinding commandBinding = new CommandBinding(ApplicationCommands.Cut);
		commandBinding.CanExecute += CutCommandBinding_CanExecute;
		commandBinding.Executed += CutCommandBinding_Executed;
		CommandBinding commandBinding2 = new CommandBinding(ApplicationCommands.Copy);
		commandBinding2.Executed += CopyCommandBinding_Executed;
		commandBinding2.CanExecute += CopyCommandBinding_CanExecute;
		CommandBinding commandBinding3 = new CommandBinding(ApplicationCommands.Paste);
		commandBinding3.Executed += PasteCommandBinding_Executed;
		commandBinding3.CanExecute += PasteCommandBinding_CanExecute;
		CommandBindings.Add(commandBinding);
		CommandBindings.Add(commandBinding2);
		CommandBindings.Add(commandBinding3);
		TextChanged += DoubleTextBox_TextChanged;
		PreviewKeyDown += DoubleTextBox_PreviewKeyDown;
		PreviewTextInput += DoubleTextBox_PreviewTextInput;
		MouseDoubleClick += DoubleTextBox_MouseDoubleClick;
		LostKeyboardFocus += DoubleTextBox_LostKeyboardFocus;
		OnNewDependencyPropertyChanged();
	}

	private void DoubleTextBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (e.LeftButton == MouseButtonState.Pressed)
		{
			SelectAll();
		}
	}

	private void PasteCommandBinding_CanExecute(object sender, CanExecuteRoutedEventArgs e)
	{
		e.CanExecute = false;
	}

	private void PasteCommandBinding_Executed(object sender, ExecutedRoutedEventArgs e)
	{
	}

	private void CopyCommandBinding_CanExecute(object sender, CanExecuteRoutedEventArgs e)
	{
		e.CanExecute = !string.IsNullOrEmpty(SelectedText);
	}

	private void CopyCommandBinding_Executed(object sender, ExecutedRoutedEventArgs e)
	{
		try
		{
			Clipboard.SetText(SelectedText.Replace(" ", ""));
		}
		catch
		{
		}
	}

	private void CutCommandBinding_CanExecute(object sender, CanExecuteRoutedEventArgs e)
	{
		e.CanExecute = false;
	}

	private void CutCommandBinding_Executed(object sender, ExecutedRoutedEventArgs e)
	{
	}

	private void OnNewDependencyPropertyChanged()
	{
		if (freeze_text == null)
		{
			string str = ValueToString(Value);
			str = str.RemoveNumericStartAndEnd();
			if (string.IsNullOrEmpty(str))
			{
				str = "0";
			}
			if (Text != str)
			{
				SetNewText(str);
			}
		}
		else
		{
			SetNewText(freeze_text);
		}
	}

	private static void ValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		(d as DoubleTextBox).OnNewDependencyPropertyChanged();
	}

	private static object ValueCoerce(DependencyObject d, object baseValue)
	{
		return baseValue;
	}

	private static bool ValueValidate(object value)
	{
		return true;
	}

	private static void PowerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		(d as DoubleTextBox).OnNewDependencyPropertyChanged();
	}

	private static object PowerCoerce(DependencyObject d, object baseValue)
	{
		return baseValue;
	}

	private static bool PowerValidate(object value)
	{
		return true;
	}

	private static void FractionalPartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		(d as DoubleTextBox).OnNewDependencyPropertyChanged();
	}

	private static object FractionalPartCoerce(DependencyObject d, object baseValue)
	{
		return baseValue;
	}

	private static bool FractionalPartValidate(object value)
	{
		return true;
	}

	private void DoubleTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Invalid comparison between Unknown and I4
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Invalid comparison between Unknown and I4
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		if ((int)e.Key == 18)
		{
			e.Handled = true;
			return;
		}
		lastKeyDown = e.Key;
		if (!string.IsNullOrEmpty(Text) && CaretIndex >= 0 && CaretIndex <= Text.Length)
		{
			if ((int)lastKeyDown == 32 && CaretIndex < Text.Length && Text[CaretIndex] != ' ')
			{
				lastKeyDown = (Key)0;
			}
			if ((int)lastKeyDown == 2 && CaretIndex > 0 && Text[CaretIndex - 1] != ' ')
			{
				lastKeyDown = (Key)0;
			}
		}
	}

	private void DoubleTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
	{
		string str = Text.Remove(SelectionStart, SelectionLength).Insert(SelectionStart, e.Text);
		if (!StringToValue(str, out var value))
		{
			e.Handled = true;
			return;
		}
		string text = ValueToString(value).RemoveNumericStartAndEnd();
		str = MakeVisibleString(str);
		str = str.RemoveNumericStartAndEnd();
		if (text != str)
		{
			e.Handled = true;
		}
	}

	private void DoubleTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		string str = Text.Trim();
		str = str.RemoveNumericStartAndEnd();
		if (string.IsNullOrEmpty(str))
		{
			str = "0";
		}
		string text = MakeVisibleString(str);
		if (StringToValue(text, out var value))
		{
			Value = value;
			if (text != Text)
			{
				SetNewText(text);
			}
		}
	}

	private void DoubleTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Invalid comparison between Unknown and I4
		string text = Text;
		if (e.Changes.Count == 1)
		{
			foreach (TextChange change in e.Changes)
			{
				if (change.AddedLength == 0 && change.RemovedLength == 1)
				{
					if ((int)lastKeyDown == 32 && change.Offset < text.Length)
					{
						text = text.Remove(change.Offset, 1);
					}
					if ((int)lastKeyDown == 2 && change.Offset > 0)
					{
						text = text.Remove(change.Offset - 1, 1);
					}
				}
			}
		}
		string str = MakeVisibleString(text);
		if (StringToValue(str, out var value))
		{
			freeze_text = str;
			if (Value != value)
			{
				Value = value;
			}
			else
			{
				OnNewDependencyPropertyChanged();
			}
			freeze_text = null;
		}
		else
		{
			string text2 = ValueToString(Value);
			if (Text != text2)
			{
				SetNewText(text2);
			}
		}
	}

	private void SetNewText(string newText)
	{
		int caretIndex = CaretIndex;
		int length = Text.Length;
		Text = newText;
		int length2 = Text.Length;
		int num = caretIndex + (length2 - length);
		CaretIndex = ((num > 0) ? num : 0);
	}

	private bool StringToValue(string str, out double value)
	{
		str = MakeVisibleString(str);
		str = str.Replace(" ", "");
		if (string.IsNullOrEmpty(str))
		{
			value = 0.0;
			return true;
		}
		string text = str;
		foreach (char value2 in text)
		{
			if (!m_allowed_chars.Contains(value2))
			{
				value = 0.0;
				return false;
			}
		}
		if (str == "-")
		{
			value = 0.0;
			return true;
		}
		bool result = double.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var result2);
		value = result2 * Math.Pow(10.0, Power);
		return result;
	}

	private string ValueToString(double value)
	{
		double num = Math.Pow(10.0, Power);
		value /= num;
		int num2 = FractionalPart + Power;
		if (num2 < 0)
		{
			num2 = 0;
		}
		string text = "F" + num2;
		string str = value.ToString(text, CultureInfo.InvariantCulture);
		return MakeVisibleString(str);
	}

	private string MakeVisibleString(string str)
	{
		string text = "";
		str = str.Replace(" ", "");
		str = str.Replace(",", ".");
		bool flag = str.Length > 0 && str[0] == '-';
		if (flag)
		{
			str = str.Substring(1, str.Length - 1);
		}
		int num = str.LastIndexOf('.');
		if (num < 0)
		{
			num = str.Length;
		}
		int num2 = 0;
		for (int num3 = num - 1; num3 >= 0; num3--)
		{
			text = text.Insert(0, str[num3].ToString());
			num2++;
			if (num2 == 3 && num3 != 0)
			{
				num2 = 0;
			}
		}
		if (flag)
		{
			text = text.Insert(0, "-");
		}
		num2 = FractionalPart + Power;
		for (int i = num; i < str.Length; i++)
		{
			if (num2 >= 0)
			{
				text += str[i];
				num2--;
			}
		}
		return text;
	}

	static DoubleTextBox()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected Obj, but got Unknown
		//IL_0049: Expected Obj, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Expected Obj, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		//IL_009b: Expected Obj, but got Unknown
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Expected Obj, but got Unknown
		//IL_00ac: Expected Obj, but got Unknown
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		//IL_00ed: Expected Obj, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected Obj, but got Unknown
		//IL_00fe: Expected Obj, but got Unknown
	}
}
