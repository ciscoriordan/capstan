# Microsoft Store listing (copy into Partner Center)

## Product name
Capstan

## Short description (Store shows this on the product page header; max 1,000 chars, keep it short)
Turn Caps Lock into a one-tap keyboard layout switcher, and hold any letter to type accents like on a Mac.

## Description
Capstan makes typing in more than one language painless.

Press Caps Lock to switch keyboard layouts instantly. Toggle between your two favorite layouts, or cycle through every layout you have installed. A small overlay shows which layout you're on.

Hold down a letter to pick an accented version, the way it works on a Mac and on phones. Hold "e" and choose é, è, ê or ë with a number key, the arrow keys, or your mouse. Hold Shift for capitals. It works for vowels, many consonants, punctuation, currency symbols, and common Greek and Cyrillic letters.

Only want accents? Turn Caps Lock switching off and Capstan leaves Caps Lock alone. Capstan sits quietly in the system tray and can start with Windows.

Private by design: Capstan never records what you type. It has no network access, no analytics and no ads. Everything stays on your PC.

Note: with layout switching on, Caps Lock switches layouts instead of turning on capital letters. Press Shift+Caps Lock when you really want Caps Lock.

## Product features (one per line, max 20)
Press Caps Lock to switch keyboard layouts
Toggle between two favorite layouts or cycle through all of them in your own order
On-screen overlay shows the current layout
Hold a letter to choose accented characters
Pick accents with number keys, arrow keys or the mouse
Hold Shift for uppercase accents
Quick access to currency symbols ($ € £ ¥ ₹ ₿ and more)
Greek and Cyrillic accented letters
Skips the accent picker in games
Runs quietly in the system tray
Accents-only mode leaves Caps Lock alone
Optional start with Windows
No telemetry, no ads, no network access

## Search terms (max 7)
keyboard layout switcher
caps lock
accents
language switcher
diacritics
input language
special characters

## Category
Productivity (subcategory: none) — or Utilities & tools

## Privacy policy URL
https://github.com/ciscoriordan/capstan/blob/main/PRIVACY.md

## Support contact
https://github.com/ciscoriordan/capstan/issues

## Copyright and trademark info
© 2026 Francisco Riordan

## Restricted capability justification (runFullTrust)
Capstan is a classic Win32 desktop application (.NET 8 WPF) packaged as MSIX. It needs full trust to run as a desktop app and to install a low-level keyboard hook (SetWindowsHookEx WH_KEYBOARD_LL) so Caps Lock can switch the input language and so holding a letter can offer accented characters. Keystrokes are processed in memory only; nothing is logged, stored or transmitted, and the app makes no network connections. Privacy policy: https://github.com/ciscoriordan/capstan/blob/main/PRIVACY.md

## Notes for certification (Submission options > Notes for certification)
Capstan runs in the system tray. To test: install at least two keyboard layouts in Settings > Time & language > Language & region, launch Capstan, then press Caps Lock to switch layouts (an overlay shows the new layout). To test accents, open Notepad and hold down the "e" key; a picker appears, press 1 to insert "è". Right-click the tray icon and choose Exit to quit.

## Screenshots (need at least 1, up to 10; 1366x768 or larger, PNG)
Take these on Windows at 100% or 150% scaling:
1. The main window showing the two-favorites setup
2. The accent picker open over Notepad while holding "e"
3. The layout overlay in the corner after pressing Caps Lock
4. The "cycle all layouts" mode in the main window
