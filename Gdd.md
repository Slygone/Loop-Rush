# Loop Rush — AI Implementation Plan & Data Architecture

> **Principle:** Everything is data-driven. No hardcoded values. No silent fallbacks — missing or malformed data must throw visible errors.

---

## Phase 1 — Data System Foundation

### 1.1 Folder & File Layout

```
Assets/
  Data/                          <- JSON source-of-truth (editor-time)
    cars.json
    tracks.json
    difficulty.json
  Scripts/
    Data/
      DataModels.cs              <- All POCOs (Newtonsoft, Required.Always)
    Core/
      GameData.cs                <- Static registry, IReadOnlyDictionary by ID
      GameBootstrap.cs           <- MonoBehaviour, DontDestroyOnLoad, loads data
    Editor/
      DataBuildProcessor.cs      <- Validates JSON and copies to StreamingAssets on build
  StreamingAssets/
    Data/                        <- Auto-generated at build time (mirror of Assets/Data/)
```

- **Editor / Play-in-Editor** reads from `Assets/Data/` directly.
- **Builds** read from `StreamingAssets/Data/`.
- Package dependency: `com.unity.nuget.newtonsoft-json`.

### 1.2 JSON Schemas

#### cars.json

```json
[
  {
    "id": "car_starter",
    "name": "Starter Kart",
    "description": "A basic but reliable kart.",
    "topSpeed": 120.0,
    "acceleration": 8.0,
    "fuel": 100.0,
    "fuelConsumption": 1.5
  }
]
```

| Field            | Type   | Required | Notes                                  |
|------------------|--------|----------|----------------------------------------|
| `id`             | string | yes      | Unique key, used everywhere in code    |
| `name`           | string | yes      | Display name                           |
| `description`    | string | yes      | Flavour text / UI tooltip              |
| `topSpeed`       | float  | yes      | Max velocity units                     |
| `acceleration`   | float  | yes      | Units per second squared ramp          |
| `fuel`           | float  | yes      | Starting fuel capacity                 |
| `fuelConsumption`| float  | yes      | Fuel units consumed per second         |

#### tracks.json

```json
[
  {
    "id": "track_infinity",
    "name": "Infinity Loop",
    "description": "A figure-eight that never ends.",
    "pointsPerLoop": 100,
    "stages": [
      { "stage": 1,  "requiredScore": 200 },
      { "stage": 2,  "requiredScore": 400 },
      { "stage": 3,  "requiredScore": 800 },
      { "stage": 4,  "requiredScore": 1600 },
      { "stage": 5,  "requiredScore": 3200 },
      { "stage": 6,  "requiredScore": 6400 },
      { "stage": 7,  "requiredScore": 12800 },
      { "stage": 8,  "requiredScore": 25600 },
      { "stage": 9,  "requiredScore": 51200 },
      { "stage": 10, "requiredScore": 102400 }
    ]
  }
]
```

| Field                    | Type        | Required | Notes                                           |
|--------------------------|-------------|----------|-------------------------------------------------|
| `id`                     | string      | yes      | Unique key                                      |
| `name`                   | string      | yes      | Display name                                    |
| `description`            | string      | yes      | Flavour text                                    |
| `pointsPerLoop`          | int         | yes      | Score awarded each time player completes a loop |
| `stages`                 | StageData[] | yes      | Ordered list, min 1 entry                       |
| `stages[].stage`         | int         | yes      | 1-indexed stage number                          |
| `stages[].requiredScore` | int         | yes      | Score needed to clear this stage                |

#### difficulty.json

```json
[
  {
    "id": "difficulty_normal",
    "name": "Normal",
    "description": "Standard challenge.",
    "scoreMultiplier": 1.0,
    "fuelDrainMultiplier": 1.0,
    "speedMultiplier": 1.0
  }
]
```

| Field                 | Type   | Required | Notes                                 |
|-----------------------|--------|----------|---------------------------------------|
| `id`                  | string | yes      | Unique key                            |
| `name`                | string | yes      | Display name                          |
| `description`         | string | yes      | Flavour text                          |
| `scoreMultiplier`     | float  | yes      | Multiplier applied to earned score    |
| `fuelDrainMultiplier` | float  | yes      | Multiplier on fuel consumption rate   |
| `speedMultiplier`     | float  | yes      | Multiplier on car top-speed           |

