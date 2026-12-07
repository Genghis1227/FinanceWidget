using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace FinanceWidget
{
    public partial class GoogleLoginWindow : Window
    {
        private const string FinanceHomeUrl = "https://www.google.com/finance/";
        public bool LoginSucceeded { get; private set; } = false;

        public GoogleLoginWindow()
        {
            InitializeComponent();
            ApplyWindowTheme(IsWindowsDarkTheme());
        }

        private static bool IsWindowsDarkTheme()
        {
            try
            {
                object? value = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme",
                    0);
                if (value is int intValue)
                {
                    return intValue == 0;
                }
            }
            catch
            {
                // Fallback to dark theme if registry lookup is unavailable
            }
            return true;
        }

        private void ApplyWindowTheme(bool isDark)
        {
            if (isDark)
            {
                RootGrid.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#131314"));
                HeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#202124"));
                HeaderBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3c4043"));
                HeaderTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e8eaed"));
                HeaderSubtitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9aa0a6"));
            }
            else
            {
                RootGrid.Background = Brushes.White;
                HeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f8f9fa"));
                HeaderBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#dadce0"));
                HeaderTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#202124"));
                HeaderSubtitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5f6368"));
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await LoginBrowser.EnsureCoreWebView2Async(null);
            LoginBrowser.CoreWebView2.Settings.IsStatusBarEnabled = false;
            LoginBrowser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            LoginBrowser.CoreWebView2.NavigationCompleted += LoginBrowser_NavigationCompleted;

            string continueUrl = Uri.EscapeDataString(FinanceHomeUrl);
            LoginBrowser.CoreWebView2.Navigate($"https://accounts.google.com/AccountChooser?continue={continueUrl}");
        }

        private async void LoginBrowser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess || LoginBrowser.CoreWebView2 == null) return;

            string currentUrl = LoginBrowser.CoreWebView2.Source ?? string.Empty;
            if (!currentUrl.Contains("google.com/finance", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var cookies = await LoginBrowser.CoreWebView2.CookieManager.GetCookiesAsync("https://www.google.com");
                if (cookies.Any(c => c.Name == "SID" || c.Name == "HSID"))
                {
                    LoginSucceeded = true;
                    DialogResult = true;
                    Close();
                }
            }
            catch
            {
                // If redirected back to Finance after login, treat as complete
                LoginSucceeded = true;
                DialogResult = true;
                Close();
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            LoginBrowser.Dispose();
            base.OnClosed(e);
        }
    }
}
