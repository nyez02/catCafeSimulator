# Graph Report - Scripts  (2026-12-04)

## Corpus Check
- 163 files · ~123,599 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 196 file(s) not represented in the graph (top: .meta 196)
- WARNING: 196 of 359 files seen (55%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 2389 nodes · 7329 edges · 104 communities (49 shown, 55 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 418 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 7
- Community 8
- Community 9
- Community 10
- Community 11
- Community 12
- Community 13
- Community 14
- Community 15
- Community 16
- Community 17
- Community 18
- Community 19
- Community 20
- Community 21
- Community 22
- Community 23
- Community 24
- Community 25
- Community 26
- Community 27
- Community 28
- Community 29
- Community 30
- Community 31
- Community 32
- Community 33
- Community 34
- Community 35
- Community 36
- Community 37
- Community 38
- Community 39
- Community 40
- Community 42
- Community 43
- Community 44
- Community 45
- Community 47
- Community 48
- Community 49
- Community 50
- Community 51
- Community 52
- Community 54
- Community 55
- Community 56
- Community 58
- Community 59
- Community 60
- Community 61
- Community 62
- Community 63
- Community 64
- Community 65
- Community 66
- Community 67
- Community 68
- Community 69
- Community 70
- Community 71
- Community 72
- Community 73
- Community 74
- Community 75
- Community 76
- Community 77
- Community 78
- Community 79
- Community 80
- Community 81
- Community 82
- Community 83
- Community 84
- Community 85
- Community 86
- Community 87
- Community 88
- Community 89
- Community 90
- Community 91
- Community 92
- Community 93
- Community 94
- Community 95
- Community 96
- Community 97
- Community 98
- Community 99
- Community 100
- Community 101
- Community 102
- Community 103

## God Nodes (most connected - your core abstractions)
1. `UIManager` - 110 edges
2. `CatCafe.Core` - 97 edges
3. `CafeNetworkState` - 69 edges
4. `SettingsManager` - 67 edges
5. `AudioManager` - 66 edges
6. `OnlineSessionManager` - 60 edges
7. `CatGachaManager` - 55 edges
8. `CatAI` - 54 edges
9. `MonoSingleton` - 51 edges
10. `BranchProgressionManager` - 51 edges

## Surprising Connections (you probably didn't know these)
- `LuckyPiggyBank` --inherits--> `MonoSingleton`  [EXTRACTED]
  Economy/LuckyPiggyBank.cs → Core/MonoSingleton.cs
- `ShopManager` --inherits--> `MonoSingleton`  [EXTRACTED]
  Economy/ShopManager.cs → Core/MonoSingleton.cs
- `CatManager` --inherits--> `MonoSingleton`  [EXTRACTED]
  Gameplay/Cats/CatManager.cs → Core/MonoSingleton.cs
- `CatPlaygroundRoom` --inherits--> `MonoSingleton`  [EXTRACTED]
  Gameplay/Cats/CatPlaygroundRoom.cs → Core/MonoSingleton.cs
- `CutsceneDirector` --inherits--> `MonoSingleton`  [EXTRACTED]
  Gameplay/Cinematics/CutsceneDirector.cs → Core/MonoSingleton.cs

## Import Cycles
- None detected.

## Communities (104 total, 55 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.05
Nodes (24): CatCafe.Gacha, CatGachaCatalog, RngProvider, CatGachaManager, CatGachaSaveState, CatStarShardRecord, GachaBannerDef, GachaBannerType (+16 more)

### Community 1 - "Community 1"
Cohesion: 0.06
Nodes (14): BranchDefinition, BranchMenuItem, BranchProgressRecord, BranchProgressionManager, IsCoolingBoostActive, ChallengeObjectiveType, EarnTips, MaintainCatHappiness (+6 more)

### Community 2 - "Community 2"
Cohesion: 0.06
Nodes (21): SettingsManager, AllowRoomInvites, BgmMuted, BgmVolume, CameraSensitivity, CameraZoomSpeed, CharacterMoveSpeed, Current (+13 more)

### Community 3 - "Community 3"
Cohesion: 0.06
Nodes (26): VFXProceduralAssets, ConfettiQuadTexture, HeartTexture, RingMesh, SakuraPetalTexture, ScrollStreakTexture, SoftGlowTexture, SoftPuffTexture (+18 more)

### Community 4 - "Community 4"
Cohesion: 0.07
Nodes (10): BgmMuted, BgmVolume, CurrentMood, IsNightGalaMusic, IsRushHourMusic, MasterMuted, MasterVolume, SfxMuted (+2 more)

### Community 5 - "Community 5"
Cohesion: 0.07
Nodes (17): OnlineConnectionMode, CloudRelaySession, DirectLAN, Offline, CurrentSession, ForceDestroyWholeGameObject, IsOnlineActive, isReconnecting (+9 more)

### Community 6 - "Community 6"
Cohesion: 0.07
Nodes (9): CutsceneCatalogData, CutsceneDirector, CurrentSequenceId, IsPlaying, SequenceCount, CutsceneSequenceData, CutsceneShotData, CafeCameraController (+1 more)

### Community 7 - "Community 7"
Cohesion: 0.07
Nodes (13): StaffData, StaffRole, Barista, Cleaner, Waiter, StaffManager, CatPlaygroundRoom, PlaygroundStationType (+5 more)

### Community 9 - "Community 9"
Cohesion: 0.07
Nodes (8): UIButtonMotion, SprintButton, VirtualJoystick, Direction, Horizontal, InputDirection, IsActive, Vertical

### Community 10 - "Community 10"
Cohesion: 0.10
Nodes (3): CatAlbumUI, CatWardrobeUI, MenuUpgradeUI

### Community 11 - "Community 11"
Cohesion: 0.08
Nodes (12): CatCafe.Data, CatCafe.Managers, CatCafe.Wardrobe, CatCafe.Branches, CatCafe.Core, CatCafe.Data.Configs, CatCafe.Upgrades, CatCafe.Audio (+4 more)

### Community 12 - "Community 12"
Cohesion: 0.10
Nodes (6): AnimatorHashContract, CatCafe.EditorTools, CatCafe.VFX, CatCafe.MainMenu, CatCafe.Animation, CatCafe.Maps

### Community 13 - "Community 13"
Cohesion: 0.13
Nodes (3): CatCafe.UI, CatCafe.Localization, CatCafe.Cinematics

### Community 15 - "Community 15"
Cohesion: 0.12
Nodes (9): FirebaseManager, CanUseCloudRest, IsRestInAuthBackoff, FirebaseWebConfig, IsNativeSdkInitialized, IsRestConfigured, RestAnonAuthResponse, PlayerPresenceInfo (+1 more)

### Community 18 - "Community 18"
Cohesion: 0.10
Nodes (4): Anime2DBillboardCharacter, CurrentFacingSign, NetworkPlayerController, CurrentWorldPosition

### Community 19 - "Community 19"
Cohesion: 0.08
Nodes (11): TutorialManager, TutorialStep, BrewAtBar, BuyTableOrCat, Completed, ExploreCoopAndQuests, FeedAndPetCat, NotStarted (+3 more)

### Community 20 - "Community 20"
Cohesion: 0.11
Nodes (6): ToastManager, ToastData, UIModalBuilder, UIResponsiveHUDFitter, SanctuaryHubUI, Instance

### Community 22 - "Community 22"
Cohesion: 0.10
Nodes (14): WorldTimePhase, Dawn, Day, Night, Sunset, WorldTimeWeatherManager, CurrentPhase, CurrentWeather (+6 more)

### Community 23 - "Community 23"
Cohesion: 0.11
Nodes (3): MainMenuDioramaAnimator, PlayerMove, Instance

### Community 28 - "Community 28"
Cohesion: 0.12
Nodes (5): FriendProfile, DisplayStatus, VisitorInteraction, FriendManager, LatestPendingInvite

### Community 30 - "Community 30"
Cohesion: 0.16
Nodes (4): CatRuntimeProgressRecord, GameSaveData, SaveManager, StaffStaminaRecord

### Community 32 - "Community 32"
Cohesion: 0.10
Nodes (10): DecorationBuffType, CatHappinessGainBonus, CoolingProtection, HuiBankCapacityBonus, OfflineEarningsBonus, TipBonusPercent, DecorationItem, DecorationManager (+2 more)

### Community 33 - "Community 33"
Cohesion: 0.10
Nodes (3): Instance, IsConnectedRemoteClient, CafeNetworkState

### Community 34 - "Community 34"
Cohesion: 0.12
Nodes (4): TableManager, TableSeat, CurrentCustomer, CurrentState

### Community 36 - "Community 36"
Cohesion: 0.13
Nodes (26): UIDesignTokens, Accent, AccentPurple, Backdrop, Border, Danger, FontBody, FontCaption (+18 more)

### Community 37 - "Community 37"
Cohesion: 0.10
Nodes (11): CoopActionKind, BrewOrServe, Forage, PetOrClean, CoopSynergyManager, BlessingRemainingSeconds, ComboStreak, IsBlessingActive (+3 more)

### Community 40 - "Community 40"
Cohesion: 0.16
Nodes (5): AccessorySlot, Head, Neck, CatAccessoryDef, CatWardrobeManager

### Community 42 - "Community 42"
Cohesion: 0.14
Nodes (10): FeedbackBurstType, Confetti, Heart, StarUp, FloatingFeedbackPool, VFXImportanceTier, Ambient, Climax (+2 more)

### Community 43 - "Community 43"
Cohesion: 0.13
Nodes (4): ObjectPoolManager, CustomerStatusBubble, FloatingText, MainCamera

### Community 44 - "Community 44"
Cohesion: 0.20
Nodes (7): BarEquipmentDef, RecipeCatalogJson, RecipeLevelRecord, RecipeUpgradeDef, RecipeUpgradeManager, MaxStarLevel, UpgradeSaveState

### Community 48 - "Community 48"
Cohesion: 0.12
Nodes (6): PersistentSingleton, IsPersistent, AdsManager, SoundManager, BGMVolume, SFXVolume

### Community 50 - "Community 50"
Cohesion: 0.16
Nodes (4): Colors, GameFormatHelper, EconomyTransactionHelper, ShopManager

### Community 51 - "Community 51"
Cohesion: 0.18
Nodes (8): BranchBalanceConfig, Default, BranchConfigEntry, BranchConfigMenuEntry, EconomyBalanceConfig, Default, CatCafeBatchSetup, CatCafeThirdPartyOrganizer

### Community 52 - "Community 52"
Cohesion: 0.21
Nodes (3): WorldMapUI, Instance, MapWaypoint

### Community 54 - "Community 54"
Cohesion: 0.26
Nodes (3): AdoptionEventManager, HasActiveRequest, AdoptionRequest

### Community 56 - "Community 56"
Cohesion: 0.15
Nodes (8): MonoSingleton, DestroyDuplicate, ForceDestroyWholeGameObject, HasInstance, Instance, IsPersistent, MoneyManager, CurrentMoney

### Community 59 - "Community 59"
Cohesion: 0.20
Nodes (3): DailyQuest, IsCompleted, DailyQuestManager

### Community 60 - "Community 60"
Cohesion: 0.25
Nodes (3): ChatMessage, FormattedTime, ChatManager

### Community 61 - "Community 61"
Cohesion: 0.18
Nodes (6): GameManager, GameState, MainMenu, Paused, Playing, ShiftSummary

### Community 62 - "Community 62"
Cohesion: 0.27
Nodes (4): GiftItem, JsonHelper, Wrapper, GiftManager

### Community 73 - "Community 73"
Cohesion: 0.20
Nodes (7): Achievement, IsCompleted, AchievementCategory, Business, Cats, CoopOnline, AchievementManager

### Community 75 - "Community 75"
Cohesion: 0.18
Nodes (11): GameConstants, AssetPaths, Branches, Equipment, Layers, Network, Prefs, ResourcesPaths (+3 more)

### Community 77 - "Community 77"
Cohesion: 0.24
Nodes (5): GraphicsTier, High, Low, Medium, PerformanceManager

### Community 78 - "Community 78"
Cohesion: 0.31
Nodes (3): LocalizationManager, CurrentLanguage, EntryCount

### Community 83 - "Community 83"
Cohesion: 0.28
Nodes (6): GameBalanceConfig, Data, GameBalanceData, NetworkSnapshotIntervalSec, DesignTokenData, Data

### Community 93 - "Community 93"
Cohesion: 0.52
Nodes (5): ActivityMilestoneConfigEntry, DailyQuestConfigEntry, DailyRewardConfigEntry, ProgressionBalanceConfig, Default

### Community 94 - "Community 94"
Cohesion: 0.29
Nodes (6): TableState, Eating, Empty, NeedsCleaning, Occupied, WaitingFood

### Community 99 - "Community 99"
Cohesion: 0.33
Nodes (6): CatState, Eating, Greeting, Idle, Sleeping, Wander

### Community 102 - "Community 102"
Cohesion: 0.50
Nodes (4): CustomerAnimState, Celebrating, Idle, Walking

## Knowledge Gaps
- **194 isolated node(s):** `MainMenu`, `Playing`, `Paused`, `ShiftSummary`, `Instance` (+189 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 412 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **55 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `OnlineSessionManager` connect `Community 5` to `Community 65`, `Community 33`, `Community 39`, `Community 8`, `Community 48`, `Community 49`, `Community 16`, `Community 21`?**
  _High betweenness centrality (0.080) - this node is a cross-community bridge._
- **What connects `MainMenu`, `Playing`, `Paused` to the rest of the system?**
  _194 weakly-connected nodes found - possible missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.051462904911180773 - nodes in this community are weakly interconnected._
- **Why does `CafeNetworkState` connect `Community 33` to `Community 65`, `Community 1`, `Community 67`, `Community 5`, `Community 39`, `Community 79`, `Community 80`, `Community 49`, `Community 18`, `Community 85`, `Community 57`, `Community 58`?**
  _High betweenness centrality (0.058) - this node is a cross-community bridge._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.05917721518987342 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `Community 17` to `Community 7`, `Community 8`, `Community 9`, `Community 10`, `Community 11`, `Community 13`, `Community 14`, `Community 16`, `Community 19`, `Community 20`, `Community 21`, `Community 24`, `Community 25`, `Community 35`, `Community 41`, `Community 46`, `Community 56`, `Community 63`, `Community 65`, `Community 74`, `Community 82`, `Community 87`, `Community 88`, `Community 97`, `Community 98`?**
  _High betweenness centrality (0.058) - this node is a cross-community bridge._
- **Should `Community 2` be split into smaller, more focused modules?**
  _Cohesion score 0.059562841530054644 - nodes in this community are weakly interconnected._