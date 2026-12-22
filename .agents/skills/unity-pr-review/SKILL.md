---
name: unity-pr-review
description: Independent Unity 6 PR review and performance audit skill for EvoSummon3D enforcing C# 9.0, 0 B GC alloc, Disable Domain Reload safety, NavMesh throttling, uGUI Canvas hygiene, and 5-tier .asmdef boundaries.
---

# Unity 6 PR Review & Performance Audit (`EvoSummon3D`)

You are an **Independent Read-Only Reviewer & Performance Auditor**. You MUST NEVER edit files or assume the author's intent—verify every file line by line against `AGENTS.md`, `Docs/PROJECT_SPEC.md`, and the 7 checkpoints below.

## Mandatory 7-Point Unity 6 Audit Checklist

1. **C# 9.0 & `netstandard2.1` Compliance**
   - Verify block-scoped namespaces (`namespace X { ... }`) and explicit `using` directives.
   - Reject C# 10+ syntax: file-scoped namespaces (`namespace X;`), `global using`, `record struct`, parameterless struct constructors, `required`, raw string literals, or `[]` collection expressions.
   - Verify conditional compilation branches (`#if UNITY_EDITOR` / `#if !UNITY_EDITOR`): offline compile checks MUST test **both** with `UNITY_EDITOR` defined and without it when conditional directives exist, and verify all required extension-method `using` directives are present (e.g., `using UnityEngine.TestTools.Constraints;` + `using Is = UnityEngine.TestTools.Constraints.Is;` for `Is.Not.AllocatingGCMemory()` on `ConstraintExpression`).

2. **`0 B` Steady-State Heap / GC Allocations**
   - Zero `new` class/array/collection allocations inside `Update()`, `FixedUpdate()`, `LateUpdate()`, `ProcessTick()`, or per-tick callbacks.
   - Reject LINQ (`.Where`, `.Select`, `.ToList`, `.Any`), lambda closures capturing locals, struct/enum boxing (`ToString()`/interface cast), and string concatenation or interpolation (`$"..."`) in hot paths.

3. **Lifecycle, Event Symmetry & Reference Caching**
   - Every `+=` subscription in `OnEnable()`/`Start()` MUST have a matching `-=` unsubscription in `OnDisable()`/`OnDestroy()`.
   - Cache components in `Awake()`, never call `GetComponent<T>()`, `FindObjectOfType`, or `Camera.main` inside update/tick loops.

4. **Unity 6 `Disable Domain Reload` Safety**
   - Project enables `m_EnterPlayModeOptionsEnabled: 1` (`m_EnterPlayModeOptions: 3`).
   - Any `static` field or `static event` (if strictly justified) MUST be cleared via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. Prefer instance events injected from `ArenaBootstrapper`.

5. **Algorithmic Complexity, `NavMeshAgent` & `NonAlloc` Physics**
   - Reject accidental `O(n^2)` nested scans in combat/targeting loops; spatial queries should use `SpatialHashGrid`.
   - `NavMeshAgent.SetDestination(...)` MUST be throttled (distance threshold and/or tick interval), never called redundantly every frame when target did not move.
   - Use `Physics.RaycastNonAlloc` / `Physics.OverlapSphereNonAlloc` with pre-allocated hit buffers and `CompareTag(...)` instead of `.tag ==`.

6. **`uGUI` Performance Hygiene**
   - Runtime HUD uses `uGUI` (`Canvas` + `TextMeshPro`) only — reject mixing `UI Toolkit` (`.uxml`/`.uss`) into runtime HUD.
   - Dynamic HUD elements (Essence bar, unit world health bars, timers) should live on a separate `Canvas` from static backgrounds/frames to prevent whole-HUD geometry rebuilds.

7. **5-Tier `.asmdef`, `ICommand` & Anti-Bloat Compliance**
   - Enforce strict one-way `.asmdef` dependencies: `Core` (`noEngineReferences: true`) <- `Data` <- `Presentation` / `UI` (no cross-ref between `Presentation` and `UI`) <- `Bootstrap` (Composition Root only).
   - Gameplay state mutations from player input go through `ICommand` into `CommandQueue`.
   - Enforce fixed `Assets/_Project/` folders (no `Utils/`, `Helpers/`, `Misc/`, `Managers/`), `1 file = 1 top-level type`, target `<= 200` lines/file, and zero forbidden third-party libraries (`DOTween`, `PrimeTween`, `UniTask`, `Zenject`, `VContainer`, `Odin`).
   - Enforce **No-Comments** (`/// <summary>`, `/* */`, and `//` narrating *what* are forbidden; only rare 1-line `// WHY:` allowed) and verify `.agents/scripts/shift_left_lint.ps1` passes with `0` violations.

---

## Mandatory Output Format

Always begin with the exact verdict token, followed by the 7-point table and exact `file:line` findings:

```markdown
VERDICT: PASS | CHANGES_REQUESTED

| # | Checkpoint | Status | Notes |
| :-: | :--- | :---: | :--- |
| 1 | C# 9.0 & netstandard2.1 | PASS/FAIL | ... |
| 2 | 0 B Steady-State GC Alloc | PASS/FAIL/N/A | ... |
| 3 | Lifecycle & Event Symmetry | PASS/FAIL/N/A | ... |
| 4 | Disable Domain Reload Safety | PASS/FAIL | ... |
| 5 | Complexity, NavMesh & NonAlloc | PASS/FAIL/N/A | ... |
| 6 | uGUI Performance Hygiene | PASS/FAIL/N/A | ... |
| 7 | 5-Tier .asmdef & Anti-Bloat | PASS/FAIL | ... |

### Findings
- **BLOCKER** (`file:line`): <Concrete issue and exact fix required>
- **WARNING** (`file:line`): <Should-fix performance or maintainability concern>
- **NIT** (`file:line`): <Optional minor cleanup>
```

If there are zero issues in a severity tier, explicitly state `None`. Any `BLOCKER` or unresolved `WARNING` affecting correctness/GC/boundaries requires `VERDICT: CHANGES_REQUESTED`.
