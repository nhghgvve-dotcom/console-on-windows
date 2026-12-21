# WindowBook Console

Windows 11 console-style launcher prototype with Xbox XInput controller navigation.

## Build
GitHub Actions builds a self-contained Windows x64 single-file executable on every push to main and on manual dispatch. Download it from the workflow run's Artifacts section.

## Current preview
- Home, Library and Settings views
- Xbox-compatible XInput input: D-pad / left stick, A select, B back, X refresh, Y home
- Keyboard fallback
- Discovers Start Menu shortcuts and launches them

## Scope and safety
This is currently a normal Windows app, not an active Explorer replacement. The custom-shell mode will be implemented separately with an explicit opt-in and tested recovery path. The library currently discovers Start Menu shortcuts; Steam, Epic and Xbox integrations are future work.
