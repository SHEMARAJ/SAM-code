using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Sam.Helpers;

public static class SettingsGuideOpener
{
	private const string PdfName = "Private7-Settings-Guide.pdf";

	private const string HtmlName = "Private7-Settings-Guide.html";

	private static string DocumentationDirectory()
	{
		return Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), "Documentation");
	}

	public static void OpenFromDocumentationFolder(Window owner)
	{
		string path = DocumentationDirectory();
		string text = Path.Combine(path, "Private7-Settings-Guide.pdf");
		string text2 = Path.Combine(path, "Private7-Settings-Guide.html");
		string fileName;
		if (File.Exists(text))
		{
			fileName = text;
		}
		else
		{
			if (!File.Exists(text2))
			{
				MessageBox.Show("Settings guide was not found.\nExpected:\n" + text + "\nor\n" + text2, "Settings guide", MessageBoxButton.OK, MessageBoxImage.Asterisk);
				return;
			}
			fileName = text2;
		}
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = fileName,
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			MessageBox.Show(owner, "Could not open the guide:\n" + ex.Message, "Settings guide", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}
}
