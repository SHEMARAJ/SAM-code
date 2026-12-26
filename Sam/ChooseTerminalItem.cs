using System.Windows.Media.Imaging;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Helpers;

namespace Sam;

public class ChooseTerminalItem : BaseModel
{
	private bool isChecked;

	private MetatraderInstance mt;

	private BitmapImage image;

	public bool IsChecked
	{
		get
		{
			return isChecked;
		}
		set
		{
			if (value != isChecked)
			{
				isChecked = value;
				OnPropertyChanged("IsChecked");
			}
		}
	}

	public MetatraderInstance MT
	{
		get
		{
			return mt;
		}
		set
		{
			if (value != mt)
			{
				mt = value;
				OnPropertyChanged("MT");
			}
		}
	}

	public BitmapImage Image
	{
		get
		{
			return image;
		}
		set
		{
			if (image != value)
			{
				image = value;
				OnPropertyChanged("Image");
			}
		}
	}
}
