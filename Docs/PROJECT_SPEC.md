# Hợp Đồng Kỹ Thuật & Khóa Phạm Vi Dự Án `EvoSummon3D` (`PROJECT_SPEC`)

Tài liệu quy ước chính thức (Spec-Driven Engineering Charter) giữa **Nam (`dongtkn` — Project Owner / PR Owner)** và **Đội ngũ AI Agents** tại repo `https://github.com/dongtkn/EvoSummon3D`. Mọi tính năng, phân công Agent và dòng code bắt buộc tuân thủ 6 điều khoản dưới đây.

---

## Điều 1 — Khóa Phạm Vi Sản Phẩm (Hard Scope & Out-of-Scope Freeze)

Mục tiêu: Hoàn thành bản **Vertical Slice 3D chơi được, test xanh 100%, đạt ngân sách hiệu năng trên Unity Profiler và build WebGL** cho hồ sơ OJT tháng 01/2027.

### 1.1. In-Scope (Bắt buộc hoàn thành)
* **Arena 3D 2 làn (`SCN_ArenaVerticalSlice.unity`):**
  * Góc nhìn Camera Top-Down nghiêng `50°` cố định.
  * 2 công trình mục tiêu: **Player Nexus** vs **Enemy Nexus + Enemy Bot Wave Spawner**.
* **Hệ thống Thẻ & Tiến hóa (6 lá cố định, khay bài xoay vòng 4 lá `Deck → Hand → Discard`):**
  * **3 thẻ Triệu hồi Bậc 1 (`Summon`):** `Vanguard` (cận chiến chắn đường), `Ranger` (bắn đạn 3D tầm xa), `Arcanist` (tấn công AoE).
  * **3 thẻ Tiến hóa Nguyên tố (`EvolutionCatalyst`):** `Flame`, `Frost`, `Storm` — thả trực tiếp lên đơn vị đang chiến đấu để tiến hóa theo nhánh **`T1 → T2 → T3`** qua `EvolutionGraphSO`.
* **Vòng lặp trận đấu & Stress-Test:** Hồi Essence theo `Tick`, kéo-thả thẻ từ HUD `uGUI` xuống sân 3D, Win / Lose / Restart an toàn dưới `Disable Domain Reload`, cộng nút Stress-Test `60–100` đơn vị phục vụ chụp Unity Profiler.
* **Chất lượng kiểm chứng:** 100% EditMode Unit Tests đạt Xanh, Benchmark `SpatialHashGrid` vs `O(n^2)` ở `200–500` đơn vị, số liệu Profiler đạt chuẩn trong [PERF_REPORT.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/PERF_REPORT.md), và 1 bản build **WebGL**.

### 1.2. Out-of-Scope (CẤM tự ý đẻ thêm trong bản Vertical Slice)
* Không làm Online Multiplayer networking/transport (chỉ giữ nền tảng `ICommand` / `CommandQueue` tất định).
* Không làm Menu xây bộ bài (Deck Builder), Shop, Gacha, Inventory hay Save/Load phức tạp.
* Không gắn xương (rigged humanoid animation) — dùng hình khối Low-poly 3D kết hợp Material/Shader/VFX URP rõ nét.
* Không làm hệ thống Audio Mixer đa lớp hay Localization trước khi vòng lặp chính + Profiler + WebGL hoàn tất.

---

## Điều 2 — Danh Sách Công Nghệ & Ngân Sách Hiệu Năng (Tech Whitelist & Perf Budget)

| Nhóm | Được phép dùng (Whitelist — Unity 6 Built-in) | Cấm dùng (Blacklist) |
| :--- | :--- | :--- |
| **Render** | `Universal RP (17.6.0)` | Built-in RP, HDRP, custom render graph phức tạp ngoài Spec |
| **Input** | `New Input System (1.20.0)` | Legacy `UnityEngine.Input` (`Input.GetKey`, `Input.mousePosition`) |
| **Navigation & Physics** | `AI Navigation (2.0.14)` (`NavMeshSurface`, `NavMeshAgent` có throttle) & `Physics.RaycastNonAlloc` / `OverlapSphereNonAlloc` | `RaycastAll` / `OverlapSphere` cấp phát mảng mỗi frame; gọi `SetDestination` dư thừa mỗi frame |
| **UI** | `uGUI (2.6.0)` (`Canvas` tách Static/Dynamic + `TextMeshPro`) | Trộn `UI Toolkit` (`.uxml`/`.uss`) vào HUD runtime, `IMGUI`, nhồi Static & Dynamic chung 1 Canvas |
| **Testing** | `Unity Test Framework (1.8.0)` (NUnit EditMode) | — |
| **Thư viện ngoài** | **Không dùng bất kỳ gói bên thứ 3 nào** | `DOTween`, `PrimeTween`, `UniTask`, `Zenject`, `VContainer`, `Odin`, `Newtonsoft` cho gameplay |

