# Capstan Privacy Policy

_Last updated: December 14, 2026_

Capstan is a Windows utility that switches keyboard layouts with Caps Lock and offers accented characters when you hold down a letter. This policy explains what it does with your data. The short version: **nothing leaves your computer, and your typing is never recorded.**

## What Capstan does with your keystrokes

To work, Capstan watches key presses system-wide using a standard Windows keyboard hook. It looks at each key only long enough to decide whether to act on it (Caps Lock, a held-down letter, or a key used inside the accent picker) and then lets it go. Keystrokes are never stored, logged, saved to disk, or sent anywhere.

Capstan also watches mouse clicks, only while the accent picker is open, to close the picker when you click elsewhere.

To decide whether to show the accent picker, Capstan checks the name of the app in the foreground (for example, to avoid popping up inside games). That name is used in memory at that moment and is not stored.

## What is stored on your computer

- **Settings** (your chosen layouts and on/off options), in the Windows registry under your user account.
- **A diagnostic log** (`%LOCALAPPDATA%\Capstan\capstan.log`) with app events such as start-up, shut-down and errors. It never contains anything you type. It is capped at 1 MB, and you can delete it at any time.

Uninstalling Capstan from the Microsoft Store removes both.

## What is sent over the internet

Nothing. Capstan has no network code, no analytics, no telemetry, no ads and no accounts. It does not share data with anyone.

If you bought Capstan from the Microsoft Store, Microsoft handles the purchase under [Microsoft's privacy statement](https://privacy.microsoft.com/privacystatement). Capstan's developer does not receive your payment details.

## Children

Capstan collects no personal information from anyone, including children.

## Changes

If this policy changes, the new version will be posted at this address with a new date.

## Contact

Questions: open an issue at https://github.com/ciscoriordan/capstan/issues.
