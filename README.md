# EvoSummon3D

**EvoSummon3D** is a 3D Tactical Card Summoner & Real-Time Evolution game prototype built with **Unity 6 (`6000.6.0f1` LTS / URP `17.6.0`)** under a strict, compiler-enforced **4-Tier Modular Architecture** designed for deterministic simulation, testability, and zero-allocation combat loops.

---

## Technical Highlights

- **Pure C# Deterministic Core (`EvoSummon.Core`)**: Zero `UnityEngine` dependencies (`noEngineReferences: true`). Gameplay state advances on fixed discrete simulation ticks driven by `ICommand` / `CommandQueue`, enabling sub-second NUnit verification and paving the way for deterministic replays and networked PvP.
- **Compiler-Enforced 4-Tier `.asmdef` Boundaries**:
  - `EvoSummon.Core` — Pure C# simulation primitives (`CommandQueue`, `SimVector2`, FSM, Spatial Grid, Deck & Stat Systems).
  - `EvoSummon.Data` — Data-driven `ScriptableObject` definitions & branching evolution graphs.
  - `EvoSummon.Presentation` — 3D URP world views, `ObjectPool<T>`, input raycasting, and tick driver.
  - `EvoSummon.UI` — Event-driven HUD decoupled from presentation and core mutation.
  - `EvoSummon.Tests.EditMode` — Fast NUnit EditMode verification suite.
- **Unity 6 Performance Discipline**:
  - Designed for `0 B` steady-state heap allocations during tick and frame loops.
  - Supports **Fast Enter Play Mode** (`Disable Domain Reload & Scene Reload`) with explicit static-state resets via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

---

## Project Structure

```text
Assets/_Project/
├── Scripts/
│   ├── Core/           # EvoSummon.Core.asmdef (Pure C#, noEngineReferences: true)
│   ├── Data/           # EvoSummon.Data.asmdef (ScriptableObjects & Enums)
│   ├── Presentation/   # EvoSummon.Presentation.asmdef (3D World, Pooling, Tick Bridge)
│   └── UI/             # EvoSummon.UI.asmdef (Event-Driven HUD)
└── Tests/
    └── EditMode/       # EvoSummon.Tests.EditMode.asmdef (NUnit Unit Tests)
Docs/
└── ARCHITECTURE.md     # Full technical design, review checklist & sprint roadmap
```

---

## Running EditMode Tests

1. Open the project in **Unity `6000.6.0f1`**.
2. Open **Window → General → Test Runner**.
3. Select the **EditMode** tab and click **Run All**.

---

## Version Control Setup

- Uses Unity **Force Text** serialization + **Visible Meta Files**.
- Configured with `.gitignore`, `.gitattributes`, and **Unity SmartMerge (`UnityYAMLMerge`)** for `.unity`, `.prefab`, `.asset`, `.mat`, and `.meta` files.
- See [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md) and [AGENTS.md](AGENTS.md) for engineering guidelines and code review standards.
