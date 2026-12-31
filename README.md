# ChatPlex SDK for Beat Saber

Beat Saber host plugin for the ChatPlex SDK. It embeds the
game-agnostic `CP_SDK` and adds a Beat Saber specific layer
(`CP_SDK_BS`) on top of it, so mods can use both shared utilities
(chat, UI, networking, …) and game helpers (level/scene events,
online beatmap lookup, HMUI view controllers).

- Repository: <https://github.com/hardcpp/ChatPlexSDK-BS>
- License: MIT (see [LICENSE](LICENSE))
- Currently targets Beat Saber 1.47.0 (see
  [Directory.Build.props](Directory.Build.props))

## Layout

```text
ChatPlexSDK-BS/
├── Plugin.cs        # IPA host plugin: configures CP_SDK, applies Harmony patches, drives the lifecycle
├── CP_SDK/          # submodule: game-agnostic SDK (hardcpp/ChatPlexSDK)
└── CP_SDK_BS/       # Beat Saber specific layer
    ├── Game/        # level, scene, scoring and online-map helpers
    └── UI/          # HMUI bridges and Beat Saber UI overrides
```

`CP_SDK` is a nested submodule. Update it with
`git submodule update --init --recursive` and bump its pointer in a
separate commit from changes to this repository.

## Host plugin

`Plugin.cs` is a BSIPA plugin (`[Plugin(RuntimeOptions.SingleStartInit)]`):

| Hook        | What it does                                                                                                                                                                                                                                                                                   |
|-------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `[Init]`    | Configures `CP_SDK.ChatPlexSDK` with an `IPALogger`, `"BeatSaber"` and the BuiltIn render pipeline, calls `OnAssemblyLoaded()`, and patches the CP_SDK UI for HMUI (image/text components, no-glow material, UI layer, `VRGraphicRaycaster`, screen radii, Beat Saber floating-panel factory). |
| `[OnStart]` | Calls `OnUnityReady()`, applies Harmony patches (`PatchAll`), initialises `CP_SDK_BS.Game.BeatMapsClient` and `Game.Logic`, then `ChatPlexSDK.InitModules()`. If any module is `Integrated`, registers the **BeatSaber+** menu button.                                                         |
| `[OnExit]`  | `StopModules()`, `OnUnityExit()`, `OnAssemblyExit()`, then unpatches Harmony.                                                                                                                                                                                                                  |

It also answers two built-in chat commands: `!bsplusversion` and
`!bsprofile` (ScoreSaber / BeatLeader profile links when those
plugins are present).

Dependencies (from `Directory.Build.props`): BSIPA `^4.3.0`,
BeatSaberMarkupLanguage `^1.14.4`, and SongCore `^3.17.0`. It
conflicts with `BeatSaberPlusCORE`. Building requires a local Beat
Saber install (`BeatSaberDir` in `ChatPlexSDK_BS.csproj.user`), from
which the game assemblies under `Beat Saber_Data/Managed` and
`Plugins` are referenced; the project targets `net472`.

## Modules

Modules are declared exactly as in the generic SDK: derive from
`CP_SDK.ModuleBase<T>` and `ChatPlexSDK.InitModules()` discovers them
by scanning loaded assemblies. See
[CP_SDK/README.md](CP_SDK/README.md) for the full module contract
(`Integrated` vs `External`, activation types, settings view
controllers). A module can subscribe to Beat Saber events through
`CP_SDK_BS.Game.Logic`, e.g.:

```csharp
CP_SDK_BS.Game.Logic.OnLevelStarted += OnLevelStarted;
```

## Components

### `CP_SDK` (submodule)

The game-agnostic SDK: `Animation`, `Chat`, `Config`, `Extensions`,
`Logging`, `Misc`, `Network`, `OBS`, `Pool`, `Security`, `UI`,
`Unity`, `VoiceAttack`, `XRInput`, and `XUI`. Documented in
[CP_SDK/README.md](CP_SDK/README.md).

### `CP_SDK_BS.Game`

| Type                                   | Contents                                                                                                                                                                       |
|----------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Logic`                                | Scene lifecycle: `OnSceneChange`, `OnMenuSceneLoaded`, `OnLevelStarted(LevelData)`, `OnLevelEnded(LevelCompletionData)`, plus the current `LevelData` / `LevelCompletionData`. |
| `Levels`                               | Level-ID ↔ hash conversion, difficulty/characteristic helpers, cover loading, `StartBeatmapLevel`, accuracy and per-difficulty score lookups.                                  |
| `LevelData` / `LevelCompletionData`    | Current-level and completion snapshots, including Noodle / Chroma / replay detection.                                                                                          |
| `LevelSelection`                       | `FilterToSpecificSong` to restrict level selection to one song.                                                                                                                |
| `BeatMapsClient` + `BeatMaps/*`        | Online beatmap search/details by key or hash, on-disk cache and covers, and `DownloadSong`. Models: `MapDetail`, `MapVersion`, `MapDifficulty`, `MapStats`, …                  |
| `Scoring`                              | ScoreSaber / BeatLeader presence and replay detection, BeatLeader submission warm-up.                                                                                          |
| `UserPlatform` / `PlayerAvatarPicture` | Current user ID/name and avatar-picture loading.                                                                                                                               |
| `BeatSaberCinema` / `BetterSongSearch` | Optional integrations guarded by `IsPresent` (`SetSelectedLevel`, `Manager_ShowFlow`, …).                                                                                      |
| `Patches/*`                            | Harmony patches for standard, multiplayer, and mission level scene transitions.                                                                                                |

### `CP_SDK_BS.UI`

| Type                                                                                                 | Contents                                                                                        |
|------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------|
| `ViewController<T>` / `IHMUIViewController` / `HMUIViewFlowCoordinator<T>`                           | HMUI view-controller and flow-coordinator bases bridging `CP_SDK.UI.IViewController` to `HMUI`. |
| `CP_SDK_UI_IViewControllerBridge`                                                                    | Adapter exposing an HMUI view controller as a `CP_SDK.UI.IViewController`.                      |
| `HMUIUIUtils` / `GameFont`                                                                           | Access to the game's `HMUI.ScreenSystem` and the main game font (`Teko-Medium SDF`).            |
| `HMUITextSegmentedControl` / `HMUIIconSegmentedControl`                                              | Factories for HMUI segmented controls.                                                          |
| `DefaultFactoriesOverrides.BS_FloatingPanelFactory` + `DefaultComponentsOverrides.BS_CFloatingPanel` | Beat Saber floating panel (draggable via the laser pointer) used by `CP_SDK.UI`.                |
| `Data.SongListItem` / `SongListCell` / `SongListController`                                          | Song-list rows with cover and preview-audio loading.                                            |
| `LevelDetail`                                                                                        | Song detail widget.                                                                             |
| `Patches.PVRPointer`                                                                                 | `OnActivated` event for the VR pointer.                                                         |