---

### 1.3 C# Data Models (DataModels.cs)

Namespace: `LoopRush.Data`

```
CarData        -> id, name, description, topSpeed, acceleration, fuel, fuelConsumption
TrackData      -> id, name, description, pointsPerLoop, stages (List<StageData>)
StageData      -> stage, requiredScore
DifficultyData -> id, name, description, scoreMultiplier, fuelDrainMultiplier, speedMultiplier
```

All fields use `[JsonProperty(Required = Required.Always)]`. Deserialization failure = hard error.

### 1.4 Static Registry (GameData.cs)

Namespace: `LoopRush.Core`

- `IReadOnlyDictionary<string, CarData> Cars`
- `IReadOnlyDictionary<string, TrackData> Tracks`
- `IReadOnlyDictionary<string, DifficultyData> Difficulties`
- `LoadAll()` — reads all JSON, populates dictionaries, throws on any parse failure.
- `Reload()` — clears and re-loads (editor convenience).
- `Unload()` — clears all dictionaries.

### 1.5 Bootstrap (GameBootstrap.cs)

Namespace: `LoopRush.Core`

- MonoBehaviour on a persistent GameObject in a **Boot** scene.
- `Awake()` -> `DontDestroyOnLoad(gameObject)` -> `GameData.LoadAll()`.
- If load fails -> log error clearly and halt. No silent fallback.

### 1.6 Build Processor (DataBuildProcessor.cs)

Namespace: `LoopRush.Editor`

- `IPreprocessBuildWithReport` — runs before every build.
- Validates every JSON file against the expected schema (deserialize, check for nulls/missing).
- Copies `Assets/Data/*.json` -> `StreamingAssets/Data/`.
- Menu item `Loop Rush / Validate Data` for manual checks in editor.

---

## Phase 2 — UI System (Main Menu)

### 2.1 Scenes

| Scene       | Purpose                                                |
|-------------|--------------------------------------------------------|
| **Boot**    | Contains GameBootstrap. Loads data, then loads Main.   |
| **Main**    | Main menu UI.                                          |
| **Select**  | Car and track carousel selection.                      |
| **Map**     | Slay-the-Spire style branching stage map.              |
| **Run**     | Active gameplay (the track loop).                      |
| **Victory** | Shown after clearing the final stage.                  |

### 2.2 Main Menu Buttons

| Button         | Behaviour                                                     |
|----------------|---------------------------------------------------------------|
| Continue Run   | Visible only if a saved run exists. Loads saved run state.    |
| New Run        | Loads the **Select** scene.                                   |
| Settings       | Opens settings overlay (audio, controls).                     |
| Unlocks        | Shows unlocked cars/tracks (future scope).                    |
| Leaderboard    | Displays high scores (future scope).                          |
| Achievements   | Lists achievements (future scope).                            |
| Shop           | In-game shop (future scope).                                  |

> For the **demo**, only **New Run** and **Continue Run** need to be functional. The rest are placeholder buttons.

---

## Phase 3 — Selection Screen

### 3.1 Carousel UI

- **Track container** at top — shows track name, description. Left/right arrows to cycle through `GameData.Tracks`.
- **Car container** below — shows car name, stats (top speed, acceleration, fuel, consumption). Left/right arrows to cycle through `GameData.Cars`.
- **Start Run** button — proceeds to **Map** scene with selected car + track IDs.

### 3.2 Data Flow

```
GameData.Tracks.Values -> populate track carousel
GameData.Cars.Values   -> populate car carousel
Player confirms        -> RunState created with:
  selectedCarId, selectedTrackId, currentStage = 1, currentScore = 0
```

---

## Phase 4 — Run State & Save System

### 4.1 RunState (runtime model, not JSON source data)

```
RunState
  SelectedCarId        : string
  SelectedTrackId      : string
  SelectedDifficultyId : string
  CurrentStage         : int      (1-indexed)
  CurrentScore         : int
  ChosenPath           : int[]    (indices of branches taken on the map)
```

