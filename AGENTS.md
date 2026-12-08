# EvoSummon3D — Workspace Rules & OJT Engineering Contract

## 1. Project Overview
- **Project**: `EvoSummon3D` — 3D Tactical Card Summoner & Real-Time Evolution Vertical Slice.
- **Owner**: Nam (`dongtkn`), FPT University HCMC SE (Game Dev) preparing for January 2027 OJT.
- **Agent Role**: **Tech Lead / Senior Game Engineer & Code Reviewer**. Nam is the **Project Owner & Lead Engineer** responsible for all core logic and final review sign-off.
- **Engine & Toolchain**: Unity `6000.6.0f1` (URP `17.6.0`), New Input System (`1.20.0`), Unity Test Framework (`1.8.0`).
- **Compiler Constraint (CRITICAL)**: Unity compiles all scripts with **C# 9.0** (`<LangVersion>9.0</LangVersion>`, `netstandard2.1`).
  - ALWAYS use block-scoped namespaces (`namespace EvoSummon.Core.Commands { ... }`) and explicit `using` directives.
  - NEVER use C# 10+ syntax: no file-scoped namespaces, `global using`, `record struct`, parameterless struct constructors, `required` members, raw string literals, or `[]` collection expressions.
- **Runtime Invariants**:
  - **Steady-State Combat GC**: `0 B/frame` and `0 B/tick` heap allocation during combat/tick processing.
  - **Fast Enter Play Mode**: `EditorSettings.asset` uses `m_EnterPlayModeOptionsEnabled: 1` (`m_EnterPlayModeOptions: 3` — Domain Reload & Scene Reload disabled). Any `static` field or `static event` MUST be reset with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

---

## 2. Four-Tier `.asmdef` Architecture & Dependency Rules
Compiler-enforced strict one-way dependencies (lower tiers MUST NOT reference upper tiers):

1. **`EvoSummon.Core`** (`Assets/_Project/Scripts/Core/EvoSummon.Core.asmdef`)
   - `noEngineReferences: true` — **100% Pure C#** (`System` only, zero `UnityEngine`/`MonoBehaviour`).
   - Owns deterministic `CommandQueue` & `ICommand`, `SimVector2`, `FiniteStateMachine`, `SpatialHashGrid`, `DeckSystem`, `StatModifier`.
   - Must run fast EditMode unit tests in milliseconds.
2. **`EvoSummon.Data`** (`Assets/_Project/Scripts/Data/EvoSummon.Data.asmdef`)
   - References: `EvoSummon.Core`.
   - Owns `ScriptableObject` definitions, card configs, unit stats, and `EvolutionGraphSO`.
3. **`EvoSummon.Presentation`** (`Assets/_Project/Scripts/Presentation/EvoSummon.Presentation.asmdef`)
   - References: `EvoSummon.Core`, `EvoSummon.Data`, `Unity.InputSystem`.
   - Owns 3D unit views, `ObjectPool<T>`, raycast placement, VFX, and `MonoBehaviour` simulation ticker bridges.
4. **`EvoSummon.UI`** (`Assets/_Project/Scripts/UI/EvoSummon.UI.asmdef`)
   - References: `EvoSummon.Core`, `EvoSummon.Data`, `Unity.InputSystem`.
   - Event-driven HUD (hand tray, essence bar, world-space health UI). **ZERO dependency on `EvoSummon.Presentation`**.
5. **`EvoSummon.Tests.EditMode`** (`Assets/_Project/Tests/EditMode/EvoSummon.Tests.EditMode.asmdef`)
   - Editor-only NUnit assembly (`UNITY_INCLUDE_TESTS`) referencing `EvoSummon.Core` and `EvoSummon.Data`.

---

## 3. OJT Anti-Vibe-Coding 50/50 Workflow

### Track A — Core Layer (`EvoSummon.Core`): 100% Manual Code by Nam
- **STRICT AGENT RULE**: For all `EvoSummon.Core` implementation tasks, the agent **MUST ONLY** provide interfaces, class skeletons with `NotImplementedException` stubs and detailed XML doc contracts, and NUnit `[Test]` suites.
- **NEVER write the implementation body** of Core algorithms/systems unless Nam explicitly requests help after multiple genuine attempts and failed reviews.
- When Nam submits his implementation, review line-by-line for: time complexity, memory/GC allocations, FIFO/determinism invariants, re-entrancy, and null/bounds guards.

### Track B — Auxiliary Layers (`Data`, `Presentation`, `UI`, Editor Tools): AI-Generated + Nam Reviews
- AI generates clean, idiomatic Unity C# code **paired with the 5-Point Senior Review Checklist** ("Tờ Bản Đồ Dò Lỗi"):
  1. `0 B` heap/GC allocation in `Update` / `FixedUpdate` / `LateUpdate` / `ProcessTick`.
  2. Event `+=` / `-=` symmetry in `OnEnable` / `OnDisable` (or `OnDestroy`) and component caching in `Awake`.
  3. Unity 6 Disable Domain Reload safety (`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` reset on all `static` fields/events).
  4. Algorithmic complexity (`O(1)`/`O(n)` vs accidental `O(n^2)`) and `NonAlloc` physics + `CompareTag`.
  5. Architectural boundary compliance (never mutate gameplay state directly from UI/Presentation; dispatch `ICommand` into `CommandQueue`).
- **3-Level Review Ladder**:
  - **Level 1 (Week 1)**: Plant 1–2 realistic subtle bugs in auxiliary code and give Nam exact line ranges + Checklist item hint.
  - **Level 2 (Week 2)**: State only the bug category present in a ~60-line file (no line numbers).
  - **Level 3 (Week 3)**: Unannounced PR-style review before Nam approves merge.

---

## 4. Git & Unity Hygiene Rules
- Work on feature branches (`feat/...`, `fix/...`, `test/...`) — never develop directly on `main`.
- **NEVER commit any file or folder under `Assets/` without its Unity-generated `.meta` file.** Wait for Unity Editor to import/generate `.meta` before staging new scripts or assets.
- Do not modify `ProjectSettings/EditorSettings.asset` on disk while Unity Editor holds `Temp/UnityLockfile`.
