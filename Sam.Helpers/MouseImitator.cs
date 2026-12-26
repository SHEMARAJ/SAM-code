using System.Runtime.InteropServices;

namespace Sam.Helpers;

public static class MouseImitator
{
	private const int MOUSEEVENTF_ABSOLUTE = 32768;

	private const int MOUSEEVENTF_LEFTDOWN = 2;

	private const int MOUSEEVENTF_LEFTUP = 4;

	private const int MOUSEEVENTF_MOVE = 1;

	[DllImport("user32.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
	public static extern void SetCursorPos(int x, int y);

	[DllImport("user32.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
	private static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, int dwExtraInfo);

	public static void Move(int x, int y)
	{
		SetCursorPos(x, y);
	}

	public static void RelativeMove(int dx, int dy)
	{
		mouse_event(1u, dx, dy, 0, 0);
	}

	public static void Click(int x, int y, bool doubleclick)
	{
		SetCursorPos(x, y);
		int num = ((!doubleclick) ? 1 : 2);
		for (int i = 0; i < num; i++)
		{
			mouse_event(2u, x, y, 0, 0);
			mouse_event(4u, x, y, 0, 0);
		}
	}
}
