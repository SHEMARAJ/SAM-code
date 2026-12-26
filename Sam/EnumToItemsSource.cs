using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Markup;

namespace Sam;

public class EnumToItemsSource : MarkupExtension
{
	private readonly Type _type;

	public EnumToItemsSource(Type type)
	{
		_type = type;
	}

	public override object ProvideValue(IServiceProvider serviceProvider)
	{
		return (from Enum value in Enum.GetValues(_type)
			select new
			{
				Description = ((Attribute.GetCustomAttribute(value.GetType().GetField(value.ToString()), typeof(DescriptionAttribute)) is DescriptionAttribute descriptionAttribute) ? descriptionAttribute.Description : value.ToString()),
				value = value
			} into item
			orderby item.value
			select item).ToList();
	}
}
