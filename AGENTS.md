# EvoSummon3D — Workspace Rules & AI-Native Studio Contract

> Full spec, hard scope, folder tree, naming prefixes, and Mini-Spec template live in `Docs/PROJECT_SPEC.md`. Agent orchestration & PR workflow live in `Docs/AI_WORKFLOW.md`. Obey this rule on every turn.

## 1. Project Overview & Tech Whitelist
- **Project**: `EvoSummon3D` — 3D Tactical Card Summoner & Real-Time Evolution Vertical Slice (`https://github.com/dongtkn/EvoSummon3D`).
- **Owner / Role**: Nam (`dongtkn`) is **Project Owner & PR Owner** (architecture, agent orchestration, Unity Editor execution, Profiler verification, final PR sign-off); AI Agents write ~99% of code under strict spec & review gates.
- **Engine & Compiler (CRITICAL)**: Unity `6000.6.0f1` (URP `17.6.0`), **C# 9.0** (`<LangVersion>9.0</LangVersion>`, `netstandard2.1`).
  - ALWAYS use block-scoped namespaces (`namespace X { ... }`) and explicit `using`.
  - NEVER use C# 10+ syntax (`namespace X;`, `global using`, `record struct`, parameterless struct constructors, `required`, raw strings, `[]`).
- **Tech Whitelist / Blacklist**:
  - **Allowed (100% Unity 6 Built-in)**: `URP 17.6.0`, `New Input System 1.20.0`, `AI Navigation 2.0.14` (`NavMeshSurface`/`NavMeshAgent`), `uGUI 2.6.0` (`Canvas` + `TextMeshPro`), `Unity Test Framework 1.8.0`.
  - **Forbidden**: NO external libraries (`DOTween`, `PrimeTween`, `UniTask`, `Zenject`, `VContainer`, `Odin`) and NO mixing `UI Toolkit` into runtime HUD.
- **Performance & Runtime Invariants (`Docs/PERF_REPORT.md`)**:
  - **Steady-State Combat GC**: `0 B/frame` and `0 B/tick` heap allocation in hot loops.
  - **Frame Budget**: `< 8.3 ms` PC (`120 FPS`), `< 16.6 ms` WebGL (`60 FPS`). Throttle `NavMeshAgent.SetDestination`; split Static vs Dynamic `uGUI Canvas`.
  - **Fast Enter Play Mode**: `EditorSettings.asset` enables `m_EnterPlayModeOptionsEnabled: 1` (`m_EnterPlayModeOptions: 3` — Domain/Scene Reload disabled). Reset any `static` field/event via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

---

## 2. Five-Tier Runtime `.asmdef` Architecture + EditMode Tests
Strict compiler-enforced one-way dependencies:

1. **`EvoSummon.Core`** (`Assets/_Project/Scripts/Core/EvoSummon.Core.asmdef`, `noEngineReferences: true`) — Pure C# Single Source of Truth (`CommandQueue`, `SimVector2`, `FiniteStateMachine`, `SpatialHashGrid`, `DeckSystem`, `StatModifier`, `EvolutionResolver`).
2. **`EvoSummon.Data`** (`Assets/_Project/Scripts/Data/EvoSummon.Data.asmdef`) — Refs `Core`. `ScriptableObject` configs & `EvolutionGraphSO`.
3. **`EvoSummon.Presentation`** (`Assets/_Project/Scripts/Presentation/EvoSummon.Presentation.asmdef`) — Refs `Core`, `Data`, `Unity.InputSystem`, `Unity.AI.Navigation`. 3D views, `NavMeshAgent` sync, `ObjectPool<T>`, `Physics.RaycastNonAlloc`, VFX, `SimulationTickerBehaviour`.
4. **`EvoSummon.UI`** (`Assets/_Project/Scripts/UI/EvoSummon.UI.asmdef`) — Refs `Core`, `Data`, `Unity.InputSystem`, `UnityEngine.UI`, `Unity.TextMeshPro`. Event-driven `uGUI` HUD. **ZERO ref to `Presentation`**.
5. **`EvoSummon.Bootstrap`** (`Assets/_Project/Scripts/Bootstrap/EvoSummon.Bootstrap.asmdef`) — Refs `Core`, `Data`, `Presentation`, `UI`. Thin Scene Composition Root (`ArenaBootstrapper.cs` only).
6. **`EvoSummon.Tests.EditMode`** (`Assets/_Project/Tests/EditMode/EvoSummon.Tests.EditMode.asmdef`) — Editor NUnit tests referencing `Core`, `Data`.

---

## 3. AI-First 99% Execution & Multi-Agent Orchestration (NO Bug Traps)
- **NEVER plant intentional bugs.** Write clean, production-grade C# 9.0 code across all tiers.
- **Adaptive Multi-Agent Dispatch**:
  - **Small Tasks (`<= 3` files / 1 `.asmdef` tier)** → **2-Role Mode**: Builder Agent implements clean code + tests → Independent Read-Only Reviewer Subagent audits before Nam sees the PR.
  - **Large Features (`> 3` files / cross-tier)** → **4-Role Mode**: Coordinator locks Mini-Spec & interfaces first → Core/Test Builder (`Scripts/Core/`, `Tests/EditMode/`) and Unity Builder (`Scripts/Data/`, `Presentation/`, `UI/`, `Bootstrap/`) work in non-overlapping file scopes → Independent Read-Only Reviewer audits all changes.
- **Mandatory Independent Review Gate**: Before presenting any completed implementation to Nam, invoke a fresh read-only `research` Reviewer Subagent instructed to load `.agents/skills/unity-pr-review/SKILL.md`. Fix all `BLOCKER`s until it returns `VERDICT: PASS`.
- **Human PR Owner Gate & Core Study**:
  - Delegate all Unity Editor actions (Inspector wiring, Scene setup, NavMesh baking, Test Runner, Profiler capture) to Nam with clear step-by-step instructions.
  - Always deliver: (1) Concise **Technical Summary** + Reviewer Verdict, (2) **"Góc Học & Bảo Vệ PR"** for core systems (engineering trade-offs + 1–2 studio OJT interview questions), and (3) Wait for Nam's verification/sign-off before committing or pushing.

---

## 4. Git & Unity Hygiene Rules
- Work on feature branches (`feat/...`, `fix/...`, `test/...`), never directly on `main`.
- **NEVER auto-commit or auto-push without Nam's PR approval**, and **NEVER commit any file/folder under `Assets/` without its Unity-generated `.meta` file.**
- Do not edit `ProjectSettings/EditorSettings.asset` on disk while Unity holds `Temp/UnityLockfile`.

---

## 5. Spec-First Gate & Anti-Bloat Rules
- **No Spec, No Code**: Present a 5–10 line **Mini-Spec** (files & `.asmdef`, Public API I/O, 2-Role or 4-Role plan, Done criteria) and get Nam's approval before writing feature code. Never add unlisted files or out-of-scope features.
- Enforce fixed `Assets/_Project/` folders (FORBIDDEN: `Utils/`, `Helpers/`, `Misc/`, `Managers/`), prefixes (`SCN_`, `PF_`, `SO_`, `MAT_`, `SH_`, `MESH_`, `SPR_`), `1 file = 1 top-level type`, target `<= 200` lines/file.
- **No-Comments & Shift-Left Gate**: Forbid `/// <summary>`, `/* */`, and `//` narrating *what* code does (rare 1-line `// WHY: ...` allowed only for non-obvious engine/compiler quirks). All `Assets/_Project/**/*.cs` edits must pass `.agents/scripts/shift_left_lint.ps1` (enforced via `.agents/hooks.json`).
