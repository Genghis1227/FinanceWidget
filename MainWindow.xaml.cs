using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FinanceWidget
{
    public partial class MainWindow : Window
    {
        private const string FinanceQuoteBaseUrl = "https://www.google.com/finance/quote";

        private static readonly SolidColorBrush DarkWidgetBrush = CreateFrozenBrush("#131314");
        private static readonly SolidColorBrush DarkDragHandleBrush = CreateFrozenBrush("#202124");
        private static readonly SolidColorBrush DarkTickerBrush = CreateFrozenBrush("#bdc1c6");
        private static readonly SolidColorBrush LightDragHandleBrush = CreateFrozenBrush("#f1f3f4");
        private static readonly SolidColorBrush LightTickerBrush = CreateFrozenBrush("#5f6368");

        private bool _isClosed = false;
        public string CurrentTicker { get; private set; }

        public MainWindow(string ticker, double left = double.NaN, double top = double.NaN, double width = 600, double height = 480, bool keepOnTop = false)
        {
            InitializeComponent();
            CurrentTicker = App.TrySanitizeTicker(ticker, out string sanitized) ? sanitized : string.Empty;

            if (width > 0) this.Width = width;
            if (height > 0) this.Height = height;

            if (!double.IsNaN(left) && !double.IsNaN(top))
            {
                this.WindowStartupLocation = WindowStartupLocation.Manual;
                this.Left = left;
                this.Top = top;
            }

            this.Topmost = keepOnTop;
            KeepOnTopMenuItem.IsChecked = keepOnTop;
            ApplyThemeAppearance(IsWindowsDarkTheme());
        }

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        internal static bool IsGoogleFinanceUrl(string? url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
            return uri.Scheme == Uri.UriSchemeHttps &&
                   uri.Host.Equals("www.google.com", StringComparison.OrdinalIgnoreCase) &&
                   uri.AbsolutePath.StartsWith("/finance", StringComparison.OrdinalIgnoreCase);
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Application.Current is App app)
                {
                    SetTitleBarVisibility(!app.HideTitleBars);
                }

                BrowserContainer.Opacity = 0; // Hide container instead of WebView2 to prevent rendering bugs

                var env = await ((App)Application.Current).GetWebViewEnvironmentAsync();
                if (_isClosed) return;

                await Browser.EnsureCoreWebView2Async(env);
                if (_isClosed || Browser.CoreWebView2 == null) return;

                // Harden WebView2 settings and disable unused features/toolbars
                var settings = Browser.CoreWebView2.Settings;
                settings.IsStatusBarEnabled = false;
                settings.AreDefaultContextMenusEnabled = false;
                settings.IsZoomControlEnabled = false;
                settings.IsBuiltInErrorPageEnabled = false;
                settings.AreDevToolsEnabled = false;
                settings.AreHostObjectsAllowed = false;
                settings.IsWebMessageEnabled = false;
                settings.IsGeneralAutofillEnabled = false;

                Browser.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
                Browser.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
                Browser.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;

                LoadTicker(CurrentTicker);
            }
            catch (Exception ex)
            {
                if (!_isClosed)
                {
                    MessageBox.Show(
                        $"Unable to initialize Finance Widget browser. Ensure Microsoft Edge WebView2 Runtime is installed.\n\nDetails: {ex.Message}",
                        "Initialization Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    Close();
                }
            }
        }

        private void CoreWebView2_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!IsGoogleFinanceUrl(e.Uri))
            {
                e.Cancel = true;
            }
        }

        private void CoreWebView2_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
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

        private void ApplyThemeAppearance(bool isDark, Color? detectedBg = null)
        {
            Brush backgroundBrush;
            if (detectedBg.HasValue)
            {
                var customBrush = new SolidColorBrush(detectedBg.Value);
                customBrush.Freeze();
                backgroundBrush = customBrush;
            }
            else
            {
                backgroundBrush = isDark ? DarkWidgetBrush : Brushes.White;
            }

            WidgetBorder.Background = backgroundBrush;
            DragHandleBorder.Background = isDark ? DarkDragHandleBrush : LightDragHandleBrush;
            TickerLabel.Foreground = isDark ? DarkTickerBrush : LightTickerBrush;
        }

        private async Task SyncThemeWithPageAsync()
        {
            if (_isClosed || Browser.CoreWebView2 == null) return;

            const string detectScript = @"
                (function() {
                    function parseRgb(str) {
                        if (!str) return null;
                        var m = str.match(/rgba?\(\s*(\d+),\s*(\d+),\s*(\d+)(?:,\s*([\d.]+))?\s*\)/);
                        if (!m) return null;
                        var a = m[4] !== undefined ? parseFloat(m[4]) : 1;
                        if (a === 0) return null;
                        return [parseInt(m[1], 10), parseInt(m[2], 10), parseInt(m[3], 10)];
                    }
                    function luminance(rgb) {
                        return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
                    }
                    var els = [document.body, document.documentElement, document.querySelector('main'), document.querySelector('#yDmH0d')];
                    for (var i = 0; i < els.length; i++) {
                        if (!els[i]) continue;
                        var rgb = parseRgb(window.getComputedStyle(els[i]).backgroundColor);
                        if (rgb) {
                            return { isDark: luminance(rgb) < 128, r: rgb[0], g: rgb[1], b: rgb[2] };
                        }
                    }
                    var textEl = document.querySelector('h1') || document.body;
                    if (textEl) {
                        var textRgb = parseRgb(window.getComputedStyle(textEl).color);
                        if (textRgb) {
                            return { isDark: luminance(textRgb) > 128, r: null, g: null, b: null };
                        }
                    }
                    var prefersDark = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
                    return { isDark: !!prefersDark, r: null, g: null, b: null };
                })()
            ";

            try
            {
                string raw = await Browser.CoreWebView2.ExecuteScriptAsync(detectScript);
                if (_isClosed) return;

                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    bool isDark = root.TryGetProperty("isDark", out var darkProp) && darkProp.GetBoolean();
                    Color? detectedBg = null;
                    if (root.TryGetProperty("r", out var rProp) && rProp.ValueKind == JsonValueKind.Number &&
                        root.TryGetProperty("g", out var gProp) && gProp.ValueKind == JsonValueKind.Number &&
                        root.TryGetProperty("b", out var bProp) && bProp.ValueKind == JsonValueKind.Number)
                    {
                        detectedBg = Color.FromRgb(
                            (byte)Math.Clamp(rProp.GetInt32(), 0, 255),
                            (byte)Math.Clamp(gProp.GetInt32(), 0, 255),
                            (byte)Math.Clamp(bProp.GetInt32(), 0, 255));
                    }
                    ApplyThemeAppearance(isDark, detectedBg);
                    return;
                }
            }
            catch
            {
                // Fallback to Windows theme if page inspection fails
            }

            if (!_isClosed)
            {
                ApplyThemeAppearance(IsWindowsDarkTheme());
            }
        }

        private void LoadTicker(string ticker)
        {
            if (_isClosed || Browser.CoreWebView2 == null) return;
            if (!App.TrySanitizeTicker(ticker, out string sanitized)) return;

            CurrentTicker = sanitized;
            BrowserContainer.Opacity = 0;
            ApplyThemeAppearance(IsWindowsDarkTheme());

            string encodedTicker = Uri.EscapeDataString(sanitized).Replace("%3A", ":");
            Browser.CoreWebView2.Navigate($"{FinanceQuoteBaseUrl}/{encodedTicker}");
            TickerLabel.Text = sanitized.Split(':')[0];
        }

        public void RefreshWidget()
        {
            if (!_isClosed && Browser.CoreWebView2 != null)
            {
                BrowserContainer.Opacity = 0;
                Browser.CoreWebView2.Reload();
            }
        }

        public void SetTitleBarVisibility(bool visible)
        {
            DragHandleBorder.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
            if (chrome != null)
            {
                chrome.CaptionHeight = visible ? 20 : 0;
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            RefreshWidget();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshWidget();
        }

        private async void CoreWebView2_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                if (_isClosed || !e.IsSuccess || Browser.CoreWebView2 == null) return;

                string currentUrl = Browser.CoreWebView2.Source ?? string.Empty;
                if (!IsGoogleFinanceUrl(currentUrl))
                {
                    BrowserContainer.Opacity = 1;
                    return;
                }

                // Detect Google Finance's active theme before making page containers transparent
                await SyncThemeWithPageAsync();
                if (_isClosed || Browser.CoreWebView2 == null) return;

                await Browser.CoreWebView2.ExecuteScriptAsync(GetCleanupScript());
                if (_isClosed) return;

                // Show after applying styles to prevent any flash
                await Task.Delay(300);
                if (_isClosed) return;

                BrowserContainer.Opacity = 1;

                // Check if we should suggest login
                await CheckLoginStatusAsync();
            }
            catch
            {
                if (!_isClosed)
                {
                    BrowserContainer.Opacity = 1;
                }
            }
        }

        private async Task CheckLoginStatusAsync()
        {
            if (_isClosed || Browser.CoreWebView2 == null) return;

            bool isLoggedIn = false;
            try
            {
                // Most reliable way to check for Google login is checking for the SID or HSID cookies
                var cookies = await Browser.CoreWebView2.CookieManager.GetCookiesAsync("https://www.google.com");
                isLoggedIn = cookies.Any(c => c.Name == "SID" || c.Name == "HSID");
            }
            catch
            {
                try
                {
                    // Fallback to DOM check if cookie manager fails
                    string script = @"(function() { return !!document.querySelector('a[href*=""accounts.google.com/ServiceLogin""]') || !!Array.from(document.querySelectorAll('span, div, a, button')).find(el => el.textContent.trim() === 'Sign in'); })()";
                    string result = await Browser.CoreWebView2.ExecuteScriptAsync(script);
                    isLoggedIn = !(result != null && result.Equals("true", StringComparison.OrdinalIgnoreCase));
                }
                catch
                {
                    return;
                }
            }

            if (_isClosed) return;

            if (!isLoggedIn)
            {
                LoginSuggestionBorder.Visibility = Visibility.Visible;

                if (!App.HasShownLoginPrompt)
                {
                    App.HasShownLoginPrompt = true;
                    var prompt = new LoginPromptWindow();
                    if (prompt.ShowDialog() == true && prompt.WantsToLogin)
                    {
                        LoginToGoogle_Click(this, new RoutedEventArgs());
                    }
                }
            }
            else
            {
                LoginSuggestionBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            {
                if (e.OriginalSource is DependencyObject dep)
                {
                    DependencyObject? parent = dep;
                    while (parent != null)
                    {
                        if (parent is Button)
                            return;
                        parent = VisualTreeHelper.GetParent(parent);
                    }
                }
                this.DragMove();
            }
        }

        private void KeepOnTop_Click(object sender, RoutedEventArgs e)
        {
            Topmost = KeepOnTopMenuItem.IsChecked;
        }

        private void AddNewWidget_Click(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).SpawnNewWidget();
        }

        private void ReleaseNotes_Click(object sender, RoutedEventArgs e)
        {
            var app = (App)Application.Current;
            app.OpenUrl("https://github.com/Genghis1227/FinanceWidget/blob/main/ReleaseNotes/latest_release_notes.md");
        }

        private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
        {
            var app = (App)Application.Current;
            await app.CheckForUpdatesAsync(true);
        }

        private void LoginToGoogle_Click(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).OpenGoogleLogin();
        }

        private void DismissLoginSuggestion_Click(object sender, RoutedEventArgs e)
        {
            LoginSuggestionBorder.Visibility = Visibility.Collapsed;
        }

        private void CloseWidget_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            if (Browser.CoreWebView2 != null)
            {
                Browser.CoreWebView2.NavigationStarting -= CoreWebView2_NavigationStarting;
                Browser.CoreWebView2.NewWindowRequested -= CoreWebView2_NewWindowRequested;
                Browser.CoreWebView2.NavigationCompleted -= CoreWebView2_NavigationCompleted;
            }
            Browser.Dispose();
            base.OnClosed(e);
        }

        private string GetCleanupScript()
        {
            return @"
                (function() {
                    var style = document.getElementById('fw-cleanup-style');
                    if (!style) {
                        style = document.createElement('style');
                        style.id = 'fw-cleanup-style';
                        document.head.appendChild(style);
                    }
                    style.textContent = `
                        /* Hide the top banner and all its variations */
                        header, nav, #gb, footer, [role=""banner""], [role=""navigation""], [role=""complementary""], 
                        [data-wiz-component*=""Header""], [data-wiz-component*=""header""],
                        div.pYTkkf-hSRGPd, .pYTkkf-hSRGPd, div.Njxgkf, div.gguZDb, div.ZhXxed, .XYsxHc, .HwD9Ce,
                        a[aria-label*=""Search""], button[aria-label*=""Settings""], .pYTkkf-Bz112c-LgbsSe,
                        button[aria-label*=""thread""], button[aria-label*=""Research""], button[aria-label*=""history""],
                        /* Hide the sticky header bar, JEPQ/Research tabs bar, and breadcrumb bar */
                        div.OE5XRd, div.Gbn51b, div.PW49pd,
                        /* Additional bottom panels and AI research bars */
                        .Gxz3Gc, .myl5Qd, .Q9vWud, .UTDcwe, .o55QVb { 
                            display: none !important; 
                            visibility: hidden !important;
                            height: 0 !important;
                            max-height: 0 !important;
                            overflow: hidden !important;
                            pointer-events: none !important;
                        }

                        /* Remove the hardcoded 64px offsets and gaps */
                        body, #yDmH0d, .Y8k45b, .lkrQle, .t4pbz, .XYsxHc, .DJj6Nc, .ZkAH1b, main, .V837kb { 
                            background: transparent !important; 
                            padding-top: 0 !important; 
                            margin-top: 0 !important; 
                            top: 0 !important;
                        }

                        body, #yDmH0d {
                            margin: 0 !important; 
                            padding: 0 !important; 
                            overflow: hidden !important; 
                        }

                        /* Give a small top padding so the title is visible */
                        .Y8k45b, .lkrQle, main {
                            padding-top: 8px !important;
                        }

                        button[aria-label*='list' i], button[aria-label*='follow' i], button[aria-label*='watchlist' i], button[class*='G2Lw2'], [class*='G2Lw2'] { display: none !important; }

                        ::-webkit-scrollbar { display: none !important; }
                    `;

                    // One-time simulation of a click on the background to dismiss any persistent overlays or tooltips
                    setTimeout(function() {
                        try {
                            document.body.click();
                            var main = document.querySelector('main');
                            if (main) main.click();
                        } catch(e) {}
                    }, 500);

                    function isolateChart() {
                        var price = document.querySelector('.YMlS1d') || document.querySelector('.YMlKec.fxKbKc') || document.querySelector('div.V837kb');
                        var chart = document.querySelector('canvas');
                        var timeline = document.querySelector('[role=""tablist""]') || document.querySelector('.D249ge');
                        var breadcrumb = document.querySelector('a.DJj6Nc') || document.querySelector('.DJj6Nc');

                        // Robust Title Detection
                        var title = null;
                        var allH1s = document.querySelectorAll('h1');
                        for (var qi = 0; qi < allH1s.length; qi++) {
                            var t = (allH1s[qi].textContent || '').trim();
                            if (t.length > 5 && t !== 'Finance') { title = allH1s[qi]; break; }
                        }

                        if (!title && price) {
                            var parent = price.closest('.Y8k45b') || price.parentElement;
                            if (parent) {
                                var candidates = parent.querySelectorAll('div, span');
                                for (var i = 0; i < candidates.length; i++) {
                                    var txt = (candidates[i].textContent || '').trim();
                                    if (txt.length > 10 && !candidates[i].contains(price) && !candidates[i].querySelector('canvas')) {
                                        title = candidates[i];
                                        break;
                                    }
                                }
                            }
                        }

                        function safeHide(el) {
                            if (!el || el.tagName === 'BODY' || el.tagName === 'HTML') return;
                            if (el.dataset && el.dataset.fwHidden === '1') return;
                            if (price && el.contains(price)) return;
                            if (chart && el.contains(chart)) return;
                            if (title && el.contains(title)) return;
                            if (timeline && el.contains(timeline)) return;
                            if (breadcrumb && el.contains(breadcrumb)) return;
                            if (el.classList && (el.classList.contains('Y8k45b') || el.classList.contains('lkrQle'))) return;

                            el.style.setProperty('display', 'none', 'important');
                            if (el.dataset) el.dataset.fwHidden = '1';
                        }

                        if (price) {
                            var allEls = document.querySelectorAll('body > *, body > * > *');
                            var toHide = [];
                            for (var i = 0; i < allEls.length; i++) {
                                var node = allEls[i];
                                if (node.dataset && node.dataset.fwHidden === '1') continue;
                                if (node.classList.contains('pYTkkf-hSRGPd') || node.classList.contains('ZhXxed')) {
                                    toHide.push({ el: node, force: true });
                                    continue;
                                }
                                var cs = window.getComputedStyle(node);
                                if (cs.position === 'fixed' || cs.position === 'sticky') {
                                    toHide.push({ el: node, force: false });
                                }
                            }
                            for (var i = 0; i < toHide.length; i++) {
                                if (toHide[i].force) {
                                    toHide[i].el.style.setProperty('display', 'none', 'important');
                                    if (toHide[i].el.dataset) toHide[i].el.dataset.fwHidden = '1';
                                } else {
                                    safeHide(toHide[i].el);
                                }
                            }
                        }

                        var badTexts = ['research', 'search for stocks', 'search or ask a question', 'build a watchlist', 'you may be interested in', 'discover more', 'compare markets', 'overview', 'financials', 'about'];
                        var headings = document.querySelectorAll('h2, h3');
                        for (var i = 0; i < headings.length; i++) {
                            var txt = (headings[i].textContent || '').trim().toLowerCase();
                            for (var t = 0; t < badTexts.length; t++) {
                                if (txt === badTexts[t]) {
                                    var section = headings[i].closest('section') || headings[i].closest('[class]');
                                    safeHide(section || headings[i].parentElement);
                                    break;
                                }
                            }
                        }

                        if (timeline) {
                            var timelineContainer = timeline.closest('[class]') || timeline.parentElement;
                            if (timelineContainer) {
                                var nextSib = timelineContainer.nextElementSibling;
                                while (nextSib) {
                                    safeHide(nextSib);
                                    nextSib = nextSib.nextElementSibling;
                                }
                            }
                        }

                        var allLinks = document.querySelectorAll('a, button, span');
                        var tabTexts = ['overview', 'financials', 'about'];
                        for (var i = 0; i < allLinks.length; i++) {
                            var linkTxt = (allLinks[i].textContent || '').trim().toLowerCase();
                            for (var t = 0; t < tabTexts.length; t++) {
                                if (linkTxt === tabTexts[t]) {
                                    var tabContainer = allLinks[i].parentElement;
                                    if (tabContainer && tabContainer !== timeline) {
                                        safeHide(tabContainer);
                                    }
                                    break;
                                }
                            }
                        }

                        var inputs = document.querySelectorAll('input[placeholder], textarea[placeholder]');
                        for (var i = 0; i < inputs.length; i++) {
                            var ph = (inputs[i].placeholder || '').toLowerCase();
                            if (ph.includes('search') || ph.includes('ask')) {
                                var p = inputs[i];
                                for (var k = 0; k < 6 && p.parentElement && p.parentElement.tagName !== 'BODY'; k++) p = p.parentElement;
                                safeHide(p);
                            }
                        }

                        if (title) {
                            var sib = title.previousElementSibling;
                            while (sib) {
                                if (breadcrumb && sib.contains(breadcrumb)) break;
                                if (!(sib.dataset && sib.dataset.fwHidden === '1')) {
                                    sib.style.setProperty('display', 'none', 'important');
                                    if (sib.dataset) sib.dataset.fwHidden = '1';
                                }
                                sib = sib.previousElementSibling;
                            }
                        }

                        if (document.documentElement.scrollTop !== 0) document.documentElement.scrollTop = 0;
                        if (document.body.scrollTop !== 0) document.body.scrollTop = 0;

                        if (title) {
                            var p = title;
                            for (var depth = 0; depth < 4; depth++) {
                                if (!p || p.tagName === 'BODY') break;
                                var items = p.querySelectorAll('button, [role=""button""], a');
                                for (var b = 0; b < items.length; b++) {
                                    var item = items[b];
                                    if (item === title || title.contains(item)) continue;
                                    if (item.dataset && item.dataset.fwHidden === '1') continue;
                                    item.style.setProperty('display', 'none', 'important');
                                    if (item.dataset) item.dataset.fwHidden = '1';
                                }
                                p = p.parentElement;
                            }
                        }

                        // Batch layout reads before style writes to avoid layout thrashing
                        function hideHeaderButtons(root, depth) {
                            if (!root || depth > 3) return;
                            var buttons = root.querySelectorAll(""button, [role='button']"");
                            var buttonsToHide = [];
                            for (var i = 0; i < buttons.length; i++) {
                                var btn = buttons[i];
                                if (btn.dataset && btn.dataset.fwHidden === '1') continue;
                                var rect = btn.getBoundingClientRect();
                                if (rect.width > 0 && rect.height > 0 && rect.top >= 0 && rect.top < 80) {
                                    buttonsToHide.push(btn);
                                }
                            }
                            for (var i = 0; i < buttonsToHide.length; i++) {
                                buttonsToHide[i].style.setProperty('display', 'none', 'important');
                                if (buttonsToHide[i].dataset) buttonsToHide[i].dataset.fwHidden = '1';
                            }
                            if (depth < 2) {
                                var hosts = root.querySelectorAll('c-wiz, [jscontroller], [jscontroller] > div');
                                for (var i = 0; i < hosts.length; i++) {
                                    if (hosts[i].shadowRoot) {
                                        hideHeaderButtons(hosts[i].shadowRoot, depth + 1);
                                    }
                                }
                            }
                        }
                        hideHeaderButtons(document, 0);
                    }

                    var scheduled = null;
                    function scheduleIsolate() {
                        if (scheduled !== null) return;
                        scheduled = setTimeout(function() {
                            scheduled = null;
                            isolateChart();
                        }, 200);
                    }

                    isolateChart();
                    setTimeout(isolateChart, 400);
                    setTimeout(isolateChart, 1200);

                    if (window.__fwObserver) {
                        window.__fwObserver.disconnect();
                    }
                    if (document.body) {
                        window.__fwObserver = new MutationObserver(scheduleIsolate);
                        window.__fwObserver.observe(document.body, { childList: true, subtree: true });
                    }
                })();
            ";
        }
    }
}