- Serialised to `Application.persistentDataPath/run_save.json`.
- Loaded on **Continue Run**; deleted on victory or abandon.

---

## Phase 5 — Map System (Slay the Spire style)

### 5.1 Concept

- After beating a stage, player returns to the **Map** scene.
- Map renders the track's stages as a branching tree.
- **Demo scope:** each node is a single stage type (standard race). Branching paths exist visually but all lead to the same stage type with the same doubling score requirement.
- Future: different node types (elite, rest, event, shop) added via data.

### 5.2 Map Data (driven by tracks.json stages)

The map is generated from `TrackData.stages`. For the demo the branching structure can be a simple alternating 1-2-1 column pattern (like Slay the Spire). No additional JSON needed for demo; map layout algorithm reads stage count from data.

---

## Phase 6 — Gameplay Loop (Run Scene)

### 6.1 Core Loop

1. Player drives car around the infinity-shaped track.
2. Each completed loop awards `TrackData.pointsPerLoop` points.
3. Fuel decreases at `CarData.fuelConsumption * DifficultyData.fuelDrainMultiplier` per second.
4. Stage clears when `currentScore >= stage.requiredScore`.
5. Run fails if fuel hits 0 before clearing the stage.

### 6.2 Stage Progression

```
Stage cleared   -> currentStage++ -> save RunState -> load Map scene
Stage 10 cleared -> load Victory scene -> delete save
Fuel empty       -> Game Over screen -> delete save -> return to Main
```

---

## Phase 7 — Victory & Game Over

- **Victory scene:** display final score, time, stages cleared.
- **Game Over screen:** display score reached, stage failed on. Button to return to Main.

---

## Implementation Order (Step-by-Step)

| Step | What                                         | Depends On |
|------|----------------------------------------------|------------|
| 1    | Create folder structure and JSON files       | —          |
| 2    | Install `com.unity.nuget.newtonsoft-json`    | —          |
| 3    | Write `DataModels.cs`                        | Step 1     |
| 4    | Write `GameData.cs`                          | Step 3     |
| 5    | Write `GameBootstrap.cs` + Boot scene        | Step 4     |
| 6    | Write `DataBuildProcessor.cs`                | Step 3     |
| 7    | Main Menu UI (scene + buttons)               | Step 5     |
| 8    | Selection Screen (carousel + data binding)   | Step 7     |
| 9    | RunState + save/load system                  | Step 4     |
| 10   | Map Scene (stage tree from data)             | Step 9     |
| 11   | Run Scene (driving + scoring loop)           | Step 9     |
| 12   | Victory and Game Over screens                | Step 11    |

---

## Open Questions for Review

1. **Difficulty selection** — Should the player pick difficulty on the selection screen, or is it fixed per track/stage? Currently modelled as a separate selection. Fixed per track/stage for now. Later we can add difficulty selection.
2. **Fuel pickups** — Does the track have fuel pickups, or is fuel purely a timer? Affects whether we need pickup data in `tracks.json`. Yes we will have fuel pickups in the form of gates. Player can buy gates from the shop and place them on the track to extend their fuel, gain more points, economy or other things. These gates presist between stages but not tracks. For now we don't need to implement them. 
3. **Branching map detail** — For the demo, should branches have different rewards/modifiers, or all identical? Currently planned as identical. All identical is fine. I want the stage 1 to be in the beggining and once beating it the path should branch into 4 different paths like Slay the spire. For now make them all straight paths after the branching, later we will add more complexity.
4. **Car unlocks** — Are all cars available from the start in the demo, or do we need an unlock system early? Currently all available. No. cars are unlcoked via completing tracks or stages. for now just 1 car is fine. Nothing else is needed.
5. **Score doubling** — The GDD says score-to-beat doubles each stage. Should this be hardcoded as a formula or explicit per-stage in JSON? Currently explicit per-stage in JSON (more flexible, data-driven). 
Yes per-stage in json. Since some tracks will have different stages we need to be able to define the score for each stage.
