# WindowBook Shell

WindowBook is a Windows 11 customization tool with its own full-screen desktop shell running as a normal Windows application.

## What it does
- Provides a WindowBook desktop surface and taskbar over Windows 11.
- Includes a Start-style app panel that discovers and launches installed Start Menu shortcuts.
- Includes wallpaper and accent customization.
- Supports keyboard and Xbox XInput controller navigation.
- Can optionally start when the current Windows user signs in.

## Safe shell behavior
WindowBook does not overwrite the Windows Explorer shell registry setting or disable Explorer. It runs as a normal user application on top of Windows, and closing it returns to the standard Windows desktop. The optional sign-in setting writes only the current user's Run startup entry and can be switched off from Personalization.

## Build
GitHub Actions builds a self-contained Windows x64 single-file executable on pushes to main and on manual dispatch. Download the WindowBookConsole-win-x64 artifact from the Actions run.

## Current limitations
- App discovery currently uses Start Menu .lnk shortcuts; Microsoft Store/UWP and game platform libraries are not yet integrated.
- Wallpaper choices are built-in gradients, not arbitrary image files yet.
- This is the first shell layer; deeper Explorer integration and richer desktop customization are future work.
