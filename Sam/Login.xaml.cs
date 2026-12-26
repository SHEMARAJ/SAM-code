using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Westernpips.Api.Client;
using Westernpips.Api.Client.Dto;
using Westernpips.Api.Client.Enums;
using Westernpips.Api.Client.Security;
using Westernpips.Shared.Helpers;
using Sam.CustomStyles;
using Sam.Helpers;
using Sam.Models;
using Sam.Services;
using Sam.Windows;

namespace Sam;

public partial class Login : Window, IComponentConnector
{
	private static LoginConfig loginConfig;

	private static string cachedUsername;

	private static Task<LoginResult> cachedResult;

	public Login()
	{
		InitializeComponent();
		CustomWindowSettings.SetImageBackground(this, new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Sam;component/Resources/Images/loginback.png")))
		{
			Stretch = Stretch.None
		});
		CustomWindowSettings.SetUseImageBackground(this, value: true);
	}

	public static void PrepareCaсhedResult()
	{
		XmlHelper.RenameXmlNodes(LoginConfig.ConfigPathname(), ("LoginModel", "LoginConfig"));
		loginConfig = LoginConfig.Load();
		if (!loginConfig.Agreed)
		{
			cachedUsername = string.Empty;
			cachedResult = Task.FromResult(new LoginResult
			{
				Status = ResponseStatus.NotAllowed
			});
			return;
		}
		cachedUsername = loginConfig.LastUserName;
		cachedResult = Task.Run(async () =>
		{
			_ = 1;
			try
			{
				if (!string.IsNullOrEmpty(cachedUsername))
				{
					LoginResult loginResult = await LoginTask(cachedUsername).ConfigureAwait(continueOnCapturedContext: false);
					if (loginResult.Status == ResponseStatus.Ok)
					{
						await ((DispatcherObject)Application.Current).Dispatcher.InvokeAsync<Task>((Func<Task>)(async () =>
						{
							State.InitializeLicense();
							App.mainWindow = new MainWindow();
							await App.mainWindow.PrepareWindow(cachedUsername);
						})).Task.Unwrap();
					}
					return loginResult;
				}
				return new LoginResult
				{
					Status = ResponseStatus.NotAllowed
				};
			}
			catch
			{
				return new LoginResult
				{
					Status = ResponseStatus.NotAllowed
				};
			}
		});
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, ".cfg"));
		textBlockVersionDisplay.Text = "Build " + Global.ClientVersionDisplay;
		if (loginConfig.Language == Sam.Models.Language.English)
		{
			buEng.IsChecked = true;
		}
		else
		{
			buChi.IsChecked = true;
		}
		if (loginConfig.Language == Sam.Models.Language.Chinese)
		{
			Global.SetLanguage(Sam.Models.Language.Chinese);
		}
		checkedAgreed.IsChecked = loginConfig.Agreed;
		checkedAgreed.Checked += Agreed_Toggled;
		checkedAgreed.Unchecked += Agreed_Toggled;
		buttonLogin.IsEnabled = loginConfig.Agreed;
		buttonChangeIp.IsEnabled = loginConfig.Agreed;
		userName.Text = loginConfig.LastUserName;
		userName.Focus();
		userName.CaretIndex = userName.Text.Length;
		Global.Login = loginConfig.LastUserName;
	}

	private void AutoLogin()
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			(new ButtonAutomationPeer(buttonLogin).GetPattern(PatternInterface.Invoke) as IInvokeProvider)?.Invoke();
		}), Array.Empty<object>());
	}

	private async void ButtonLogin_Click(object sender, RoutedEventArgs e)
	{
		Cursor old = Cursor;
		Cursor = Cursors.Wait;
		userName.IsEnabled = false;
		buttonChangeIp.IsEnabled = false;
		buttonLogin.IsEnabled = false;
		checkedAgreed.IsEnabled = false;
		CheckUserName();
		LoginResult loginResult2;
		if (!string.IsNullOrEmpty(cachedUsername))
		{
			LoginResult loginResult = await cachedResult.ConfigureAwait(continueOnCapturedContext: true);
			if (userName.Text == cachedUsername)
			{
				if (loginResult.Status == ResponseStatus.Ok)
				{
					Application.Current.MainWindow = App.mainWindow;
					App.mainWindow.Show();
					await App.mainWindow.ShowWindow().ConfigureAwait(continueOnCapturedContext: true);
					Close();
					return;
				}
				loginResult2 = loginResult;
			}
			else
			{
				if (loginResult.Status == ResponseStatus.Ok)
				{
					App.mainWindow.Close();
					App.mainWindow = null;
					State.ResetState();
				}
				loginResult2 = await LoginTask(userName.Text).ConfigureAwait(continueOnCapturedContext: true);
			}
			cachedUsername = string.Empty;
		}
		else
		{
			loginResult2 = await LoginTask(userName.Text).ConfigureAwait(continueOnCapturedContext: true);
		}
		if (loginResult2.Status == ResponseStatus.Ok)
		{
			State.InitializeLicense();
			MainWindow mainframe = new MainWindow();
			await mainframe.PrepareWindow(userName.Text).ConfigureAwait(continueOnCapturedContext: true);
			Application.Current.MainWindow = mainframe;
			mainframe.Show();
			await mainframe.ShowWindow().ConfigureAwait(continueOnCapturedContext: true);
			Close();
		}
		else
		{
			string text = "";
			if (!string.IsNullOrEmpty(loginResult2.ClientIp))
			{
				text = "\r\nClient IP: " + loginResult2.ClientIp;
			}
			string message = "Error while logging in." + text;
			if (loginResult2.Status == ResponseStatus.NotActive)
			{
				message = "Login still not active." + text;
			}
			else if (loginResult2.Status == ResponseStatus.Locked)
			{
				message = "Login locked.\r\n.Please try after 5 minutes." + text;
			}
			MessageWindow messageWindow = new MessageWindow(message, MessageWindowType.Error);
			messageWindow.Owner = this;
			messageWindow.ShowDialog();
		}
		Cursor = old;
		buttonChangeIp.IsEnabled = true;
		buttonLogin.IsEnabled = true;
		userName.IsEnabled = true;
		checkedAgreed.IsEnabled = true;
	}

	private void CheckUserName()
	{
		if (userName.Text != Global.Login)
		{
			Global.Login = userName.Text;
		}
		if (userName.Text != loginConfig.LastUserName)
		{
			loginConfig.LastUserName = userName.Text;
			loginConfig.Save();
		}
	}

	private async void ButtonChangeIp_Click(object sender, RoutedEventArgs e)
	{
		CheckUserName();
		(await ChangeIpDialog.CreateAsync().ConfigureAwait(continueOnCapturedContext: true)).ShowDialog();
	}

	private void ButtonLanguageEnglish_Click(object sender, RoutedEventArgs e)
	{
		SetLoginLanguage(Sam.Models.Language.English);
	}

	private void ButtonLanguageChina_Click(object sender, RoutedEventArgs e)
	{
		SetLoginLanguage(Sam.Models.Language.Chinese);
	}

	private void SetLoginLanguage(Language lang)
	{
		buEng.IsChecked = lang == Sam.Models.Language.English;
		buChi.IsChecked = lang == Sam.Models.Language.Chinese;
		loginConfig.Language = lang;
		Global.SetLanguage(lang);
		loginConfig.Save();
	}

	private void Agreement_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		ProcessHelper.OpenBrowser("https://secure.na3.adobesign.com/public/esignWidget?wid=CBFCIBAA3AAABLblqZhCkn9vSJb0zgD-C54ay2FPB6ctAWvyjIMeE-wODNBlQY8SKzP4KeufIpbLAsMazEi8*&hosted=false");
	}

	private void Agreed_Toggled(object sender, RoutedEventArgs e)
	{
		CheckBox checkBox = sender as CheckBox;
		SetAgreed(checkBox.IsChecked == true);
	}

	private void SetAgreed(bool agreed)
	{
		loginConfig.Agreed = agreed;
		loginConfig.Save();
		buttonLogin.IsEnabled = agreed;
		buttonChangeIp.IsEnabled = agreed;
	}

	private void ButtonHome_Click(object sender, RoutedEventArgs e)
	{
		Process.Start(new ProcessStartInfo
		{
			FileName = "https://westernpips.com",
			UseShellExecute = true
		});
	}

	private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		object originalSource = e.OriginalSource;
		if (!IsInteractiveElement((DependencyObject)((originalSource is DependencyObject) ? originalSource : null)))
		{
			DragMove();
		}
	}

	private bool IsInteractiveElement(DependencyObject source)
	{
		while (source != null)
		{
			if (source is ButtonBase || source is TextBox || source is PasswordBox || source is ComboBox || source is ListBox || source is Slider)
			{
				return true;
			}
			if (source is FrameworkElement frameworkElement && frameworkElement.Cursor == Cursors.Hand)
			{
				return true;
			}
			source = VisualTreeHelper.GetParent(source);
		}
		return false;
	}

	private static async Task<LoginResult> LoginTask(string username)
	{
		await CreateClient(username).ConfigureAwait(continueOnCapturedContext: false);
		if (Global.ApiClient == null)
		{
			return new LoginResult
			{
				Status = ResponseStatus.NotAllowed
			};
		}
		Task<SubscriptionLoginResponseDto?> loginTask = Global.ApiClient.SubscriptionLoginAsync();
		Task<UpdateVersionDto?> versionTask = Global.ApiClient.UpdateVersionAsync("private7");
		InlineArray2<Task> buffer = default;
		buffer[0] = loginTask;
		buffer[1] = versionTask;
		await Task.WhenAll(buffer).ConfigureAwait(continueOnCapturedContext: false);
		SubscriptionLoginResponseDto result = loginTask.Result;
		UpdateVersionDto result2 = versionTask.Result;
		if (result != null && result.Status == ResponseStatus.Ok)
		{
			if (result2 != null && !string.IsNullOrEmpty(result2.Version))
			{
				Global.UpdateVersion = Version.Parse(result2.Version);
				Global.UpdateVersionDisplay = Global.UpdateVersion.Build.ToString();
				if (Global.UpdateVersion.Revision > 0)
				{
					Global.UpdateVersionDisplay = $"{Global.UpdateVersion.Build}.{Global.UpdateVersion.Revision}";
				}
			}
			Global.Subscription = result;
			return new LoginResult
			{
				Status = result.Status,
				ClientIp = result.ClientIp
			};
		}
		return (result != null) ? new LoginResult
		{
			Status = result.Status,
			ClientIp = result.ClientIp
		} : new LoginResult
		{
			Status = ResponseStatus.InvalidParameters
		};
	}

	private static async Task CreateClient(string username)
	{
		if (string.IsNullOrEmpty(Global.HostId) && !string.IsNullOrEmpty(Global.ServerAddress))
		{
			Global.HostId = await ComputerId.GetAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		Global.ApiClient = new Client(Global.ServerAddress, "Private7", username, Global.HostId, Global.ClientVersion.Build);
		Global.ApiClient.ConfigurationServer = Global.ConfigurationServerAddress;
		Global.ApiClient.ConfigurationOidcAuthority = Global.ConfigurationOidcAuthority;
		Global.ApiClient.ConfigurationOidcClientId = Global.ConfigurationOidcClientId;
		Global.ApiClient.ConfigurationOidcClientSecret = Global.ConfigurationOidcClientSecret;
		Global.ApiClient.ConfigurationOidcScope = Global.ConfigurationOidcScope;
		Client.ConfigurationLoginProvider = () => Global.Login;
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		if (Application.Current.MainWindow == this)
		{
			Task.Run(() =>
			{
				Environment.Exit(0);
			});
		}
	}}
