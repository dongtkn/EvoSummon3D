# Kiến Trúc Kỹ Thuật Dự Án `EvoSummon3D`

Tài liệu thiết kế kỹ thuật (Technical Design Document) cho Vertical Slice của **EvoSummon3D** (`https://github.com/dongtkn/EvoSummon3D`) — đồng bộ trực tiếp với [PROJECT_SPEC.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/PROJECT_SPEC.md), [AI_WORKFLOW.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/AI_WORKFLOW.md) và [PERF_REPORT.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/PERF_REPORT.md).

---

## 1. Tổng Quan Gameplay Vertical Slice (Hard Scope)

* **Thể loại**: Tactical Card Summoner & Real-Time Evolution 3D.
* **Góc nhìn & Sân đấu (`SCN_ArenaVerticalSlice.unity`)**: Camera Top-Down nghiêng `50°` cố định nhìn xuống đấu trường 3D 2 làn (*Player Nexus vs Enemy Bot Wave*).
* **Vòng lặp trận đấu (2–3 phút/trận)**:
  1. Năng lượng (**Essence**) hồi liên tục theo `Tick` mô phỏng cố định.
  2. Người chơi rút bài từ bộ bài xoay vòng (`Deck → Hand 4 lá → Discard`) và kéo thả thẻ từ HUD `uGUI` xuống sân 3D qua `Physics.RaycastNonAlloc`:
     * **3 Thẻ Triệu Hồi (`Summon`):** `Vanguard` (cận chiến chắn đường), `Ranger` (bắn đạn 3D tầm xa), `Arcanist` (tấn công AoE).
     * **3 Thẻ Tiến Hóa (`EvolutionCatalyst`):** `Flame`, `Frost`, `Storm` — thả trực tiếp lên một đơn vị đang chiến đấu để tiến hóa nhánh **`T1 → T2 → T3`** qua `EvolutionGraphSO` ngay giữa trận đấu.
  3. Kết thúc bằng luồng **Win / Lose / Restart** an toàn dưới chế độ `Disable Domain Reload` + chế độ Stress-Test `60–100` đơn vị đo Profiler.

---

## 2. Kiến Trúc 5 Tầng Runtime + Hybrid Engine/Core & Ranh Giới `.asmdef`

Sử dụng **Unity Assembly Definitions (`.asmdef`)** để trình biên dịch ép buộc phụ thuộc một chiều:

```text
                    +-------------------------------+
                    |    EvoSummon.Tests.EditMode   |  (Editor NUnit + Benchmarks)
                    +---------------+---------------+
                                    | references (Core, Data)
                                    v
+-----------------------------------------------------------------------+
|                       EvoSummon.Bootstrap                             |
|    (Composition Root mỏng: chỉ chứa ArenaBootstrapper.cs nối tầng)    |
+-------+---------------------------+---------------------------+-------+
        |                           |                           |
        v                           |                           v
+-------+------------------+        |        +------------------+-------+
|  EvoSummon.Presentation  |        |        |       EvoSummon.UI       |
| (3D, NavMeshAgent, Pool, |        |        |  (uGUI Static/Dynamic    |
|  RaycastNonAlloc, VFX)   |        |        |   Canvas + TMP, no Pres) |
+-------+------------------+        |        +------------------+-------+
        |                           |                           |
        +---------------------------+---------------------------+
                                    | references
                                    v
                    +---------------+---------------+
                    |        EvoSummon.Data         |
                    |  (ScriptableObjects, Enums,   |
                    |      EvolutionGraphSO)        |
                    +---------------+---------------+
                                    | references
                                    v
                    +---------------+---------------+
                    |        EvoSummon.Core         |
                    | (100% Pure C#, NO UnityEngine)|
                    | CommandQueue, FSM, Grid, Deck |
                    +-------------------------------+
```

### Quyền hạn từng tầng & Cơ chế Hybrid
1. **`EvoSummon.Core`** (`noEngineReferences: true`):
   * Thuần C# 9.0 (`netstandard2.1`), **Nguồn sự thật duy nhất (Single Source of Truth)** cho mọi luật chơi: `CommandQueue`, `FiniteStateMachine`, `SpatialHashGrid`, `DeckSystem`, `StatModifier`, `EvolutionResolver`.
   * Tọa độ logic được đồng bộ qua `SimVector2` để chạy EditMode Unit Test & Benchmark độc lập khỏi `MonoBehaviour`.
2. **`EvoSummon.Data`**:
   * Chứa `ScriptableObject` và `Enum` dữ liệu tĩnh (`CardEnums`, `CardDefinitionSO`, `UnitStatsSO`, `EvolutionGraphSO`).
3. **`EvoSummon.Presentation`**:
   * Dùng **`NavMeshSurface` + `NavMeshAgent`** (`Unity.AI.Navigation`) có repath throttle để di chuyển và tránh va chạm trên sân 3D; đồng bộ `(x, z)` vào `Core` mỗi `Tick` và nhận lệnh đích đến/mục tiêu từ `Core`.
   * Dùng `Physics.RaycastNonAlloc` cho thả thẻ xuống sân, `ObjectPool<T>` tái sử dụng thực thể/đạn/VFX (`0 B/frame` GC Alloc), và `SimulationTickerBehaviour` phát nhịp `Tick`.
