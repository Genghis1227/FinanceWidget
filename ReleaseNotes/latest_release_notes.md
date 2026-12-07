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
*For the full history of changes, see the [Archive](Archive/) folder.*
