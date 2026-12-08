# Kiến Trúc Kỹ Thuật Dự Án `EvoSummon3D`

Tài liệu thiết kế kỹ thuật (Technical Design Document) cho Vertical Slice 3 tuần của **EvoSummon3D** — chuẩn bị nền tảng kỹ sư phần mềm Game cho kỳ OJT tháng 01/2027.

---

## 1. Tổng Quan Gameplay Vertical Slice (Khóa Phạm Vi)

* **Thể loại**: Tactical Card Summoner & Real-Time Evolution 3D.
* **Góc nhìn & Sân đấu**: Camera Top-Down nghiêng `50°` cố định nhìn xuống bàn đấu 3D chia làn chiến thuật (Low-poly + URP Lit/Emissive shader rõ ràng).
* **Vòng lặp trận đấu (2–3 phút/trận)**:
  1. Năng lượng (**Essence**) hồi liên tục theo `Tick` mô phỏng cố định.
  2. Người chơi rút bài từ bộ bài xoay vòng (`Deck → Hand 4 lá → Discard`) và kéo thả thẻ xuống sân 3D qua `Raycast`:
     * **Thẻ Triệu Hồi (Summon Card)**: Triệu hồi 3 chủng đơn vị Bậc 1:
       * `Vanguard`: Cận chiến tuyến đầu, máu cao, chắn đường.
       * `Ranger`: Bắn đạn 3D tầm xa, tốc độ đánh ổn định.
       * `Arcanist`: Tấn công phép thuật diện rộng (AoE).
     * **Thẻ Tiến Hóa (Evolution Catalyst Card)**: Kéo thả trực tiếp lên một đơn vị đang chiến đấu trên sân để kích hoạt tiến hóa tức thì (`Tier 1 → Tier 2 → Tier 3`) theo nhánh nguyên tố (*Flame / Frost / Storm*), thay đổi hình thái 3D và gắn thêm kỹ năng mà không làm ngắt nhịp giao tranh.

---

## 2. Kiến Trúc 4 Tầng & Ranh Giới `.asmdef`

Sử dụng **Unity Assembly Definitions (`.asmdef`)** để trình biên dịch ép buộc ranh giới phụ thuộc một chiều (tầng dưới tuyệt đối không biết tầng trên tồn tại):

