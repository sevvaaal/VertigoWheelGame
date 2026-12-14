# Vertigo Wheel: Game Developer Demo

A wheel of fortune risk game inspired by Critical Strike's card game, made with **Unity 2021.3.45f2 LTS**, C#, DOTween, TextMeshPro and Addressables. Landscape, for Android.

**APK:** [Release v3.0](https://github.com/sevvaaal/VertigoWheelGame/releases/tag/v3.0) · **Video:** [`Media/vertigo_gameplay.mp4`](Media/vertigo_gameplay.mp4) (a v3.0 build on an Android emulator. A script added only for this recording fixes the game clock at 60 fps, saves every frame from inside the game so none is dropped, and plays the taps; the white circle marks each tap. Leave stays off on a normal zone, a bomb and Restart, then Leave and Collect on safe zone 5, and the wallet keeps the rewards)

> **This is the second revision (v3.0).** Every point from both technical reviews is addressed. See [What changed in revision 2](#what-changed-in-revision-2) for the latest review, and [How the review criteria are met](#how-the-review-criteria-are-met) for the first review's tables A to F.

| 20:9 | 16:9 | 4:3 |
|---|---|---|
| ![20:9](Media/screenshot_20x9.png) | ![16:9](Media/screenshot_16x9.png) | ![4:3](Media/screenshot_4x3.png) |

All three are the same moment of one Android run (zone 5, a safe zone), captured at the three ratios. After **Leave**, the collected rewards go into the wallet:

![Collect popup and wallet](Media/screenshot_20x9_collect.png)

## How it plays
- Every zone you spin a wheel with 8 slices: rewards and, on normal zones, exactly one **bomb**.
- A reward is added to the run's rewards panel and you move to the next zone. Rewards get better as the run goes on: **better wheels** unlock at later zones (see [Reward progression](#reward-progression)), and amounts grow +10% per zone.
- **Every 5th zone** is a **safe zone**: a silver wheel without a bomb. **Every 30th zone** is a **super zone**: a golden wheel without a bomb and with special rewards.
- **Bomb:** everything collected in this run is lost. **Restart** starts again from zone 1.
- **Leave:** on a **safe or super zone**, while the wheel is still, walk away with this run's rewards. On normal zones the Leave button stays disabled. The rewards go into the **wallet**, which is kept across runs while the app is open. The wallet panel lists currencies (Gold, Cash); collected items are kept in the wallet too, separately.

## How to run
- **Editor:** open `Assets/_Project/Scenes/GameScene` and press Play. Designed for landscape 1920x1080, scales to any landscape ratio.
- **Android:** install the APK from the Release (ARM64, Android 7.1+).
- **Tests:** Window > General > Test Runner, then **EditMode > Run All** and **PlayMode > Run All**.

## What changed in revision 2
The second review asked for ten changes and a smoother spin. Each row says what changed and what keeps it from coming back.

| # | Request | What changed | Kept by |
|---|---|---|---|
| 1 | Leave only on safe and super zones, while the wheel is still | Each zone type asset has an **Allows Leave** flag (`ZoneTypeSO.AllowsLeave`, on for `SafeZone` and `SuperZone`). `GameController` hands the zone type to `GameStateMachine.SetZone` on every zone change, and `(Idle, Leave)` only fires when the flag is on. The Leave button follows `GameStateChangedEvent.CanLeave`. | `GameStateMachineTests`, `ZoneConfigAssetTests` |
| 2 | Rewrite the test that allowed Leave on a normal zone; update the README | `Leave_OnNormalZone_IsBlocked` replaces it. Leave is also tested on a safe zone, on a super zone and on every zone up to the first super zone; the tests that left on zone 2 now leave on a safe zone. The rules, the state diagram and the interpretations below follow the new rule. | `GameFlowTests` |
| 3 | `GameStateMachine` behind an interface, injected | `IGameStateMachine`, which `GameController` receives through `Construct` like its other dependencies. | `GameControllerTests` (a fake state machine decides, the controller follows) |
| 4 | `SpinResultPresenter` depends on view interfaces | `IWheelView`, `IRewardListView` and `IRewardFlyEffect` return coroutines rather than DOTween tweens. The presenter has no Inspector fields; `GameBootstrapper` passes them in through `Construct`. | `SpinResultPresenterTests` (with fakes) |
| 5 | Currency and item behaviour in reward type data, no ternary in `Wallet` | `RewardCategorySO` assets (`Currency`, `Item`) replace the `RewardKind` enum. The wallet keeps amounts per category, and `WalletView` lists the category set in its Inspector. A reward type without a category stops the game at startup. | `WalletTests`, `ZoneDataValidationTests`, `ZoneConfigAssetTests` |
| 6 | Use `TrySpend` or remove it | Removed with its tests: nothing in the game spends currency. | |
| 7 | Popup buttons as `ButtonView` | Restart and Play Again are `RestartButtonView`s: they publish `RestartRequestedEvent` and are on only when `CanRestart`. `BombPopup` and `CollectPopup` no longer touch buttons, and `UIChildFinder` is gone. `ButtonView.Awake` is the only `AddListener` in the game. | `ButtonViewTests` (Restart, Spin and Leave) |
| 8 | Unity 2021.3.45f2 LTS | The project runs on 2021.3.45f2, as this review asked. (The original brief names Unity 6000.3.23f1, which v1.0 and v2.0 used.) Scenes, prefabs, GUIDs and settings carried over. TextMesh Pro's wrapping and kerning settings were moved to the fields 2021 reads, and the scene and prefabs were saved again in 2021 format. | All tests run on 2021.3.45f2 |
| 9 | Load the icons with Addressables | The reward icons are their own atlas in the `RewardIcons` group, loaded by `AddressableIconProvider` before the game starts (see **Addressables** under [E. Code standards](#e-code-standards)). | `AddressableIconProviderTests`, `RewardIconAssetTests` |
| 10 | Comments only explain why; no references to the review; no single-letter loop variables | Comments that restated the code or pointed at the review are removed. Loop indices are named after what they count (`sliceIndex`, `rewardIndex`, `tierIndex`, `cellIndex`…). | |
| | The spin looked jumpy | Three causes. Android ran at 30 fps because no frame rate was set, and the old `OutCubic` spin started at about 2,000°/s, more than a slice per frame. The game now asks for 60 fps, and the spin has a short wind-up, the spin itself on an `AnimationCurve` measured from where the wheel is, and a settle onto the slice. Its peak speed is capped at 650°/s (see **Spin result** under [C. Architecture](#c-architecture)). And the three wheel sprites were cut about 7 px below the middle of the wheel art, so the wheel turned around a point off its centre: it wobbled, the shading in its middle swung round, and the icons sat low in their holes. The sprites are now cut around the centre of their holes. | `SpinMotionTests`, `WheelSpriteTests` |

Found and fixed along the way:
- Moving the icons out of `UIAtlas` repacked it, and in the build its tight sprite meshes let neighbouring sprites show in transparent corners around the wheel. Every UI sprite now uses a Full Rect mesh (`UISpriteImportTests`).
- The move to 2021 lost the Android **Resizable Window** setting, because Unity 2021 stores it under another name, so Android letterboxed the game in split screen and when the display size changed. It is on again, and `AndroidPlayerSettingsTests` now checks it along with the orientation, IL2CPP and ARM64, and the graphics API order.
- After the splash screen, the views showed for a moment before the icons had loaded (empty slices, a zone bar of zeros). The game screen now stays hidden until the game starts, then fades in.
- With the move to 2021 the Input System went down to 1.14, which logs a `NullReferenceException` whenever the display size changes (split screen, foldables). The fix is in Input System 1.20, which needs Unity 2022.3. The game only needs taps on UI buttons, so it now uses Unity's built-in input with the `StandaloneInputModule`, and the Input System package is removed.
- The buttons start off and turn on with the first game state, so nothing can be pressed while the icons load.
- The move to 2021 also turned **Run In Background** on. Android ignores this setting, so the game was not affected there, but it is off again as in v2.0, and `AndroidPlayerSettingsTests` checks it.
- The wheel's glow turns and breathes all the time, which made Unity re-batch the whole game canvas every frame, even with the wheel still. The glow, the wheel and the win flash now each have their own nested `Canvas`, so moving them only re-batches that small canvas.
- The panels and buttons sit inside `ui_group_safe_area`, which `SafeAreaFitter` keeps out from under a notch or camera hole, on both landscape sides.
- The error screen had Raycast Target and Maskable on, and the zone bar's own image was Maskable although its `RectMask2D` only clips what is under it. All off now, and `UIGraphicRulesTests` checks every graphic.
- A wheel's rewards and bombs must fill exactly the holes of its art (`WheelSO` Hole Count, 8), or the icons would sit between holes (`ZoneDataValidationTests`).
- The APK asked to be installed on the SD card; Install Location is Automatic now (`AndroidPlayerSettingsTests`).

## How the review criteria are met

### A. Gameplay
| Criterion | How it is met |
|---|---|
| **Bomb rule** | Each zone type asset states its required bomb count (`NormalZone` 1, `SafeZone` 0, `SuperZone` 0). A wheel stores its rewards and its bomb positions separately, and a bomb slice is created without a reward (`SliceData.CreateBomb()`), so a bomb can never carry one. The rule is checked in `OnValidate` (errors in the Console while editing), by `GameBootstrapper` at startup (the game does not start with an invalid config), and by tests (`ZoneDataValidationTests`, plus `ZoneConfigAssetTests` on the real `ZoneConfig` asset). |
| **Reward progression** | Each zone type lists **wheel tiers** ("from zone N, use this wheel"). Normal zones move from Bronze Tier 1 to Tier 2 and Tier 3, and safe zones from Silver Tier 1 to Tier 2. Later tiers have better reward *types* (chests, rifles, snipers) and higher base values. The +10% per zone growth comes on top. |
| **Game flow** | `GameStateMachine` (`Idle`, `Spinning`, `ShowingResult`, `Busted`, `Collected`) with a transition table. Leave has one guard on top of the table: the current zone type must allow it (`ZoneTypeSO.AllowsLeave`, on for `SafeZone` and `SuperZone` only). Buttons set their interactable state and fade from `GameStateChangedEvent`; popups open and close from the state. No button relies on a popup's background to block it. |

### B. UI rules
| Criterion | How it is met |
|---|---|
| **`_value` suffix** | Everything whose sprite or text changes at runtime ends in `_value`: `ui_image_wheel_value`, `ui_image_wheel_indicator_value`, `ui_image_reward_fly_value`, `ui_text_zone_N_value`, `ui_text_next_safe_zone_value`, `ui_image_slice_icon_value`, `ui_text_reward_amount_value`… |
| **Naming** | Every UI object, containers included, is `ui_<type>_<what>`. Type words: `canvas`, `panel`, `popup` for screen sections; `group` for a plain holder; `layout` for a holder with a Layout Group; `image`, `text`, `button` for leaf elements. Renamed: `ui_canvas_game`, `ui_group_wheel`, `ui_group_reward_fly`, `ui_layout_zone_strip`, `ui_layout_collect_rows`, `ui_group_slice`, `ui_group_reward_row`. |

### C. Architecture
| Criterion | How it is met |
|---|---|
| **Spin result** | `SpinResolver` picks the winning slice from an injected `IRandomSource` (`UnityRandomSource` in the game, a fake in tests). `WheelSpinner` only rotates to the index it is given: a short wind-up, the spin itself on an Inspector `AnimationCurve`, and a small settle onto the slice. The spin always covers its full turns plus the distance to the slice, measured from where the wheel is (`SpinMotion`). Its peak speed is kept under `WheelSpinner.MAX_PEAK_DEGREES_PER_SECOND` (650, under half a slice per frame even at 30 fps), so the slices never strobe; going over it is a warning in the editor and fails `SpinMotionTests`, which reads the real scene. The game asks for 60 fps, because Android otherwise runs at 30. Tested in `SpinResolverTests` and `GameFlowTests`. |
| **State machine** | `GameStateMachine` behind `IGameStateMachine`, as above. `Try…` methods are for player input (a click in the wrong state is ignored); flow methods throw on a wrong state, because that would be a bug. |
| **Zone definitions** | Zone types are `ZoneTypeSO` assets (interval, bomb count, color, wheel tiers) in `ZoneConfig`'s priority list, plus a default type. `ZoneRules`, the zone bar colors and the "next … zone" labels all read that data. There is no enum, if-chain or switch, so **a new zone type is a new asset in the list**. |
| **Dependency direction** | `GameController` has no Inspector fields. It receives `IGameStateMachine`, `ISpinResolver`, `IWheelSpinner`, `ISpinResultPresenter`, `IRunProgress` (which reaches the rules through `IZoneRules`), `IRunInventory` and `IWallet` through `Construct`. `SpinResultPresenter` in turn depends only on `IWheelView`, `IRewardListView` and `IRewardFlyEffect`, which return coroutines rather than DOTween tweens; it is tested with fakes in `SpinResultPresenterTests`. `GameBootstrapper` is the one place that creates and connects everything. |
| **Responsibilities** | Views do no game math: `RunProgress` computes the slice amounts and the zone bar contents (`ZoneBarModel`), and views receive them in `ZoneChangedEvent`. The controller only runs the flow. Result effects live in `SpinResultPresenter`, rules in `ZoneRules`, run state in `RunProgress`, number text in `NumberFormatter`. |
| **Event manager** | `EventBus` with type-safe `Subscribe<T>`, `Unsubscribe<T>` and `Publish<T>` (`T : struct, IGameEvent`). Views and the game flow talk to each other only through it; the controller calls the services it is given directly. Tested in `EventBusTests`. |
| **Wallet** | `Wallet` receives the rewards on Leave, holds any number of currencies, and keeps **currencies and items apart** by each reward type's category: `RewardCategorySO` assets (`Currency`, `Item`) assigned on every `RewardTypeSO`. The wallet has no currency or item logic of its own; `WalletView` lists the one category set in its Inspector. A reward type without a category is an error in the editor and stops the game at startup. It is kept across runs while the app is open (not saved to disk). Nothing in the game spends currency yet, so there is no spending API. Tested in `WalletTests`, `ZoneConfigAssetTests` and `GameFlowTests`. |

### D. Lifecycle and correctness
| Criterion | How it is met |
|---|---|
| **Subscribe / unsubscribe** | Every `Subscribe` (in `Construct`) has an `Unsubscribe` in `OnDestroy`. The only `AddListener` is in `ButtonView.Awake`, with its `RemoveListener` in `OnDestroy`; every button, popup buttons included, is a `ButtonView`. |
| **Tweens** | Every tween, including the infinite glow loops, is stored in a field and killed in `OnDestroy`. |
| **Coroutines** | The result sequence is stored in `_resultCoroutine` and stopped with `StopCoroutine` in `OnDestroy`. Restart is only allowed after the sequence has finished (`Busted` or `Collected`), and it resets the run before the state changes, in the same order as Leave. |
| **Callbacks** | No lambdas anywhere; tween and event callbacks are named methods (e.g. `HandleFlightComplete`). |
| **Null checks** | Unity objects are checked with `if (obj)`. Every component with Inspector references checks them in `OnValidate` (`ReferenceValidator`), so a missing one is an error in the Console that selects the object when clicked. |
| **Inspector bounds** | All 33 serialized numbers have `[Min]` or `[Range]`. Setups that would break the game stop it before it starts: the console names the problem, the game screen stays hidden, and an error screen asks the player to restart. This covers a missing Inspector reference or an empty zone bar (`GameBootstrapper`), a zone interval below 1 (`ZoneRules`, tested), and a wrong bomb count or a missing wheel (config validation). Reward icons that fail to load show the same screen. Half-filled lists in the Inspector are reported in the editor and skipped at runtime. Popups and panels set themselves up in `Construct`, so they also work if saved inactive in the scene. |

### E. Code standards
| Criterion | How it is met |
|---|---|
| **Namespace** | Every file: `Vertigo.Core`, `.Data`, `.Gameplay`, `.Economy`, `.Content`, `.UI`, `.Bootstrap`, `.Tests.EditMode`, `.Tests.PlayMode`. |
| **Naming** | `_camelCase` private fields, `SCREAMING_SNAKE_CASE` constants, `…Coroutine` suffix on coroutines. Renamed serialized fields keep their Inspector values with `[FormerlySerializedAs]`. |
| **Format** | Block-bodied members only, grouped with `#region`. |
| **Comments** | Only where the code cannot say *why*. |
| **Constants** | Magic numbers moved to serialized fields (with bounds) or named constants. |
| **Number format** | `NumberFormatter` is the single place amounts become text: `x19,500` on the wheel, `19,500` in the panels. It uses a fixed culture, so a Turkish phone shows the same (tested). |
| **Pooling** | The wheel reuses its slice objects between zones. Reward rows (rewards panel, collect popup, wallet) come from `RewardRowPool` and flying icons from a pool in `RewardFlyEffect`, both built on Unity's `ObjectPool<T>`. |
| **Addressables** | The 11 reward icons live in their own atlas, `RewardIconsAtlas`, the only entry of the `RewardIcons` Addressables group (Addressables 1.21.21, built with the player). A `RewardTypeSO` holds an `AssetReferenceAtlasedSprite`, not the sprite, so nothing in the scene pulls the icons into the player: they ship once, in the bundle. Before the game starts, `GameBootstrapper` has `AddressableIconProvider` load the icons of every wheel in the `ZoneConfig` in parallel. The game screen stays hidden until then and fades in once the game has started, so no view is ever seen before its first state; if an icon fails to load, the game does not start. The views ask `IIconProvider` for icons, and the handles are released when the scene closes. Wheel art and the bomb icon stay in `UIAtlas`, because the scene and prefabs use them directly. Tested in `AddressableIconProviderTests` (loads every icon through the real settings) and `RewardIconAssetTests` (the atlas is addressable, every reward type points into it, and no build scene or `UIAtlas` holds a second copy). |
| **Sprite meshes** | Every UI sprite imports with a Full Rect mesh. A UI `Image` draws the sprite's whole rectangle, while an atlas packs a tight sprite by its outline, so its neighbours end up in its transparent corners and show on screen; this only shows in a build. Kept by `UISpriteImportTests`. |

### F. Delivery
| Criterion | How it is met |
|---|---|
| **Branch** | Each revision was made on its own branch (`revision`, then `revision-2`) and merged into `main` through a pull request. |
| **Repo cleanup** | TextMesh Pro examples, the unused `InputSystem_Actions` template and the test-only `startZone` field are removed. |
| **Tests** | **121 EditMode + 15 PlayMode tests.** The PlayMode tests run the real `GameController` with the real `ZoneConfig`: spin result, bomb flow, restart, Leave rule (blocked on normal zones, allowed on safe and super zones, checked on every zone up to the first super zone) and wallet. They also click the Spin, Leave and Restart buttons, and `GameSceneTests` plays the real scene, as `GameBootstrapper` wires it, through a bomb and a collect. |
| **Release** | New [Release v3.0](https://github.com/sevvaaal/VertigoWheelGame/releases/tag/v3.0) with the APK; new gameplay video and screenshots at all three ratios. |

## Architecture

```mermaid
flowchart LR
    Input["Spin / Leave / Restart<br/>buttons"] -- "…RequestedEvent" --> Bus(("EventBus"))
    Bus --> GC["GameController<br/>(flow only)"]
    GC --> SM["IGameStateMachine"]
    GC --> SR["ISpinResolver"]
    GC --> WS["IWheelSpinner"]
    GC --> RP["RunProgress"]
    GC --> RI["IRunInventory"]
    GC --> W["IWallet"]
    SM -- "GameStateChangedEvent" --> Bus
    GC -- "ZoneChangedEvent" --> Bus
    Bus --> Views["Views: wheel, zone bar,<br/>buttons, popups, panels"]
```

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Spinning: Spin
    Spinning --> ShowingResult: wheel stops
    ShowingResult --> Idle: reward
    ShowingResult --> Busted: bomb
    Idle --> Collected: Leave (safe or super zone)
    Busted --> Idle: Restart
    Collected --> Idle: Play Again
```

**One spin:** the Spin button publishes `SpinRequestedEvent` → `GameController` asks the state machine (`TryStartSpin`) → `SpinResolver` picks the slice → `WheelSpinner` rotates the wheel to it (DOTween) and publishes `SpinFinishedEvent` → `SpinResultPresenter` plays the effect (flash and flying icon, or the bomb shake) → the reward is added, `RunProgress` advances and the new zone is published.

| Layer | Contents |
|---|---|
| **Bootstrap** | `GameBootstrapper`: the composition root. It validates the config, creates the plain C# objects, hands every dependency in through `Construct`, and starts the game, and shows its screen, once the reward icons have loaded. If the setup is broken or the icons fail to load, it shows an error screen instead. |
| **Core** | `EventBus`, `NumberFormatter`, `ReferenceValidator`. |
| **Data** (ScriptableObjects) | `RewardTypeSO` (addressable icon and `RewardCategorySO`), `WheelSO` (rewards and bomb slots), `ZoneTypeSO` (interval, bomb count, color, wheel tiers), `ZoneConfigSO`. All editable in the Inspector and validated. |
| **Gameplay** (plain C#, except the controller) | `GameStateMachine`, `SpinResolver`, `ZoneRules`, `RunProgress`, `RunInventory`, `GameController`, and the events. |
| **Economy** | `Wallet`. |
| **UI** (MonoBehaviours) | Views that show what they are told and report input: `WheelSpinner`, `WheelView`, `ZoneBarView`, `RewardListView`, `WalletView`, `PopupView` → `BombPopup` / `CollectPopup`, `ButtonView` → `SpinButtonView` / `LeaveButtonView` / `RestartButtonView` (Restart and Play Again), `SpinResultPresenter`, `RewardFlyEffect`. |

### SOLID and patterns
- **Single responsibility:** picking the slice (`SpinResolver`), rotating (`WheelSpinner`), drawing (`WheelView`), rules (`ZoneRules`), run state (`RunProgress`), totals (`RunInventory`, `Wallet`), effects (`SpinResultPresenter`) and flow (`GameController`) are separate classes.
- **Open/closed:** a new zone type, wheel, tier, reward or reward category is a new asset. A new popup or button inherits `PopupView` or `ButtonView`.
- **Dependency inversion:** the controller and the result presenter depend on interfaces and get them handed in, which is what lets the tests swap in fakes.
- **Patterns:** event bus (observer), state machine, composition root, object pool, template method (`PopupView.ShouldShow`, `ButtonView.IsAvailable`).

## Reward progression

| Zone type | Interval | Bombs | Wheel tiers |
|---|---|---|---|
| Normal (default) | every zone | 1 | Bronze Tier 1 (from zone 1) → Tier 2 (from 10) → Tier 3 (from 20) |
| Safe | every 5th | 0 | Silver Tier 1 (from 1) → Tier 2 (from 15) |
| Super | every 30th | 0 | Golden |

| Wheel | Rewards |
|---|---|
| Bronze Tier 1 | Cash 100 / 200, Gold 5 / 10, Grenade, Bronze Chest, Helmet |
| Bronze Tier 2 | Cash 300, Gold 15 / 25, Rifle, SMG, Silver Chest, Grenade x2 |
| Bronze Tier 3 | Cash 600, Gold 40 / 60, Sniper, Gold Chest, Rifle x2, SMG x2 |
| Silver Tier 1 | Cash 1,000, Gold 50 / 100, Silver Chest, Bronze Chest x2, Grenade x2, Helmet, Rifle |
| Silver Tier 2 | Cash 2,500, Gold 150 / 250, Gold Chest, Silver Chest x2, Sniper, SMG, Rifle x2 |
| Golden | Cash 5,000, Gold 500 / 1,000, Super Chest, Gold Chest x1 / x2, Sniper, SMG |

These are base amounts; each zone adds 10% (`ZoneConfig > Reward Growth Per Zone`).

## Project structure
```
Assets/_Project/
├── Addressables/   RewardIcons/ (the 11 reward icons) and RewardIconsAtlas, loaded through Addressables
├── Art/            UI sprites (from the demo content) and UIAtlas (Sprite Atlas V2)
├── Data/           RewardCategories/ (Currency, Item), Rewards/, Wheels/ (6 wheels), ZoneTypes/ (Normal, Safe, Super), ZoneConfig
├── Prefabs/        ui_group_slice, ui_group_reward_row, ui_image_reward_fly_value
│   └── UI/         ui_panel_zone_bar, ui_panel_rewards, ui_panel_wallet, ui_popup_bomb, ui_popup_collect
├── Scenes/         GameScene
├── Scripts/        Vertigo.Runtime assembly
│   ├── Bootstrap/  GameBootstrapper
│   ├── Content/    IIconProvider, AddressableIconProvider
│   ├── Core/       EventBus, NumberFormatter, ReferenceValidator
│   ├── Data/       RewardCategorySO, RewardTypeSO, Reward, SliceData, WheelSO, WheelTier, ZoneTypeSO, ZoneConfigSO
│   ├── Economy/    Wallet
│   ├── Gameplay/   GameController, GameStateMachine, SpinResolver, ZoneRules, RunProgress, RunInventory, Events/
│   └── UI/         views, popups, buttons, pools, safe area
└── Tests/
    ├── EditMode/   Vertigo.Tests.EditMode: rules, state machine, event bus, data validation, wallet, game controller, result presenter, spin motion, formatter, icon and sprite assets, wheel sprite centres, UI graphic rules, safe area, Android player settings
    └── PlayMode/   Vertigo.Tests.PlayMode: the game flow through the real GameController, the buttons, icon loading through Addressables, the real scene
```

## UI rules checklist
| Rule | How it is handled |
|---|---|
| Canvas mode Expand | Canvas Scaler: Scale With Screen Size, 1920x1080, Expand. Anchors keep each panel on its edge |
| 20:9, 16:9, 4:3 | Screenshots above, all from the Android build. The emulator's screen has a camera hole on one side, so the panels sit a little off centre. On phones with a notch or camera hole, `SafeAreaFitter` keeps the panels and buttons inside the safe area (`SafeAreaFitterTests`); popups stay full screen |
| TextMeshPro | All texts |
| Naming and `_value` | See table B |
| No Raycast Target / Maskable on unnecessary images | Raycast only on button graphics and popup blockers; Maskable only inside the zone bar's `RectMask2D`. `UIGraphicRulesTests` checks every graphic in the scene and the prefabs |
| UI animators not on the root | Animations run on dedicated children: the popup panels (not the popup roots), the zone strip, the glow and flash images, the wheel inside `ui_group_wheel` |
| Button references set from OnValidate | Every button is a `ButtonView`, which sets its `Button` and `CanvasGroup` in `OnValidate` |
| No OnClick from the editor | Every click is connected in code with `AddListener` (and removed with `RemoveListener`) |
| Sliced sprites, no stretched images | Buttons and panels use sliced sprites; other images use Preserve Aspect |
| ScriptableObjects, DOTween, Sprite Atlas | Data assets above; DOTween for the spin, pop-ins, zone slide, flying icons, count-up, shake and glow; `UIAtlas` packs the UI art and `RewardIconsAtlas` the reward icons (see Addressables) |

## Rule interpretations
- **Leaving.** The game follows the case rule: *"Player can choose to leave when wheel is not spinning and when the zone is safe or at the super zone"*. Each zone type asset has an **Allows Leave** flag (on for `SafeZone` and `SuperZone`, off for `NormalZone`). `GameController` hands the current zone type to `GameStateMachine.SetZone` whenever the zone changes, and the `(Idle, Leave)` transition only fires when that flag is on, so a new zone type sets its own rule in data. Covered by `GameStateMachineTests`, `ZoneConfigAssetTests` and the PlayMode `Leave*` tests.
- **Wallet panel.** The panel lists the `Currency` category. Collected items are stored in the wallet as well (`Wallet.GetAmounts(Item)`), only not listed.

## Android build notes
- IL2CPP, ARM64, landscape only (both landscape sides), resizable window. Version 3.0 (version code 3).
- Graphics APIs: **OpenGL ES 3 first, Vulkan second.** The Android emulator on macOS showed a blank screen with Vulkan; OpenGL ES 3 works on the emulator, and Vulkan stays as the fallback.
