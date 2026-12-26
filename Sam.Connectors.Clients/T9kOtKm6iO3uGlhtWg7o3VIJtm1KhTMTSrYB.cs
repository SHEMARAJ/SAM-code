using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml;
using Sam.Services;

namespace Sam.Connectors.Clients;

public class T9kOtKm6iO3uGlhtWg7o3VIJtm1KhTMTSrYB
{
	public enum Terminal
	{
		MT4,
		MT5
	}

	public class G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x
	{
		public Terminal Terminal { get; set; }

		public string Company { get; set; }

		public string Server { get; set; }

		public string Login { get; set; }

		public string Password { get; set; }

		public string Name { get; set; }

		public AccountType Type { get; set; }

		public double Balance { get; set; }

		public double Equity { get; set; }

		public double FreeMargin { get; set; }

		public double? TotalProfit { get; set; }

		public double? LastMonthProfit { get; set; }

		public double? LastWeekProfit { get; set; }

		public string Currency { get; set; }

		public double Leverage { get; set; }

		public mLgZDqCJKRXd3GGzf8JhU4tLNkIdTXNeVypo oqBBC9s4wwuJUnmt1MQoiNTOjlBNsdeB4s1n { get; set; }

		public string qCKYTIa4EhRV2qqjouNCiXX2YhKf9BbADPuS { get; set; }

		public string e0OWwIKtEpGNY31FfgR42C0GETAeGNlQSwe4 { get; set; }

		public string LUEzWSACMHR9BI7MvPLfNq79EiZhPvjcPqj5 { get; set; }

		public AccountType p8PpN2vM0Y3W3ks5TQmXW54J6Cqk2g9V5RQI { get; set; }

		public double vKXzanZRXk8TICrZAktSZnuMVm0sTnhvUy1h { get; set; }

		public double y4qF9OGZzholZMejfffqeswj68LNp4ULhvWZ { get; set; }

		public double? TYbVldBJhjQz0Xlnv53kTrxWnc1vGUXf0gV3 { get; set; }

		public double? NTC7b0v5xoSJFBn2qpeTdF4qT48PtutYshXd { get; set; }

		public double? DTvr2Z7sgZ99ak1ZrYPJHM3pnL9KbaZMAh1S { get; set; }

		public string dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje { get; set; }

		public double ptl68Iykv9rMnQZC2ZrIe6Ug0UlxWt1b4mK4 { get; set; }
	}

	public class pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG
	{
		public string ERYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP { get; set; }

		public string dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje { get; set; }

		public double ziOD9INiQZVjSPBuSmA3dhrgRNZin5aBGU8J { get; set; }

		public DateTime v0woaPwrbW4lx0DrkrtBBMx2qSgj8u6GRG8b { get; set; }

		public double rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6 { get; set; }

		public DateTime bhl9muRM65XaXw8UYU61EF9FRFLzSkGbLALh { get; set; }

		public double jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM { get; set; }

		public double x3PoKNGS4OLA7mFSUEJEQIYICoslhh5Ts3l9 { get; set; }
	}

	public class XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83
	{
		public string QU49FGh2L2MRyq410D1NQX7BlUGC7hxOALUq = "";

		public G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x { get; set; }

		public List<pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG> uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ { get; set; }
	}

	public enum mLgZDqCJKRXd3GGzf8JhU4tLNkIdTXNeVypo
	{
		MT4,
		MT5
	}

	public enum AccountType
	{
		Demo,
		Live
	}

	private static readonly object sync = new object();

	private static readonly ManualResetEvent threadStop = new ManualResetEvent(initialState: false);

	private static double fz11U27pOAIOkTCA6CgbKK2EyclziOEANNxD(List<double> XB5Md2NfTDtexKTecTknqeknhxclUJesMCqj, double ASSwSSPb0J8pPGJmwAVqsmRkBdjt6nEPOM1t)
	{
		double num = XB5Md2NfTDtexKTecTknqeknhxclUJesMCqj.Average() - ASSwSSPb0J8pPGJmwAVqsmRkBdjt6nEPOM1t;
		double num2 = XOU5eEDO0PGgNrVgHmLZTszS5jGD3GWZ7Z49(XB5Md2NfTDtexKTecTknqeknhxclUJesMCqj);
		if (num2 == 0.0)
		{
			return 0.0;
		}
		return num / num2;
	}

