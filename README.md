# EvoSummon3D

**EvoSummon3D** is a 3D Tactical Card Summoner & Real-Time Evolution vertical slice built with **Unity 6 (`6000.6.0f1` LTS / URP `17.6.0`)** under a strict, compiler-enforced **5-Tier Modular Architecture** and an **AI-Native Studio Engineering Workflow** (`https://github.com/dongtkn/EvoSummon3D`).

---

## Technical Highlights

- **Pure C# Deterministic Core (`EvoSummon.Core`)**: Zero `UnityEngine` dependencies (`noEngineReferences: true`). Gameplay rules run on fixed discrete ticks driven by `ICommand` / `CommandQueue`, enabling fast EditMode NUnit tests and deterministic simulation.
- **Hybrid Engine-Native Presentation**: Uses Unity's built-in **AI Navigation (`NavMeshSurface` / `NavMeshAgent`)** with repath throttling for 3D movement/avoidance and **`Physics.RaycastNonAlloc`** for card placement, synced per tick with `EvoSummon.Core` via `SimVector2`.
- **Compiler-Enforced `.asmdef` Boundaries**:
  - `EvoSummon.Core` — Pure C# simulation rules (`CommandQueue`, `SimVector2`, FSM, Spatial Grid, Deck & Evolution systems).
  - `EvoSummon.Data` — `ScriptableObject` definitions & branching `EvolutionGraphSO`.
  - `EvoSummon.Presentation` — 3D URP world views, `NavMeshAgent` sync, `ObjectPool<T>`, input raycasting, and tick driver.
  - `EvoSummon.UI` — Event-driven **uGUI (`Canvas` split Static/Dynamic + `TextMeshPro`)** HUD decoupled from presentation and core mutation.
  - `EvoSummon.Bootstrap` — Thin Scene Composition Root (`ArenaBootstrapper`) wiring runtime layers together.
  - `EvoSummon.Tests.EditMode` — Fast NUnit EditMode verification & benchmark suite.
- **AI-Native Guardrails & Performance Budgets**:
  - Orchestrated via adaptive 2-role / 4-role multi-agent workflows ([Docs/AI_WORKFLOW.md](Docs/AI_WORKFLOW.md)) and audited by an independent read-only reviewer skill ([.agents/skills/unity-pr-review/SKILL.md](.agents/skills/unity-pr-review/SKILL.md)).
  - Enforces `0 B` steady-state GC allocations, `< 8.3 ms` PC / `< 16.6 ms` WebGL frame budgets ([Docs/PERF_REPORT.md](Docs/PERF_REPORT.md)), and **Fast Enter Play Mode** (`Disable Domain Reload`) safety.

---

## Project Structure

```text
.agents/skills/unity-pr-review/   # Independent 7-point Unity 6 PR & Perf Audit skill
Assets/_Project/
├── Art/                          # Materials (MAT_*), Shaders (SH_*), Meshes, Sprites
├── Prefabs/                      # Prefabs (PF_*) by Arena, Units, Projectiles, VFX, UI
├── Scenes/                       # SCN_ArenaVerticalSlice.unity
├── ScriptableObjects/            # SO_* assets (Cards, Units, Evolution, Waves)
├── Scripts/
│   ├── Bootstrap/                # EvoSummon.Bootstrap.asmdef (Composition Root)
│   ├── Core/                     # EvoSummon.Core.asmdef (Pure C#, noEngineReferences: true)
│   ├── Data/                     # EvoSummon.Data.asmdef (ScriptableObjects & Enums)
│   ├── Presentation/             # EvoSummon.Presentation.asmdef (3D, NavMesh, Pool, Tick)
│   └── UI/                       # EvoSummon.UI.asmdef (uGUI + TextMeshPro HUD)
└── Tests/
    └── EditMode/                 # EvoSummon.Tests.EditMode.asmdef (NUnit + Benchmarks)
Docs/
├── AI_WORKFLOW.md                # Adaptive 2/4-role orchestration & PR Owner Gate guide
├── ARCHITECTURE.md               # System architecture & sprint roadmap
├── PERF_REPORT.md                # Performance budgets, benchmarks & Profiler captures
└── PROJECT_SPEC.md               # Hard scope, tech whitelist, naming rules & Mini-Spec gate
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
- See [Docs/PROJECT_SPEC.md](Docs/PROJECT_SPEC.md), [Docs/AI_WORKFLOW.md](Docs/AI_WORKFLOW.md), and [AGENTS.md](AGENTS.md) for engineering guidelines.
