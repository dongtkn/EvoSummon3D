# EvoSummon3D

[![Shift-Left CI](https://github.com/dongtkn/EvoSummon3D/actions/workflows/shift-left-ci.yml/badge.svg)](https://github.com/dongtkn/EvoSummon3D/actions/workflows/shift-left-ci.yml)
![Unity](https://img.shields.io/badge/Unity-6000.6.0f1-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-9.0%20%2F%20netstandard2.1-239120)

**EvoSummon3D** is a 3D Tactical Card Summoner & Real-Time Evolution vertical slice built with **Unity 6 (`6000.6.0f1` / URP `17.6.0`)** under a compiler-enforced **5-Tier Modular Architecture** and **Shift-Left AI-Native Engineering Guardrails**.

- **Live WebGL Demo (GitHub Pages):** `https://dongtkn.github.io/EvoSummon3D/` *(deployed from `gh-pages`)*

---

## 5-Tier `.asmdef` Architecture

```mermaid
flowchart BT
  Core["EvoSummon.Core\n(Pure C# 9.0, noEngineReferences: true)"]
  Data["EvoSummon.Data\n(ScriptableObjects & Enums)"]
  Pres["EvoSummon.Presentation\n(3D Views, NavMesh, ObjectPool, Input)"]
  UI["EvoSummon.UI\n(Split-Canvas uGUI + TextMeshPro)"]
  Boot["EvoSummon.Bootstrap\n(Scene Composition Root)"]
  Tests["EvoSummon.Tests.EditMode\n(NUnit + GC Alloc & Benchmarks)"]

  Data --> Core
  Pres --> Core
  Pres --> Data
  UI --> Core
  UI --> Data
  Boot --> Core
  Boot --> Data
  Boot --> Pres
  Boot --> UI
  Tests --> Core
  Tests --> Data
```

- **Pure C# Deterministic Core (`EvoSummon.Core`)**: Zero `UnityEngine` dependencies (`CommandQueue`, `SimVector2`, `FiniteStateMachine`, `SpatialHashGrid`, `DeckSystem`, `EssenceResource`, `EvolutionResolver`, `CombatSimulation`, `EnemyWaveScheduler`).
- **Engine-Native Presentation**: Throttled `NavMeshAgent` steering, `Physics.RaycastNonAlloc` card picking, `ObjectPool<T>` for units/projectiles/commands, and `MaterialPropertyBlock` visual tinting.
- **Split-Canvas `uGUI` HUD**: Static frames isolated from dynamic Essence, Hand, Nexus HP, and Stress-Test HUDs, using cached deltas and `TMP_Text.SetText((float)...)`.

---

## Shift-Left Engineering & Deterministic Guardrails

- **No-Comments Policy (`// WHY:` only):** Self-documenting symbols enforced across all `Assets/_Project/**/*.cs` files (`<= 200` lines/file).
- **PreToolUse Linter Hook:** [hooks.json](.agents/hooks.json) + [shift_left_lint.ps1](.agents/scripts/shift_left_lint.ps1) block disallowed comments, C# 10+ syntax, `UnityEngine` in `Core`, `Presentation` in `UI`, `System.Linq`, and `FindObjectOfType` before edits land.
- **Headless GitHub Actions CI:** [shift-left-ci.yml](.github/workflows/shift-left-ci.yml) runs `shift_left_lint.ps1` and `dotnet test` ([EvoSummon.Core.Tests.csproj](ci/EvoSummon.Core.Tests.csproj)) on every Push/PR with zero Unity license required.
- **Independent PR Review Gate:** Every sprint is audited by a read-only reviewer ([unity-pr-review](.agents/skills/unity-pr-review/SKILL.md)).

---

## Performance Benchmarks ([Docs/PERF_REPORT.md](Docs/PERF_REPORT.md))

| Benchmark | Metric | Measured Result | Budget |
| :--- | :--- | :---: | :---: |
| **#1 `SpatialHashGrid` (`N=500`)** | Lookup vs Naive `O(n^2)` | **`0.6451 ms` (`1.97x` faster), `0 B` GC** | `0 B` GC / tick |
| **#2 Play Mode Stress-Test (`60` / `+40` units)** | `FrameTimingManager` CPU Frame Time | **`0.3138 ms`** (`64` active) / **`0.6480 ms`** (`+40`), `0` errors | `< 8.3 ms` PC / `< 16.6 ms` WebGL |
| **EditMode Suite (Unity `6000.6.0f1`)** | NUnit + `Is.Not.AllocatingGCMemory()` | **`52/52` Passed** (`1.61s`) | `100%` Green |

![Stress Test 60 Units](Docs/Images/stress_test_60_units.png)

---

## Running Tests

- **Headless Core CI (`.NET 8`):**
  ```powershell
  pwsh -NoProfile -File .agents/scripts/shift_left_lint.ps1
  dotnet test ci/EvoSummon.Core.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~SteadyStateCombatTick_AllocatesZeroBytes"
  ```
- **Full Unity EditMode Suite:** Open in **Unity `6000.6.0f1`** → **Window → General → Test Runner → EditMode → Run All** (`52/52`).
