# Finance Widget v1.1.0 - Release Notes

## What's New
Finance Widget v1.1.0 adapts to Google Finance's unified standard interface, fixes dark-theme rendering, and introduces a dedicated Google Sign-In window that keeps your chart widgets untouched.

### ✨ Features
- **Dedicated Google Sign-In Window**: Clicking **"Sign in to Google"** from any widget or the system tray now opens a clean, dedicated, theme-aware sign-in window (`AccountChooser`) instead of hijacking an active chart widget. Once sign-in completes, the window closes automatically and refreshes all open widgets.
- **System Tray Sign-In**: Added **"Sign in to Google"** directly to the system tray context menu.

### 🛠️ Improvements
- **Unified Standard Google Finance UI**: Removed the legacy Classic/Beta site toggle and outdated Classic cleanup script now that the modern Google Finance layout is standard at `/finance/quote/`.
- **Automatic Dark & Light Theme Sync**: Detects Google Finance's active theme and Windows theme preferences so widget backgrounds and drag handles seamlessly match Dark Mode (`#131314`) or Light Mode (`#ffffff`) without white-on-white text rendering glitches.

---

# Finance Widget v1.0.0 - Release Notes

## What's New
Welcome to Finance Widget v1.0! This major milestone release introduces visual controls to refresh content, a global toggle to hide window title bars/borders for a clean stock-only appearance, and robust cleanup of Google's watchlist overlay buttons.

### ✨ Features
- **Widget Refresh Controls**: Added a visual refresh button (circular reload arrow) at the top-right of the drag handle on each widget. Added a hover highlight and pressed state visual feedback.
- **Tray Menu "Refresh All"**: Added a global "Refresh All" action to the system tray context menu to reload all open widgets simultaneously.
- **Borders & Drag Handle Toggling**: Added a checkable "Hide Title Bars" option in the system tray menu. Toggling this collapses the top gray drag handle on all widgets.
- **Clean Graph-Only Look**: When title bars are hidden, the widget becomes a completely clean, borderless graph. The WindowChrome's `CaptionHeight` is set to 0 dynamically so that the entire top area of the WebView chart is fully interactive.
- **State Persistence**: The "Hide Title Bars" setting is saved and restored automatically across restarts.

### 🛠️ Improvements
- **Robust Watchlist Button Hiding**: Hidden the Google Finance checkmark/plus watchlist buttons ("Add to list", "Remove from list", "Follow", "Following") completely. Using a recursive Shadow DOM traversal and a coordinate bounding box check, this works reliably across different user accounts, languages, and layout states.
- **Prevention of Accidental Dragging**: Prevents the widget from being dragged when you click on the refresh button on the drag handle.
