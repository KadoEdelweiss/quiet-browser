# Quiet Browser

Quiet Browser is a minimal Windows browser focused on resource control and a clean Chrome-like workflow.

It uses Microsoft WebView2 for modern web compatibility, then adds a small shell around it: strict tab limits, inactive tab suspension, request blocking, memory visibility, and a settings panel. The goal is not to clone Chrome. The goal is to keep browsing deliberate and cheaper when many tabs would normally sit in the background.

## Features

- WebView2-based browsing
- Russian UI
- Chrome-like tab bar and omnibox layout
- Configurable maximum tab count
- Automatic suspension of inactive tabs
- Manual Trim command for unloading background tabs
- Default media blocking
- Optional image blocking
- Optional JavaScript disabling
- Local settings file
- App and WebView2 memory readout
- Clear browsing data on exit option
- Keyboard shortcuts for common actions

## UI

The interface is intentionally compact:

- tabs are placed on the top row
- the address/search bar works like an omnibox
- background tabs can be sent to sleep
- the status bar shows active/sleeping tabs and memory usage
- settings are grouped around performance and content controls

## Shortcuts

- `Ctrl+L` - focus address bar
- `Ctrl+T` - new tab
- `Ctrl+W` - close current tab
- `Ctrl+R` - reload current tab
- `Ctrl+Shift+T` - trim background tabs

## Run

```powershell
dotnet restore QuietBrowser.slnx
dotnet run --project QuietBrowser.App
```

## Test

```powershell
dotnet test QuietBrowser.slnx
```

## Design

Quiet Browser is intentionally conservative:

- WebView2 is used instead of a custom engine because a secure standards-compatible browser engine is a very large project.
- Background tabs can be suspended by destroying their WebView2 control and recreating it when selected.
- Heavy content can be blocked at the request layer.
- Settings are small, explicit, and local.

See [docs/RESOURCE_STRATEGY.md](docs/RESOURCE_STRATEGY.md).

## Roadmap

- Per-site resource rules
- Session restore for suspended tabs
- Compact keyboard-driven command palette
- Better process attribution for WebView2 memory
- Export/import settings
