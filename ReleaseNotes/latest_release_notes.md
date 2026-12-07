# Finance Widget v1.1.1 - Release Notes

## What's New
Finance Widget v1.1.1 is a security and performance maintenance release that hardens WebView2 navigation, eliminates continuous background DOM polling, and improves memory/resource hygiene across widgets.

### 🔒 Security Improvements
- **Strict URL & WebView2 Hardening**: Enforced exact HTTPS `www.google.com/finance` navigation checks, blocked unexpected popups and third-party navigations inside widgets, and disabled unused WebView2 features (DevTools, host objects, web messages, widget autofill).
- **Ticker & External Link Validation**: Added strict ticker symbol validation/URL encoding and restricted external `Process.Start` links to approved HTTPS hosts (`github.com`, `trinhism.com`).
- **Pinned GitHub Actions**: Pinned all CI and release workflow actions to immutable commit SHAs.

### ⚡ Performance & Stability
- **Debounced `MutationObserver` Cleanup**: Replaced constant 300ms full-DOM polling with a debounced `MutationObserver` and batched layout reads/writes to eliminate idle CPU usage and layout thrashing.
- **Shared WebView2 Environment & Proper Disposal**: Shared a single WebView2 environment in `%LOCALAPPDATA%\FinanceWidget\WebView2` (works from read-only install folders) and properly disposed WebView2 instances when closing widgets.
- **Resource & Crash Safety**: Switched update checks to a shared `HttpClient` with a 10s timeout, disposed `JsonDocument` instances, froze static WPF brushes, added crash-safe atomic writes for `appsettings.json`, and guarded async lifecycle handlers.

---
*For the full history of changes, see the [Archive](Archive/) folder.*
