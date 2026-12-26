using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace Sam;

public partial class PriceMarker : Window, IComponentConnector
{
	public double RealX { get; set; }

	public double RealY { get; set; }

	public double RealW { get; set; }

	public double RealH { get; set; }

	public PriceMarker(Brush background, Brush border, string text = "", double opacity = 0.75)
	{
		InitializeComponent();
		grid.Background = background;
		rect.Fill = background;
		rect.Stroke = border;
		this.text.Text = text;
		grid.Opacity = opacity;
	}

	public void AdjustDpi(Control control)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		PresentationSource presentationSource = PresentationSource.FromVisual(control);
		Matrix transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
		double num = 96.0 * transformToDevice.M11;
		transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
		double num2 = 96.0 * transformToDevice.M22;
		Left *= 96.0 / num;
		Top *= 96.0 / num2;
		Width *= 96.0 / num;
		Height *= 96.0 / num2;
	}

	public void SetSizeDpi(Control control, double w, double h)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		PresentationSource presentationSource = PresentationSource.FromVisual(control);
		Matrix transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
		double num = 96.0 * transformToDevice.M11;
		transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
		double num2 = 96.0 * transformToDevice.M22;
		Width = w * 96.0 / num;
		Height = h * 96.0 / num2;
	}
}
