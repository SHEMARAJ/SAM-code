using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace Sam;

public partial class CircularProgressBar : UserControl, IComponentConnector
{
	static CircularProgressBar()
	{
		DependencyProperty desiredFrameRateProperty = Timeline.DesiredFrameRateProperty;
		Type? typeFromHandle = typeof(Timeline);
		FrameworkPropertyMetadata frameworkPropertyMetadata = new FrameworkPropertyMetadata();
		((PropertyMetadata)frameworkPropertyMetadata).DefaultValue = 20;
		desiredFrameRateProperty.OverrideMetadata(typeFromHandle, (PropertyMetadata)(object)frameworkPropertyMetadata);
	}

	public CircularProgressBar()
	{
		InitializeComponent();
	}
}
