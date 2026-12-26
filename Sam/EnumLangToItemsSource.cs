using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Markup;
using Sam.Services;

namespace Sam;

public class EnumLangToItemsSource : MarkupExtension
{
	private readonly Type _type;

	public EnumLangToItemsSource(Type type)
	{
		_type = type;
	}

	public override object ProvideValue(IServiceProvider serviceProvider)
	{
		return (from Enum value in Enum.GetValues(_type)
			select new
			{
				Description = Global.LanguageKey((Attribute.GetCustomAttribute(value.GetType().GetField(value.ToString()), typeof(DescriptionAttribute)) as DescriptionAttribute).Description),
				value = value
			} into item
			orderby item.value
			select item).ToList();
	}
}
