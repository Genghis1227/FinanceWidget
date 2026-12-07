<p align="center">
  <img src="icon.png" alt="Finance Widget Icon" width="120"/>
</p>

<h1 align="center">Finance Widget (v1.0.0)</h1>

<p align="center">
  A lightweight, modern desktop application for Windows that displays clean, borderless stock and ETF charts powered by Google Finance.
</p>

## Download
You can download the latest version from the **[GitHub Releases](https://github.com/Genghis1227/FinanceWidget/releases)** page. The application is distributed as a ZIP archive; simply extract it and run `FinanceWidget.exe`.

## What's New
Check out the latest features and fixes in our **[Release Notes](ReleaseNotes/latest_release_notes.md)**. You can find the full history of changes in the **[ReleaseNotes](ReleaseNotes/)** directory.


## Features
- **Multi-Widget Support:** Spawn as many independent widgets as you want.
- **System Tray Integration:** Runs quietly in the background without cluttering your taskbar.
- **Tray Icon Double-Click:** Quickly bring all active widgets to the foreground by double-clicking the system tray icon.
- **State Persistence:** Automatically remembers your chosen ticker symbols, window positions, "Keep on Top" preferences, and "Hide Title Bars" setting across restarts.
- **Clean UI:** Injects custom CSS and JavaScript to strip away headers, footers, breadcrumbs, and sidebars from Google Finance — leaving just the essential data.
- **Widget Refresh Controls:** Refresh individual widgets directly via a title bar button or context menu, or refresh all widgets simultaneously from the system tray context menu.
- **Borderless Graph Toggle:** Hide window drag handles/borders globally from the system tray context menu for a completely clean, graph-only appearance. When hidden, the entire top section remains clickable and interactive.
- **Aggressive Watchlist Stripping:** Automatically hides the Google Finance checkmark/plus watchlist buttons completely using recursive Shadow DOM traversal and coordinate bounds detection.
- **Popular Ticker Lookup**: Browse and add top Stocks, Crypto, and ETFs from a curated lookup screen.
- **Elegant Ticker Entry**: Clean, modern prompt for adding widgets with one-tap clickable suggestions.
- **Clean Finance UI Cleanup:** Refined logic to hide intrusive "Overview", "Financials", sidebars, and AI Insights sections on Google Finance. Includes auto-interaction simulation to dismiss persistent overlays on startup.
- **Dynamic Scroll Correction**: Smart layout stabilization that prevents X-axis labels from being cut off during After Hours.
- **Theme-Synced Backgrounds:** Widget backgrounds and drag handles automatically match Google Finance's active Dark Mode (`#131314`) or Light Mode (`#ffffff`) theme.
- **Dedicated Google Sign-In Window:** Right-click any widget or the system tray icon and choose **"Sign in to Google"** to authenticate in a clean, dedicated sign-in window without disrupting your open chart panels. The window closes automatically after sign-in and refreshes all active widgets.
- **Check for Updates**: Easily check for newer versions and download them directly from GitHub via the context menu.
- **In-App Release Notes**: Quick access to version-specific release notes from any widget or the tray icon.
- **Resizable Widgets:** Freely resize any widget by dragging its edges or the bottom-right corner. The internal graph and layout automatically adjust to fit the new size.
- **Keep on Top:** Pin individual widgets to always stay above other windows.

## Requirements
To run the application, you only need:
- Windows 10 or 11
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (Pre-installed on Windows 11 and most Windows 10 systems)

### Windows SmartScreen Warning
Because this application is a community project and is not signed with a commercial developer certificate, Windows may display a **"Windows protected your PC"** warning when you first run it.

To run the app:
1. Click **"More info"**.
2. Click **"Run anyway"**.

---

## Building & Deploying
This project is built using WPF and .NET 10. To package the application into a single, self-contained executable, run the following command in the project directory:

```powershell
dotnet publish FinanceWidget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true
```

The resulting executable will be placed in:
`bin\Release\net10.0-windows\win-x64\publish\FinanceWidget.exe`

### Contributing & Verification
Contributors must follow [DEVELOPER_WORKFLOW.md](DEVELOPER_WORKFLOW.md) and install the **.NET 10 SDK** plus **Node.js 20+** (for running the zero-dependency repository guardrails). Before opening a pull request, verify everything passes locally:

```powershell
node tests/validate-guardrails.js --self-test
node tests/validate-guardrails.js
dotnet build FinanceWidget.csproj -c Release -warnaserror
```

## Preview
<p align="center">
  <img src="assets/screenshot_v1_0.png" alt="Finance Widget Screenshot" width="600"/>
</p>

## Usage
1. Launch `FinanceWidget.exe`.
2. Find the icon in your System Tray (bottom right of your screen, near the clock).
3. **Add Additional Widgets:** Right-click the tray icon and select **"Add New Widget"**. An elegant prompt will appear asking for the ticker symbol you want to track.

### Finding Ticker Symbols via Browser URL
To track a specific stock, index, ETF, or cryptocurrency, you must enter its symbol in the Google Finance format (`TICKER:EXCHANGE`). You can easily find the exact symbol using the browser address bar:
1. Search for your desired asset on the [Google Finance Website](https://www.google.com/finance/).
2. Check the browser address bar URL.
3. The symbol is the final segment of the URL path. For example, if the URL is `https://www.google.com/finance/quote/NVDA:NASDAQ`, the correct ticker symbol to copy and enter is **`NVDA:NASDAQ`**.

**Common Examples:**
- `AAPL:NASDAQ` (Apple)
- `JEPQ:NASDAQ` (JPMorgan Nasdaq Equity Premium Income ETF)
- `.INX:INDEXSP` (S&P 500 Index)
- `ETH-USD` (Ethereum to USD)

### Managing Widgets
1. **Move & Organize:** Drag any widget by its top gray drag-handle to reposition it on your screen. Resize from the edges or bottom-right corner to change the widget's dimensions.
2. **Keep on Top:** Right-click any widget and toggle **"Keep on Top"** to pin it above other windows.
3. **Sign in to Google:** Right-click any widget or the system tray icon and select **"Sign in to Google"** to authenticate in a dedicated sign-in window. Once sign-in completes, the window closes automatically and all open widgets refresh with your session.
4. **Exit:** Right-click the system tray icon and select **"Exit All"** to close everything.

## About & License
Built by **Tony Trinh** — discover more apps at **[Trinhism Apps](https://trinhism.com/app/)** or explore releases on **[GitHub](https://github.com/Genghis1227/FinanceWidget)**.

Released under the **[MIT License](LICENSE)**.
