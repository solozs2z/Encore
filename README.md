# Encore

A free optimizer for Windows 11, made by [solozs2z](https://github.com/solozs2z).

**[See the website](https://solozs2z.github.io/Encore/)** or **[download the newest version](https://github.com/solozs2z/Encore/releases/latest)**.

![The home page, with a score and a button that fixes everything](docs/home.png)

Encore has more than 1,000 tools for games and everyday use. Each one says if it's safe and how much it can help, and every switch can be undone.

## What it does

- **Home** scores your PC, shows how busy it is, and turns on everything it recommends with one click
- **Optimizer** reads your processor, graphics card and memory, picks the changes that matter for them, and measures your FPS before and after
- **Tools** has searchable switches and buttons for FPS, graphics cards, input, ping, power, background work, services, scheduled tasks, updates, the taskbar, File Explorer, the right-click menu, notifications, browsers, privacy, clean-up, tests and repairs. Two short lists pick the best ones for games and for everyday use
- **Games** holds back the apps you choose while you play, and has switches for NVIDIA cards
- **Apps** shows what every app takes from your processor, graphics card and memory, and lets you close it or hold it back
- **Startup** and **Clean up** turn off apps that start with Windows and remove old temporary files
- **Share** turns your switches into a code. Your friends paste it, see every switch in it, and turn on the ones they want
- **Guides** cover NVIDIA, AMD and Intel settings that no app can change for you
- **Six themes**, including Winter, with your own accent color, animations and click sounds

![The tools page, with a label for safety and boost on every switch](docs/tools.png)

## What to expect

Most tools make Windows quieter, tidier or more private. Only a few raise your FPS, and Encore marks those with a low, medium or high boost. There are no fake tweaks, and nothing that turns off Windows security.

Tools marked **Not safe** are real, but they can break something you use. Read the line below the name first.

## How undo works

Before Encore changes something, it writes down the old value. Undo puts it back, unless you changed the setting yourself in the meantime. Removing apps, cleaning files and repairs can't be undone, and Encore asks before it removes an app.

Encore never injects into a game, reads its memory or edits its files.

## Install

You need 64-bit Windows 11.

1. Download the newest zip from [Releases](https://github.com/solozs2z/Encore/releases).
2. Unpack it into a folder that you want to keep, and open `Encore.exe`.

Encore isn't signed, so Windows may ask if you trust it. Only download it from this page.

Encore lives in the system tray. Right-click its icon to quit. It can start with Windows and appear in the Start menu, both off until you turn them on in Settings.

Some switches change Windows for every account. Windows asks for permission once when you use them.

### Build it yourself

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer, then double-click `start.cmd`. It closes a running Encore, builds it and opens it.

## Sharing codes

A code only holds which switches are on. It has nothing about you, your PC, your games or your apps, and it can't bring in anything that isn't already part of Encore.

When you paste one, nothing changes until you press the button. Switches marked **Not safe** stay off unless you turn them on yourself, and you can undo everything.

## Privacy

Encore has no account, ads or analytics. Settings stay in `%LOCALAPPDATA%\Encore`. It only goes online when you run a tool that needs it, such as a ping test or the Fortnite server status.

If the Discord app is open, Encore tells it which game you play and how many optimizations are on, so your profile can show it. This is on when you install Encore. In Settings you can hide the game's name or turn it all off.

## Credits

[Archivo](https://github.com/Omnibus-Type/Archivo) (OFL), [Phosphor Icons](https://phosphoricons.com) (MIT), [Vortice](https://github.com/amerkoleci/Vortice.Windows) (MIT) and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) (MIT).

The full texts are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Encore isn't made or endorsed by Microsoft, NVIDIA, AMD, Intel, Discord or any game studio.

## License

Copyright © 2026 solozs2z. Encore is under the [PolyForm Strict License 1.0.0](LICENSE.md).

You can use Encore for free for anything that isn't commercial, and read its code. You can't share your own copies, change it, build something new from it, or sell it. To do any of that, ask first.