### Ngân sách Hiệu năng Khóa cứng (Chi tiết tại [PERF_REPORT.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/PERF_REPORT.md))
* **Steady-State Combat GC Alloc:** `0 B / frame` và `0 B / tick`.
* **Main Thread Frame Time:** `< 8.3 ms` trên PC (`>= 120 FPS`) và `< 16.6 ms` trên WebGL (`>= 60 FPS`).

---

## Điều 3 — Phân Quyền Di Chuyển & Luật Chơi (Hybrid Engine + Pure C# Core)

1. **`EvoSummon.Presentation` (Unity Engine Native):**
   * Chịu trách nhiệm di chuyển, bám mặt sàn và tránh va chạm giữa các đơn vị 3D bằng **`NavMeshSurface` + `NavMeshAgent`** (có ngưỡng distance/tick throttle).
   * Xử lý chiếu tia thả thẻ từ con trỏ xuống sân/quái bằng **`Physics.RaycastNonAlloc` + LayerMask**.
2. **`EvoSummon.Core` (`noEngineReferences: true` — Nguồn sự thật duy nhất / Single Source of Truth):**
   * Giữ toàn bộ luật chơi và trạng thái tất định: `CommandQueue`, `FiniteStateMachine`, `SpatialHashGrid`, sát thương, tầm đánh, hồi Essence, xoay vòng Deck, cây tiến hóa.
   * Mỗi `Tick` mô phỏng, `Presentation` đồng bộ tọa độ `(x, z)` hiện tại của agent vào `Core` thông qua `SimVector2`; `Core` ra quyết định mục tiêu/trạng thái rồi đẩy ngược lệnh/đích đến cho `NavMeshAgent`.

---

## Điều 4 — Cây Thư Mục Cố Định, Tiền Tố Asset & Chuẩn Code C# 9.0

### 4.1. Cây thư mục cố định dưới `Assets/_Project/`
```text
Assets/_Project/
├── Art/
│   ├── Materials/          # MAT_*.mat
│   ├── Meshes/             # MESH_*
│   ├── Shaders/            # SH_*
│   └── Sprites/            # SPR_*
├── Prefabs/
│   ├── Arena/              # PF_Arena*, PF_Nexus*
│   ├── Projectiles/        # PF_Proj_*
│   ├── UI/                 # PF_CardView*, PF_HealthBar*
│   ├── Units/              # PF_Unit_*
│   └── VFX/                # PF_Vfx_*
├── Scenes/                 # SCN_ArenaVerticalSlice.unity
├── ScriptableObjects/
│   ├── Cards/              # SO_Card_*
│   ├── Evolution/          # SO_EvoGraph_*
│   ├── Units/              # SO_Unit_*
│   └── Waves/              # SO_Wave_*
├── Scripts/
│   ├── Bootstrap/          # EvoSummon.Bootstrap.asmdef (Composition Root)
│   ├── Core/               # EvoSummon.Core.asmdef (Pure C#, noEngineReferences: true)
│   ├── Data/               # EvoSummon.Data.asmdef (ScriptableObjects & Enums)
│   ├── Presentation/       # EvoSummon.Presentation.asmdef (3D, NavMesh, Pool, Input)
│   └── UI/                 # EvoSummon.UI.asmdef (uGUI Canvas + TextMeshPro)
└── Tests/
    └── EditMode/           # EvoSummon.Tests.EditMode.asmdef (NUnit Tests)
```
* **CẤM tạo** các thư mục mơ hồ như `Utils/`, `Helpers/`, `Misc/`, `Managers/`, `Common/` nếu không nằm trong Mini-Spec được duyệt.

