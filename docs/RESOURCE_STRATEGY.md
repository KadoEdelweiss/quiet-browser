# Resource Strategy

Quiet Browser is not a new rendering engine. It is a Windows browser shell built around WebView2, with resource control handled at the application level.

## Current Controls

- Hard tab limit
- Inactive tab suspension by disposing the WebView2 control
- Manual Trim command to unload background tabs
- Optional image blocking
- Default media blocking
- Optional JavaScript disabling
- WebView2 profile cleanup on exit
- Memory readout for the app and WebView2 processes

## Why WebView2

Building a full web engine from scratch would require years of work: HTML parsing, CSS layout, JavaScript, media, security, sandboxing, accessibility, storage, networking, and standards compatibility.

WebView2 keeps modern web compatibility while allowing this project to focus on the part that matters here: reducing background cost and giving users control.

## Known Limits

- WebView2 is still Chromium-based and uses multiple processes.
- Memory numbers include WebView2 processes visible to Windows, not a perfect per-tab accounting model.
- Disposing a tab frees resources but loses volatile page state.

## Next Optimization Ideas

- Per-domain rules for images, scripts, and media
- Session restore for suspended tabs
- Better process attribution for WebView2 child processes
- Configurable low-memory mode presets
- Network request counters per tab
