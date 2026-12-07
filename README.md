# Unbending: Open World Racing 3D, gameplay scripts

The C# gameplay and UI code I wrote for **Unbending: Open World Racing 3D**, an open-world mobile racing game I built and published on Google Play as a solo developer (Unity 6, Android).

- **Play it:** [Google Play](https://play.google.com/store/apps/details?id=com.UnbendingStudios.UnbendingCarRacing3D2026)
- **Portfolio and live drift-scoring demo:** [ansari744.github.io](https://ansari744.github.io)

This repository holds only my own scripts (37 files, about 7,000 lines). The full Unity project stays private because it includes paid Asset Store packages that can't be redistributed. Car physics come from Realistic Car Controller V4. Everything in this repo is the game layer I built on top of it.

## Where to start

| If you want to see | Read |
|---|---|
| Frame-rate independent scoring with a combo and grace timer | [`DriftManager.cs`](Scripts/DriftManager.cs) |
| Checkpoints, laps, race positions, wrong-way detection and respawn | [`VehicleProgress.cs`](Scripts/VehicleProgress.cs) |
| A daily rental rotation with UTC expiry timestamps | [`RentalManager.cs`](Scripts/RentalManager.cs) |
| Async car loading and releasing with Addressables | [`GameSession.cs`](Scripts/GameSession.cs) |
| A ScriptableObject car database | [`CarDatabase.cs`](Scripts/CarDatabase.cs) |
| Currency, XP and levels, daily rewards and fuel regeneration | [`PlayerProgress.cs`](Scripts/PlayerProgress.cs) |

## Systems

**Game modes**
- `GameManager.cs`: free roam, race start and finish, results, rewards
- `ChaseSceneManager.cs`: scripted chase with AI cars on waypoints
- `DriftManager.cs`, `DriftScoreManager.cs`: drift zone scoring, laps and milestone rewards
- `VehicleProgress.cs`, `Checkpoint.cs`, `RaceCollider.cs`, `FinishLine.cs`, `RaceLevelData.cs`: race progress and track data

**Garage and economy**
- `MainMenuManager.cs`: garage, shop, profile, daily rewards and menus
- `CarDatabase.cs`, `carData.cs`, `CarShopManager.cs`, `CarSpecsCard.cs`: car data, buying and the spec card
- `CustomizationShopController.cs`, `PartButton.cs`, `GraffitiWallController.cs`: parts, paint and wall graffiti
- `RentalManager.cs`, `RentalTimerDisplay.cs`: rentals that rotate daily
- `PlayerProgress.cs`: dual currency (cash and DriftCoins), XP, trophies, fuel, daily streak

**Services**
- `IAPManager.cs`: Unity IAP v5 currency packs, fuel boosts and bundles
- `AdManager.cs`: AdMob interstitial, rewarded and banner ads (this public copy has Google's test ad IDs)
- `FirebaseInitializer.cs`: Firebase Analytics events

**Scene flow, camera and UI**
- `GameSession.cs`, `LoadingSceneManager.cs`, `FirstSceneManager.cs`: keeping the chosen car across scenes, async loading
- `CameraScript.cs`, `RaceCam.cs`, `LookAt.cs`: cameras
- `fullScreenMap.cs`, `ArrowScript.cs`, `RaceMarkerBillboard.cs`, `PauseBlur.cs`, `BackgroundCover.cs`, `UVScroller.cs`: HUD, map and visual helpers
- `DailyRewardDebugTool.cs`: a debug tool for testing the daily reward cycle

## Third-party packages used by the full project

Realistic Car Controller V4, Gley Traffic System, Easy Minimap System, DOTween, MPUIKit, TextMesh Pro, Unity Addressables, Unity IAP, Google Mobile Ads, Firebase. These scripts reference them, so they won't compile on their own.

## What I'd improve next

- Split `GameManager` and `MainMenuManager` (about 1,600 lines each) into smaller single-purpose systems.
- Move currency and progress from PlayerPrefs to encrypted or cloud saves.
- Use the drift angle in the score. `angleFactor` is calculated in `DriftManager` but not yet applied.
- Add unit tests for progression, rentals and daily rewards.
