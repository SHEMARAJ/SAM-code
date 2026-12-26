using System.Xml.Linq;

namespace Sam.Helpers;

public static class XmlHelper
{
	public static void RenameXmlNodes(string filePath, params (string OldName, string NewName)[] renames)
	{
		try
		{
			XDocument xDocument = XDocument.Load(filePath);
			bool flag = false;
			for (int i = 0; i < renames.Length; i++)
			{
				var (text, text2) = renames[i];
				foreach (XElement item in xDocument.Descendants(text))
				{
					item.Name = text2;
					flag = true;
				}
			}
			if (flag)
			{
				xDocument.Save(filePath);
			}
		}
		catch
		{
		}
	}
}
