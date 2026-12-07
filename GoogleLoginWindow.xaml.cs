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

        private static readonly SolidColorBrush DarkRootBrush = CreateFrozenBrush("#131314");
        private static readonly SolidColorBrush DarkHeaderBrush = CreateFrozenBrush("#202124");
        private static readonly SolidColorBrush DarkBorderBrush = CreateFrozenBrush("#3c4043");
        private static readonly SolidColorBrush DarkTitleBrush = CreateFrozenBrush("#e8eaed");
        private static readonly SolidColorBrush DarkSubtitleBrush = CreateFrozenBrush("#9aa0a6");

        private static readonly SolidColorBrush LightHeaderBrush = CreateFrozenBrush("#f8f9fa");
        private static readonly SolidColorBrush LightBorderBrush = CreateFrozenBrush("#dadce0");
        private static readonly SolidColorBrush LightTitleBrush = CreateFrozenBrush("#202124");
        private static readonly SolidColorBrush LightSubtitleBrush = CreateFrozenBrush("#5f6368");

        private bool _isClosed = false;
        public bool LoginSucceeded { get; private set; } = false;

        public GoogleLoginWindow()
        {
            InitializeComponent();
            ApplyWindowTheme(IsWindowsDarkTheme());
        }

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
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
                RootGrid.Background = DarkRootBrush;
                HeaderBorder.Background = DarkHeaderBrush;
                HeaderBorder.BorderBrush = DarkBorderBrush;
                HeaderTitle.Foreground = DarkTitleBrush;
                HeaderSubtitle.Foreground = DarkSubtitleBrush;
            }
            else
            {
                RootGrid.Background = Brushes.White;
                HeaderBorder.Background = LightHeaderBrush;
                HeaderBorder.BorderBrush = LightBorderBrush;
                HeaderTitle.Foreground = LightTitleBrush;
                HeaderSubtitle.Foreground = LightSubtitleBrush;
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var env = await ((App)Application.Current).GetWebViewEnvironmentAsync();
                if (_isClosed) return;

                await LoginBrowser.EnsureCoreWebView2Async(env);
                if (_isClosed || LoginBrowser.CoreWebView2 == null) return;

                var settings = LoginBrowser.CoreWebView2.Settings;
                settings.IsStatusBarEnabled = false;
                settings.AreDefaultContextMenusEnabled = true;
                settings.AreDevToolsEnabled = false;
                settings.AreHostObjectsAllowed = false;
                settings.IsWebMessageEnabled = false;

                LoginBrowser.CoreWebView2.NavigationStarting += LoginBrowser_NavigationStarting;
                LoginBrowser.CoreWebView2.NewWindowRequested += LoginBrowser_NewWindowRequested;
                LoginBrowser.CoreWebView2.NavigationCompleted += LoginBrowser_NavigationCompleted;

                string continueUrl = Uri.EscapeDataString(FinanceHomeUrl);
                LoginBrowser.CoreWebView2.Navigate($"https://accounts.google.com/AccountChooser?continue={continueUrl}");
            }
            catch (Exception ex)
            {
                if (!_isClosed)
                {
                    MessageBox.Show(
                        $"Unable to initialize Google Sign-In. Ensure Microsoft Edge WebView2 Runtime is installed.\n\nDetails: {ex.Message}",
                        "Sign-In Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    Close();
                }
            }
        }

        private void LoginBrowser_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                e.Cancel = true;
            }
        }

        private void LoginBrowser_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
        }

        private async void LoginBrowser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                if (_isClosed || !e.IsSuccess || LoginBrowser.CoreWebView2 == null) return;

                string currentUrl = LoginBrowser.CoreWebView2.Source ?? string.Empty;
                if (!MainWindow.IsGoogleFinanceUrl(currentUrl))
                {
                    return;
                }

                try
                {
                    var cookies = await LoginBrowser.CoreWebView2.CookieManager.GetCookiesAsync("https://www.google.com");
                    if (_isClosed) return;

                    if (cookies.Any(c => c.Name == "SID" || c.Name == "HSID"))
                    {
                        LoginSucceeded = true;
                        DialogResult = true;
                        Close();
                    }
                }
                catch
                {
                    if (!_isClosed)
                    {
                        LoginSucceeded = true;
                        DialogResult = true;
                        Close();
                    }
                }
            }
            catch
            {
                // Ignore errors if window closed mid-navigation
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            if (LoginBrowser.CoreWebView2 != null)
            {
                LoginBrowser.CoreWebView2.NavigationStarting -= LoginBrowser_NavigationStarting;
                LoginBrowser.CoreWebView2.NewWindowRequested -= LoginBrowser_NewWindowRequested;
                LoginBrowser.CoreWebView2.NavigationCompleted -= LoginBrowser_NavigationCompleted;
            }
            LoginBrowser.Dispose();
            base.OnClosed(e);
        }
    }
}