```text
                    +-------------------------------+
                    |    EvoSummon.Tests.EditMode   |  (Editor NUnit, < 100ms)
                    +---------------+---------------+
                                    | references
             +----------------------+----------------------+
             |                                             |
             v                                             v
+------------+-------------+                 +-------------+------------+
|  EvoSummon.Presentation  |                 |       EvoSummon.UI       |
|  (3D Views, ObjectPool,  |                 | (Event-Driven HUD, Hand) |
|   Input Raycast, VFX)    |                 |   [Không ref Presentation]|
+------------+-------------+                 +-------------+------------+
             |                                             |
             +----------------------+----------------------+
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

### Quy tắc phụ thuộc bắt buộc
1. **`EvoSummon.Core`** (`noEngineReferences: true`):
   * Thuần C# 9.0 (`netstandard2.1`), hoàn toàn không tham chiếu `UnityEngine`.
   * Tách biệt mô phỏng theo `Tick` rời rạc khỏi tốc độ khung hình (`FPS`) để dễ dàng mở rộng lên **Replay** hoặc **Multiplayer PvP** sau này.
2. **`EvoSummon.Data`**:
   * Chứa `ScriptableObject` và `Enum` dữ liệu tĩnh (chỉ số thẻ bài, cây tiến hóa `EvolutionGraphSO`). Thêm nhánh tiến hóa mới chỉ cần tạo asset data, không sửa code Core.
3. **`EvoSummon.Presentation`**:
   * Chịu trách nhiệm hiển thị thế giới 3D, `ObjectPool<T>` tái sử dụng quái/đạn/VFX với cam kết `0 B/frame` GC Alloc khi giao tranh, và cầu nối `MonoBehaviour` bơm `Tick` vào Core.
4. **`EvoSummon.UI`**:
   * Lắng nghe sự kiện để cập nhật HUD (thanh Essence, khay bài 4 lá, thanh máu 3D). Không tham chiếu chéo sang `EvoSummon.Presentation` và không tự ý sửa trạng thái game — mọi thao tác người chơi đều đóng gói thành `ICommand`.

---

## 3. Tờ Bản Đồ Dò Lỗi — 5 Điểm Review Code Chuẩn Senior

Mọi đoạn code do AI sinh ra ở các tầng `Data`, `Presentation`, `UI` đều phải được **Nam kiểm duyệt qua đúng 5 chốt chặn** trước khi commit:

| # | Hạng mục kiểm tra | Dấu hiệu vi phạm thường gặp | Hậu quả thực tế trong Unity 6 |
| :--- | :--- | :--- | :--- |
| **1** | **Zero Heap / GC Alloc trong vòng lặp nóng** | Dùng `new List/Array`, LINQ (`.Where()`, `.Select()`), lambda closure, boxing, hoặc nối/nội suy chuỗi `$"..."` bên trong `Update()`, `FixedUpdate()`, `LateUpdate()`, `ProcessTick()`. | Tạo rác trên Managed Heap mỗi frame/tick → GC giật khựng hình trên Mobile & WebGL. |
| **2** | **Vòng đời & Rò rỉ Sự kiện (Lifecycle & Event Hygiene)** | Đăng ký `+=` trong `OnEnable()`/`Start()` nhưng quên hủy `-=` trong `OnDisable()`/`OnDestroy()`; gọi `GetComponent()` hoặc `Camera.main` lặp lại trong `Update()`. | Memory leak, NullReferenceException khi object bị hủy/tắt, sụt FPS do tìm component mỗi frame. |
| **3** | **An toàn Fast Enter Play Mode (`Disable Domain Reload`)** | Project đang bật `m_EnterPlayModeOptionsEnabled: 1` (`m_EnterPlayModeOptions: 3`). Khai báo biến `static` hoặc `static event` mà không có hàm reset gắn `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. | Bấm Play lần thứ 2 trở đi bị giữ nguyên dữ liệu rác / subscriber cũ từ lần Play trước (lỗi cực khó tìm). |
| **4** | **Độ phức tạp thuật toán & NonAlloc Physics** | Vòng lặp lồng nhau `O(n^2)` quét toàn bộ đơn vị mỗi frame; dùng `Physics.RaycastAll`/`OverlapSphere` thay vì `...NonAlloc`; so sánh `.tag == "..."` thay vì `CompareTag(...)`. | Tụt frame thảm hại khi số quái và đạn tăng lên. |
| **5** | **Ranh giới Kiến trúc 4 Tầng** | `UI` hoặc `Presentation` tự trừ máu / cộng Mana trực tiếp thay vì gửi `ICommand` vào `CommandQueue`; `Core` kéo vào `UnityEngine`. | Phá vỡ tính tất định (determinism), không thể chạy EditMode Unit Test nhanh. |

---

## 4. Lộ Trình 3 Tuần (4 Sprints)

* **Sprint 0 (Hiện tại — Nền móng & Nhịp Tick)**:
  * Chuẩn hóa Git Flow, `.gitignore`, `.gitattributes`, `UnityYAMLMerge`.
  * Dựng 5 `.asmdef` tách 4 tầng + `EditMode Tests`.
  * **Task Code Tay #1**: Hoàn thiện `CommandQueue` (FIFO, re-entrancy safe, `0 B` GC trong `ProcessTick`) vượt qua 7/7 EditMode Unit Tests.
  * **Task Review Code AI (Cấp độ 1) #1**: Phát hiện & sửa 2 lỗi cài cắm trong `SimulationTickerBehaviour`.
* **Sprint 1 (Mô phỏng Thực thể 3D & Hiệu năng)**:
  * **Code Tay**: `FiniteStateMachine` thuần C# + `SpatialHashGrid` tìm mục tiêu `O(1)`.
  * **AI + Review Cấp độ 1–2**: `ObjectPool<T>` cho Unit/Projectile 3D, Arena 3D URP & Camera Top-Down `50°`.
* **Sprint 2 (Vòng lặp Thẻ bài & Tiến hóa 3D)**:
  * **Code Tay**: `DeckSystem`, `EssenceResource`, `StatModifier` & `EvolutionResolver`.
  * **AI + Review Cấp độ 2**: `CardDefinitionSO`, `EvolutionGraphSO`, Input Raycast kéo-thả thẻ & VFX tiến hóa.
* **Sprint 3 (Đóng gói Portfolio OJT)**:
  * **Review Cấp độ 3**: Duyệt Pull Request tổng hoàn chỉnh không báo trước.
  * Đo đạc bằng **Unity Profiler** (chụp ảnh chứng minh `0 B` GC Alloc lúc giao tranh).
  * Xuất bản **WebGL Build** chơi trực tiếp + cập nhật CV cho kỳ thực tập tháng 01/2027.
