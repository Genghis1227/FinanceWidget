using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Web.WebView2.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FinanceWidget
{
    public partial class App : Application
    {
        public static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        private static readonly Regex ValidTickerRegex = new(@"^[A-Z0-9.\-:^=]{1,32}$", RegexOptions.Compiled);
        private static readonly HashSet<string> AllowedExternalHosts = new(StringComparer.OrdinalIgnoreCase)
        {
            "github.com",
            "trinhism.com"
        };
        private static readonly HttpClient SharedHttpClient = CreateHttpClient();
        private static readonly string WebView2UserDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FinanceWidget",
            "WebView2");

        private TaskbarIcon? _taskbarIcon;
        private Task<CoreWebView2Environment>? _webViewEnvironmentTask;
        private string _settingsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FinanceWidget", "appsettings.json");
        private const string GitHubRepoUrl = "https://github.com/Genghis1227/FinanceWidget";
        private const string GitHubApiUrl = "https://api.github.com/repos/Genghis1227/FinanceWidget/releases/latest";

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("FinanceWidget-Updater");
            return client;
        }

        public static bool TrySanitizeTicker(string? rawTicker, out string sanitized)
        {
            sanitized = (rawTicker ?? string.Empty).Trim().ToUpperInvariant();
            return !string.IsNullOrEmpty(sanitized) &&
                   !sanitized.Contains("..", StringComparison.Ordinal) &&
                   ValidTickerRegex.IsMatch(sanitized);
        }

        public Task<CoreWebView2Environment> GetWebViewEnvironmentAsync()
        {
            if (_webViewEnvironmentTask == null || _webViewEnvironmentTask.IsFaulted || _webViewEnvironmentTask.IsCanceled)
            {
                Directory.CreateDirectory(WebView2UserDataFolder);
                _webViewEnvironmentTask = CoreWebView2Environment.CreateAsync(null, WebView2UserDataFolder);
            }
            return _webViewEnvironmentTask;
        }

        private bool _isShuttingDown = false;
        private GoogleLoginWindow? _activeLoginWindow;
        public static bool HasShownLoginPrompt = false;
        public bool HideTitleBars { get; set; } = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Keep app alive even if all widgets are closed
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Load saved state first to populate settings before building tray icon
            LoadState();

            // Initialize Tray Icon
            _taskbarIcon = new TaskbarIcon
            {
                IconSource = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/icon.png")),
                ToolTipText = $"Finance Widget Manager (v{Version})"
            };

            _taskbarIcon.TrayMouseDoubleClick += (s, args) => BringWidgetsToFront();

            // Build Tray Context Menu
            var contextMenu = new ContextMenu();
            
            var addWidgetMenuItem = new MenuItem { Header = "Add New Widget" };
            addWidgetMenuItem.Click += (s, args) => SpawnNewWidget();
            
            var refreshAllMenuItem = new MenuItem { Header = "Refresh All" };
            refreshAllMenuItem.Click += (s, args) => RefreshAllWidgets();

            var hideTitleBarsMenuItem = new MenuItem 
            { 
                Header = "Hide Title Bars", 
                IsCheckable = true, 
                IsChecked = HideTitleBars 
            };
            hideTitleBarsMenuItem.Click += (s, args) => 
            {
                HideTitleBars = hideTitleBarsMenuItem.IsChecked;
                ApplyTitleBarVisibility();
                SaveState();
            };
            
            var releaseNotesMenuItem = new MenuItem { Header = "Release Notes" };
            releaseNotesMenuItem.Click += (s, args) => OpenUrl($"{GitHubRepoUrl}/blob/main/ReleaseNotes/latest_release_notes.md");

            var checkUpdatesMenuItem = new MenuItem { Header = "Check for Updates" };
            checkUpdatesMenuItem.Click += async (s, args) => await CheckForUpdatesAsync(true);

            var loginMenuItem = new MenuItem { Header = "Sign in to Google" };
            loginMenuItem.Click += (s, args) => OpenGoogleLogin();

            var exitMenuItem = new MenuItem { Header = "Exit All" };
            exitMenuItem.Click += (s, args) => 
            {
                _isShuttingDown = true;
                SaveState();
                Current.Shutdown();
            };

            contextMenu.Items.Add(addWidgetMenuItem);
            contextMenu.Items.Add(refreshAllMenuItem);
            contextMenu.Items.Add(hideTitleBarsMenuItem);
            contextMenu.Items.Add(releaseNotesMenuItem);
            contextMenu.Items.Add(checkUpdatesMenuItem);
            contextMenu.Items.Add(loginMenuItem);
            contextMenu.Items.Add(new Separator());
            contextMenu.Items.Add(exitMenuItem);

            _taskbarIcon.ContextMenu = contextMenu;
        }

        private void LoadState()
        {
            if (File.Exists(_settingsFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_settingsFilePath);
                    var state = JsonSerializer.Deserialize<AppState>(json);

                    if (state != null)
                    {
                        HideTitleBars = state.HideTitleBars;

                        if (state.Widgets != null && state.Widgets.Count > 0)
                        {
                            bool openedAny = false;
                            foreach (var config in state.Widgets)
                            {
                                if (!TrySanitizeTicker(config.Ticker, out string ticker)) continue;
                                var widget = new MainWindow(ticker, config.Left, config.Top, config.Width, config.Height, config.KeepOnTop);
                                widget.Show();
                                openedAny = true;
                            }
                            if (openedAny) return;
                        }
                    }
                }
                catch
                {
                    // If error parsing, ignore and fallback to default
                }
            }

            // Fallback to default if no widgets exist
            SpawnNewWidget(isFirstRun: true);
        }

        private void SaveState()
        {
            var state = new AppState
            {
                HideTitleBars = HideTitleBars
            };
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mw)
                {
                    state.Widgets.Add(new WidgetConfig
                    {
                        Ticker = mw.CurrentTicker,
                        Left = mw.Left,
                        Top = mw.Top,
                        Width = mw.ActualWidth,
                        Height = mw.ActualHeight,
                        KeepOnTop = mw.Topmost
                    });
                }
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
                string json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
                string tempPath = $"{_settingsFilePath}.tmp";
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, _settingsFilePath, overwrite: true);
            }
            catch
            {
                // Ignore save errors
            }
        }

        public void SpawnNewWidgetFromTicker(string ticker)
        {
            if (TrySanitizeTicker(ticker, out string sanitized))
            {
                var widget = new MainWindow(sanitized);
                widget.Show();
            }
        }

        public void SpawnNewWidget(bool isFirstRun = false)
        {
            var prompt = new AddTickerWindow();
            
            // If it's the first run, we might want to center it better or provide different context
            // But for now, just showing the dialog is a big improvement over a silent default.
            
            if (prompt.ShowDialog() == true)
            {
                if (TrySanitizeTicker(prompt.Ticker, out string ticker))
                {
                    var widget = new MainWindow(ticker);
                    widget.Show();
                }
            }
            else if (isFirstRun)
            {
                // If user cancels on first run, and there are no windows, we should probably 
                // either exit or show a default so the app isn't just a hidden tray icon.
                // However, the user said they DON'T want the default JEPQ.
                // Let's just exit if they cancel the very first prompt and nothing else is open.
                if (Application.Current.Windows.Count == 0)
                {
                    Current.Shutdown();
                }
            }
        }

        private void BringWidgetsToFront()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow)
                {
                    if (window.WindowState == WindowState.Minimized)
                    {
                        window.WindowState = WindowState.Normal;
                    }
                    window.Activate();
                    window.Focus();
                }
            }
        }

        private void RefreshAllWidgets()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mw)
                {
                    mw.RefreshWidget();
                }
            }
        }

        public void OpenGoogleLogin()
        {
            if (_activeLoginWindow != null)
            {
                if (_activeLoginWindow.WindowState == WindowState.Minimized)
                {
                    _activeLoginWindow.WindowState = WindowState.Normal;
                }
                _activeLoginWindow.Activate();
                _activeLoginWindow.Focus();
                return;
            }

            var loginWindow = new GoogleLoginWindow();
            _activeLoginWindow = loginWindow;
            try
            {
                if (loginWindow.ShowDialog() == true && loginWindow.LoginSucceeded)
                {
                    RefreshAllWidgets();
                }
            }
            finally
            {
                _activeLoginWindow = null;
            }
        }

        private void ApplyTitleBarVisibility()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mw)
                {
                    mw.SetTitleBarVisibility(!HideTitleBars);
                }
            }
        }

        public async Task CheckForUpdatesAsync(bool manualCheck)
        {
            try
            {
                var response = await SharedHttpClient.GetStringAsync(GitHubApiUrl);
                using var doc = JsonDocument.Parse(response);
                var latestVersionTag = doc.RootElement.GetProperty("tag_name").GetString()?.Replace("v", "") ?? "";

                if (IsNewerVersion(latestVersionTag, Version))
                {
                    var result = MessageBox.Show(
                        $"A new version (v{latestVersionTag}) is available!\n\nWould you like to go to the download page?",
                        "Update Available",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                    if (result == MessageBoxResult.Yes)
                    {
                        OpenUrl($"{GitHubRepoUrl}/releases/latest");
                    }
                }
                else if (manualCheck)
                {
                    MessageBox.Show(
                        $"You are running the latest version (v{Version}).",
                        "No Updates Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                if (manualCheck)
                {
                    MessageBox.Show($"Error checking for updates: {ex.Message}", "Update Check Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool IsNewerVersion(string latest, string current)
        {
            if (System.Version.TryParse(latest, out var latestVer) && System.Version.TryParse(current, out var currentVer))
            {
                return latestVer > currentVer;
            }
            return false;
        }

        public void OpenUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !AllowedExternalHosts.Contains(uri.Host))
            {
                MessageBox.Show("Blocked opening an unapproved link.", "Security Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open link: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (!_isShuttingDown)
            {
                SaveState();
            }
            _taskbarIcon?.Dispose();
            base.OnExit(e);
        }
    }
}
