# WinBook Game Hub

WinBook is a Windows 11 game-library shell. It presents a controller-friendly game hub where you can select games and launch them.

## Features
- Import one or multiple Windows game `.exe` files using the Import EXE button.
- Imported game paths are saved in `%AppData%\\WinBook\\imported-games.json` and remain in the library between launches.
- Scan Start Menu shortcuts for installed launchers and games.
- Select a game and press Enter or controller A to launch it.
- Xbox controller navigation, wallpaper/accent customization, and optional sign-in startup.
- Self-contained Windows x64 executable built by GitHub Actions.

## Importing games
Choose **Import EXE**, select one or more game executable files, and WinBook adds them to the library. The executable remains in its original folder; WinBook stores its path rather than copying the game. If you move or uninstall a game, import its EXE again from the new location.

## Safe behavior
WinBook runs as a normal application over Windows 11. It does not disable or replace Windows Explorer. Close WinBook to return to the regular Windows desktop.

## Build
GitHub Actions publishes `WinBook.exe` as the `WinBook-win-x64` artifact.