4. **`EvoSummon.UI`**:
   * Dùng **100% `uGUI` (`UnityEngine.UI`) + `TextMeshPro`** (`Unity.TextMeshPro`), tách riêng Static Canvas và Dynamic Canvas để tránh rebuild toàn bộ HUD. Không tham chiếu `Presentation` và không sửa trực tiếp trạng thái Core.
5. **`EvoSummon.Bootstrap`**:
   * Điểm khởi tạo duy nhất của Scene (`ArenaBootstrapper.cs`), khởi tạo các hệ thống Core và tiêm phụ thuộc sang `Presentation` và `UI`.

---

## 3. Quy Trình AI-First 99% & 7 Điểm Audit (Skill `unity-pr-review`)

* **AI thực thi 99% code sạch** dưới cơ chế điều phối linh hoạt (**Mode 2 Vai Trò** cho task nhỏ / **Mode 4 Vai Trò** cho tính năng lớn).
* **Independent Read-Only Reviewer Subagent** bắt buộc kiểm tra mọi thay đổi theo skill `.agents/skills/unity-pr-review/SKILL.md` qua đủ **7 chốt chặn Unity 6**:

| # | Hạng mục kiểm tra (`unity-pr-review`) | Tiêu chuẩn bắt buộc |
| :-: | :--- | :--- |
| **1** | **C# 9.0 & `netstandard2.1`** | Block-scoped namespace, `using` tường minh, không dùng cú pháp C# 10+. |
| **2** | **`0 B` Steady-State GC Alloc** | Không `new`, LINQ, closure, boxing hay nội suy chuỗi `$"..."` trong `Update`/`FixedUpdate`/`LateUpdate`/`ProcessTick`. |
| **3** | **Lifecycle & Event Hygiene** | Mọi `+=` ở `OnEnable`/`Start` đều có `-=` tương xứng; cache component trong `Awake()`. |
| **4** | **An toàn `Disable Domain Reload`** | Project bật `m_EnterPlayModeOptionsEnabled: 1` (`3`). Mọi `static` field/`event` bắt buộc reset bằng `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. |
| **5** | **Độ phức tạp, `NavMesh` & `NonAlloc`** | Tránh quét lồng `O(n^2)`; `NavMeshAgent.SetDestination` phải có throttle/cooldown; dùng `RaycastNonAlloc` và `CompareTag(...)`. |
| **6** | **`uGUI` Performance Hygiene** | Tách Static Canvas vs Dynamic Canvas để tránh full-HUD rebuild; không trộn `UI Toolkit`. |
| **7** | **Ranh giới 5 tầng & Anti-Bloat** | Tuân thủ đúng `.asmdef`, `<= 200` dòng/file, đúng cây thư mục/tiền tố trong [PROJECT_SPEC.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/PROJECT_SPEC.md). |

---

## 4. Lộ Trình Triển Khai

* **Sprint 0 (Hiện tại — AI-Native Charter, Kiến trúc 5 tầng & `CommandQueue`):**
  * Chốt `PROJECT_SPEC.md`, `AI_WORKFLOW.md`, `PERF_REPORT.md`, skill `unity-pr-review`, triển khai `CommandQueue.cs` + kiểm duyệt qua Independent Reviewer Subagent + 7/7 EditMode tests + đưa lên GitHub.
* **Sprint 1 (Thực thể 3D, NavMesh, SpatialHashGrid & Benchmark):**
  * **Mode 4 Vai Trò:** `FiniteStateMachine`, `SpatialHashGrid`, `ObjectPool<T>`, Arena 3D URP, `NavMeshSurface`/`NavMeshAgent` sync (throttled), Camera Top-Down `50°`, `UnitView`, + **EditMode Benchmark `SpatialHashGrid` vs `O(n^2)` (`200–500` đơn vị)** ghi vào `PERF_REPORT.md`.
* **Sprint 2 (Thẻ bài, Tiến hóa & HUD uGUI tách Canvas):**
  * **Mode 4 Vai Trò:** `DeckSystem`, `EvolutionResolver`/`StatModifier`, `CardDefinitionSO`, `EvolutionGraphSO`, Input `RaycastNonAlloc`, `uGUI` Hand/Essence HUD tách Static/Dynamic Canvas, Win/Lose/Restart.
* **Sprint 3 (Stress-Test, Unity Profiler & WebGL Build):**
  * Stress-Test `60–100` đơn vị + đạn bắn, chụp ảnh Unity Profiler (`0 B` GC Alloc, `< 8.3ms` PC / `< 16.6ms` WebGL) hoàn thiện `Docs/PERF_REPORT.md` + Build WebGL triển khai portfolio OJT.