### 4.2. Chuẩn Code C# 9.0 (`netstandard2.1`)
* **Bắt buộc C# 9.0:** Namespace dạng block (`namespace EvoSummon.Core.Commands { ... }`), `using` tường minh. Tuyệt đối **không** dùng file-scoped namespace, `global using`, `record struct`, `[]` collection expression.
* **Kích thước & Tách file:** `1 file = 1 top-level type` (ngoại lệ: nhóm enum ngắn cùng chủ đề hoặc private test helper bên trong file test); mục tiêu **`<= 200` dòng/file**.
* **Đặt tên:** `_camelCase` cho private field, `PascalCase` cho public property/method/class, `IPascalCase` cho interface, `*SO.cs` cho ScriptableObject, `*View.cs` / `*Behaviour.cs` cho MonoBehaviour. Cấm tạo God Class hoặc Singleton tùy tiện.
* **An toàn Disable Domain Reload:** Mọi `static` field hoặc `static event` (nếu buộc phải có) phải reset trong `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

---

## Điều 5 — Mô Hình AI-First 99%, Điều Phối Đa Agent & Trách Nhiệm PR Owner

Quy trình vận hành chi tiết nằm tại [AI_WORKFLOW.md](file:///e:/GameDeveloper/Unity/Projects/EvoSummon/Docs/AI_WORKFLOW.md) và bộ kiểm duyệt tự động tại `.agents/skills/unity-pr-review/SKILL.md`:

1. **AI viết ~99% code sạch trên cả 5 tầng `.asmdef`** (tuyệt đối không cài bẫy lỗi cố tình).
2. **Điều phối đa Agent linh hoạt theo quy mô:**
   * **Task nhỏ (`<= 3` file / 1 tầng `.asmdef`):** **Mode 2 Vai Trò** (*Builder + Independent Read-Only Reviewer*).
   * **Tính năng lớn (`> 3` file / xuyên tầng):** **Mode 4 Vai Trò** (*Coordinator chốt Spec & Interface → Core/Test Builder + Unity Presentation/Data/UI Builder chạy song song tách vùng file → Independent Read-Only Reviewer*).
3. **Cổng Kiểm Duyệt Độc Lập Bắt Buộc:** Mọi thay đổi đều phải qua một Read-Only Reviewer Subagent mới nạp skill `unity-pr-review` soi đủ **7 chốt chặn Unity 6** và đạt `VERDICT: PASS` (0 `BLOCKER`) trước khi trình Nam.
4. **Quyền & Trách Nhiệm PR Owner (Nam):**
   * Thực hiện trực tiếp mọi thao tác trên Unity Editor (Scene, Inspector, NavMesh Bake, Test Runner, Unity Profiler).
   * Đọc Diff + Tóm tắt Kỹ thuật + **Góc Học & Bảo Vệ PR** (trả lời 1–2 câu hỏi phỏng vấn thực tế cho các hệ thống lõi như `CommandQueue`, `FSM`, `SpatialHashGrid`, `ObjectPool<T>`, `DeckSystem`/`EvolutionResolver`) trước khi ký duyệt commit & đẩy lên GitHub.

---

## Điều 6 — Luật "No Spec, No Code" & Mẫu Mini-Spec (5–10 Dòng)

Trước khi tạo hoặc sửa bất kỳ code tính năng mới nào, AI **bắt buộc** trình bày **Mini-Spec** theo đúng mẫu dưới đây để Nam xác nhận trước:

```markdown
### Mini-Spec: <Tên tính năng ngắn gọn>
- **Files & .asmdef:** `<Đường dẫn file sẽ tạo/sửa>` (`<Tên asmdef>`)
- **Public API / I/O:** `<Các method/event/SO field chính và kiểu dữ liệu vào-ra>`
- **Điều phối Agent:** Mode 2 Vai Trò | Mode 4 Vai Trò (`<phân vùng sở hữu file nếu chạy song song>`)
- **Tiêu chí Done:** `<Unit tests / Hành vi Unity Editor-PlayMode / Ngân sách GC & Profiler>`
```
Chưa có sự đồng ý của Nam cho Mini-Spec thì tuyệt đối chưa sinh code tính năng.