	private static double XOU5eEDO0PGgNrVgHmLZTszS5jGD3GWZ7Z49(List<double> values)
	{
		double Cn5ef2lkZ0oHAEoNIsRh07S5kDrBr48VbVWZ = values.Average();
		return Math.Sqrt(values.Sum((double v) => Math.Pow(v - Cn5ef2lkZ0oHAEoNIsRh07S5kDrBr48VbVWZ, 2.0)) / (double)(values.Count - 1));
	}

	public static void Save(XbqmfsCmHRRBoNq6rvhbhZWJpSxOXFym7p83 item)
	{
		string text = "";
		try
		{
			string text2 = ".cfg/login.xml";
			if (File.Exists(text2))
			{
				XmlDocument xmlDocument = new XmlDocument();
				xmlDocument.Load(text2);
				XmlNode xmlNode = xmlDocument.SelectSingleNode("//LastUserName");
				if (xmlNode != null)
				{
					text = xmlNode.InnerText;
				}
			}
		}
		catch
		{
		}
		if (text == "")
		{
			text = Global.Login;
		}
		try
		{
			int num = 0;
			KZ2mFMLm50Vv9lgUGtJI9QWtWHW7jW7YcpLi kZ2mFMLm50Vv9lgUGtJI9QWtWHW7jW7YcpLi = new KZ2mFMLm50Vv9lgUGtJI9QWtWHW7jW7YcpLi(Global.ServerWesternPips, 9015, "12345678-1234-1234-1234-123456789abc");
			string jvdVWd8pRqDFRfz13oXWRF3ylaLgs40oScV = "";
			try
			{
				List<string> list = new List<string>();
				string text3 = "";
				try
				{
					if (item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ != null && item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ.Count > 0)
					{
						foreach (pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG item2 in item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ)
						{
							string eRYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP = item2.ERYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP;
							if (!list.Contains(eRYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP))
							{
								list.Add(eRYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP);
								text3 = text3 + eRYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP + ",";
							}
						}
						num = item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ.Count;
					}
				}
				catch (Exception)
				{
				}
				if (num > 0)
				{
					List<double> list2 = new List<double>();
					try
					{
						Dictionary<string, int> dictionary = new Dictionary<string, int>();
						foreach (string item3 in list)
						{
							dictionary.Add(item3, 0);
						}
						foreach (pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG item4 in item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ)
						{
							dictionary[item4.ERYGSX4KtzRSzitH0T20n7MHUpED6qLdavJP]++;
						}
						string text4 = "";
						foreach (KeyValuePair<string, int> item5 in dictionary)
						{
							text4 = text4 + item5.Key + ":" + item5.Value + ",";
						}
						text3 = text4;
					}
					catch
					{
					}
					double num2 = 0.0;
					double num3 = 0.0;
					int num4 = 0;
					try
					{
						int num5 = item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ.Count;
						foreach (pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG item6 in item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ)
						{
							if (num5 > item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ.Count - 100 && item6.jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM > 0.0 && item6.rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6 > 0.0)
							{
								num4++;
								if (item6.dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje.ToLower().Contains("b"))
								{
									list2.Add(item6.jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM - item6.rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6);
								}
								else
								{
									list2.Add(item6.rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6 - item6.jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM);
								}
								num2 += item6.x3PoKNGS4OLA7mFSUEJEQIYICoslhh5Ts3l9;
								TimeSpan timeSpan = item6.bhl9muRM65XaXw8UYU61EF9FRFLzSkGbLALh - item6.v0woaPwrbW4lx0DrkrtBBMx2qSgj8u6GRG8b;
								num3 += timeSpan.TotalSeconds;
							}
							num5++;
						}
					}
					catch
					{
					}
					try
					{
						if (num3 != 0.0 && num4 != 0)
						{
							num3 /= (double)num4;
						}
					}
					catch
					{
					}
					double num6 = 0.0;
					try
					{
						int num7 = 0;
						int num8 = 0;
						foreach (pHvoKcFsdoeXFaDc5X1jac2UySQWuSLDrayG item7 in item.uIxAZClwJiNpFfqWbNfbOYxQj15NBAay97xQ)
						{
							if (item7.jM5QJVOcHlEmlubwkUohLXxaSV3yJAKjNWCM > 0.0 && item7.rPl6VRavvoZ4YUjcnJKEBta4nsHq0rYB4zy6 > 0.0)
							{
								if (item7.x3PoKNGS4OLA7mFSUEJEQIYICoslhh5Ts3l9 > 0.0)
								{
									num7++;
								}
								num8++;
							}
						}
						num6 = ((num8 != 0) ? Math.Round((double)num7 / (double)num8, 2) : 0.0);
					}
					catch
					{
					}
					double num9 = 0.0;
					double num10 = 0.0;
					double num11 = 0.0;
					double num12 = 0.0;
					int num13 = 0;
					int num14 = 0;
					int num15 = 0;
					try
					{
						foreach (double item8 in list2)
						{
							num9 += item8;
							num10 += item8;
							if (item8 > 0.0)
							{
								num11 += item8;
								num13++;
							}
							if (item8 < 0.0)
							{
								num12 += item8;
								num14++;
							}
							num15++;
						}
					}
					catch
					{
					}
					try
					{
						if (num13 != 0 && num11 != 0.0)
						{
							num11 /= (double)num13;
						}
						if (num14 != 0 && num12 != 0.0)
						{
							num12 /= (double)num14;
						}
						if (num10 != 0.0 && num15 != 0)
						{
							num10 /= (double)num15;
						}
					}
					catch
					{
					}
					double num16 = 0.0;
					try
					{
						num16 = (double)Enumerable.Count(list2, (double t) => t > 0.0) / (double)list2.Count * 100.0;
					}
					catch
					{
					}
					double num17 = 0.0;
					try
					{
						num17 = fz11U27pOAIOkTCA6CgbKK2EyclziOEANNxD(list2, 0.0);
					}
					catch
					{
					}
					jvdVWd8pRqDFRfz13oXWRF3ylaLgs40oScV = "|" + num + "|" + num9 + "|" + num2 + "|" + num10 + "|" + num11 + "|" + num12 + "|" + num16 + "|" + num17 + "|" + num6 + "|||" + num3 + "|" + text3.Replace("|", "");
				}
			}
			catch
			{
			}
			string smIa6zTmlkrPppF4vhruliLBlvs8J8MtCAJ = item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.oqBBC9s4wwuJUnmt1MQoiNTOjlBNsdeB4s1n.ToString() + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.qCKYTIa4EhRV2qqjouNCiXX2YhKf9BbADPuS + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.e0OWwIKtEpGNY31FfgR42C0GETAeGNlQSwe4 + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.LUEzWSACMHR9BI7MvPLfNq79EiZhPvjcPqj5 + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.p8PpN2vM0Y3W3ks5TQmXW54J6Cqk2g9V5RQI.ToString() + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.vKXzanZRXk8TICrZAktSZnuMVm0sTnhvUy1h + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.y4qF9OGZzholZMejfffqeswj68LNp4ULhvWZ + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.TYbVldBJhjQz0Xlnv53kTrxWnc1vGUXf0gV3 + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.dVSN94rS2zAqlqNNSIhcXms3N6PzydWmRoje + "|" + DateTime.UtcNow.ToString() + " UTC|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.NTC7b0v5xoSJFBn2qpeTdF4qT48PtutYshXd + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.DTvr2Z7sgZ99ak1ZrYPJHM3pnL9KbaZMAh1S + "|null|" + text + "|" + item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.ptl68Iykv9rMnQZC2ZrIe6Ug0UlxWt1b4mK4;
			kZ2mFMLm50Vv9lgUGtJI9QWtWHW7jW7YcpLi.EQIldi7KPMHlqxxdHh3Lwz6cc4Xuw5H4eEzG(item.G8rB95u4pt2IWqo8VvTvI7vyRqsCzTeicV5x.LUEzWSACMHR9BI7MvPLfNq79EiZhPvjcPqj5.ToString(), num, smIa6zTmlkrPppF4vhruliLBlvs8J8MtCAJ, jvdVWd8pRqDFRfz13oXWRF3ylaLgs40oScV, item.QU49FGh2L2MRyq410D1NQX7BlUGC7hxOALUq);
		}
		catch
		{
		}
	}
}
