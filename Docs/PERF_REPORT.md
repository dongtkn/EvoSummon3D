# Báo Cáo Ngân Sách Hiệu Năng & Thực Nghiệm (`PERF_REPORT`)

Tài liệu khóa chuẩn ngân sách hiệu năng (Performance Budgets) và lưu giữ bằng chứng đo đạc thực nghiệm cho **EvoSummon3D** (sử dụng trực tiếp trong README/CV cho kỳ OJT tháng 01/2027).

---

## 1. Ngân Sách Hiệu Năng Khóa Cứng (Locked Performance Budgets)

| Chỉ số | Mục tiêu bắt buộc (Target Budget) | Cách kiểm chứng |
| :--- | :--- | :--- |
| **Steady-State Combat GC Alloc** | **`0 B / frame`** và **`0 B / tick`** (sau giai đoạn warmup/pool prewarm) | Unity Profiler (`GC.Alloc` column trong CPU Usage) + EditMode code audit |
| **Main Thread Frame Time (PC Editor / Standalone)** | **`< 8.3 ms`** (`>= 120 FPS` khi Stress-Test) | Unity Profiler CPU Usage Timeline |
| **Main Thread Frame Time (WebGL Build)** | **`< 16.6 ms`** (`>= 60 FPS` ổn định trên trình duyệt) | Browser DevTools / Unity Profiler WebGL target |
| **NavMeshAgent Repath Frequency** | Có **threshold khoảng cách & tick cooldown** (không gọi `SetDestination` dư thừa mỗi frame) | Code review (`unity-pr-review` #5) + Profiler `AI.NavMesh` |
| **uGUI Canvas Rebuild Isolation** | Tách tối thiểu **Static Canvas** (khung/nền) và **Dynamic Canvas** (Essence, thanh máu, tay bài) | Code/Scene review (`unity-pr-review` #6) + Profiler `UI` markers |

---

## 2. Benchmark #1 (Sprint 1 — Đã đo): `SpatialHashGrid` `O(1)` vs Quét lồng `O(n^2)`

*Mục tiêu: Chứng minh chênh lệch thời gian tìm mục tiêu gần nhất ở mức EditMode thuần C# (`cellSize = 2.5f`, `maxRadius = 6.0f`, sân `[-24..24] x [-14..14]`, seed `42`, 10 warmup ticks + 100 timed ticks) khi số lượng đơn vị tăng lên `200` và `500`.*

| Kịch bản đo | Số lượng đơn vị (`N`) | Naive `O(n^2)` Scan (ms / tick) | `SpatialHashGrid` `O(1)` Lookup (ms / tick) | GC Alloc / tick | Hệ số cải thiện |
| :--- | :-: | :-: | :-: | :-: | :-: |
| Stress Combat Nhỏ | `200` | `0.2180 ms` | `0.1819 ms` | `0 B` *(đã đo `N = 500`)* | **`1.20x`** |
| Stress Combat Lớn | `500` | `1.2718 ms` | `0.6451 ms` | **`0 B`** | **`1.97x`** |

> **Ghi chú môi trường đo (`SpatialHashGridBenchmarkTests.cs`):** Đo trên bản build ngoại tuyến C# 9.0 (`Debug` / .NET 10 SDK + `Stopwatch`) và khóa `0 B` heap allocation sau warmup bằng `GC.GetAllocatedBytesForCurrentThread()`. Khi chuyển sang Unity `6000.6.0f1` Editor Test Runner (`#if UNITY_EDITOR`), bài test tự động sử dụng `UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory()`. Lưu ý ở `N = 200` và `500` trên vùng `48 x 28` với `maxRadius = 6.0f` (`cellSize = 2.5f`), mỗi đơn vị quét `5 x 5 = 25` ô lân cận — chi phí `SpatialHashGrid` tăng tuyến tính `O(N)` trong khi Naive tăng bậc hai `O(N^2)`.

---

## 3. Benchmark #2 (Sprint 3 — Dự kiến): PlayMode Stress-Test (`60–100` Đơn vị + Đạn 3D)

*Mục tiêu: Chụp ảnh Unity Profiler thực tế khi bấm nút Stress-Test `60–100` đơn vị giao tranh liên tục kèm hiệu ứng tiến hóa và đạn từ `ObjectPool<T>`.*

| Hạng mục đo Unity Profiler | Trước tối ưu (Baseline / Không Pool) | Sau tối ưu (Pool + SpatialGrid + Throttled NavMesh + Split Canvas) | Trạng thái |
| :--- | :-: | :-: | :-: |
| **GC.Alloc / Frame (Steady-State)** | *Chưa tách pool* | **`0 B`** *(xác nhận ở `SteadyStateCombatTick_AllocatesZeroBytes` trên Unity Editor)* | **Đạt** |
| **CPU Frame Time (`60` Unit PlayMode)** | *—* | **`0.3138 ms`** (`FrameTimingManager`, `< 8.3 ms` PC & `< 16.6 ms` WebGL) | **Đạt** |
| **CPU Frame Time (`+40` Stress Wave)** | *—* | **`0.6480 ms`** (`FrameTimingManager`, `< 8.3 ms` PC & `< 16.6 ms` WebGL) | **Đạt** |
| **Console Errors / Warnings** | *—* | **`0` errors, `0` warnings** khi chạy Stress-Test | **Đạt** |
| **Ảnh chụp Game View** | — | [stress_test_60_units.png](Images/stress_test_60_units.png) & [stress_test_100_units.png](Images/stress_test_100_units.png) | **Đã xác nhận** |

> **Ghi chú Sprint 4:** Đã đo lại trực tiếp qua `unityMCP` `FrameTimingManager` trong Unity Editor `6000.6.0f1` (`0.3138 ms` ở `64` unit active, `0.6480 ms` ở đợt `+40` tiếp theo). `GC.Alloc` của vòng lặp Core được khóa `0 B` tại `SteadyStateCombatTick_AllocatesZeroBytes` (`52/52` EditMode tests).
