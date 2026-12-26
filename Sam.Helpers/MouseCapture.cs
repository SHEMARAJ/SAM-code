using System.Runtime.InteropServices;
using System.Windows;

namespace Sam.Helpers;

public class MouseCapture
{
	private struct Point32
	{
		public int X;

		public int Y;
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetCursorPos(ref Point32 lpPoint);

	public static Point GetMousePosition()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		Point32 lpPoint = default;
		GetCursorPos(ref lpPoint);
		return new Point((double)lpPoint.X, (double)lpPoint.Y);
	}
}
