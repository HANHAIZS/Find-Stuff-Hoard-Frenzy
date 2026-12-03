# Find Stuff: Hoard Frenzy

Unity 2D portrait hidden-object game for iOS.

## Open the project

1. Install Unity **2022.3.62f3c1** through Unity Hub.
2. Add this repository's root folder as a Unity project.
3. Allow Package Manager to restore the dependencies pinned in `Packages/manifest.json` and `Packages/packages-lock.json`.
4. Open `Assets/Scenes/Startup.unity` and enter Play Mode.

The player scene flow is `Startup` → `MainMenu` → shared `Gameplay`. Project-owned gameplay uses QFramework with Game Foundation packages.

## Project contents

- `Assets`: game code, scenes, prefabs, Sprites, tests and authenticated level data.
- `Packages`: pinned dependencies and the local package archives required by the manifest.
- `ProjectSettings`: Unity project and platform settings.
- `Docs`: architecture, feature specifications and local verification evidence.
- `Scripts`: project validation utilities.

The current playable catalog contains levels **1–11**. The hobby-room level is level **4**. Level 12 content is retained but hidden from the playable catalog. Runtime level definitions use the project's authenticated encrypted `.bytes` format; authoring JSON is retained separately as design source.

## Validation

```sh
python3 Scripts/validate_game_foundation_project.py --project .
```

Run the relevant EditMode and PlayMode tests from Unity Test Runner. Physical iOS build/signing and device tests require the appropriate local Apple development setup.

Unity caches, build outputs, user save files, signing private keys and local credentials are not included. Player progress and wallet data are stored outside the project directory.
