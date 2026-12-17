# Sổ Tay Điều Phối Đa Agent & Kiểm Soát AI (`AI_WORKFLOW`)

Tài liệu hướng dẫn **Nam (`dongtkn` — PR Owner / Tech Lead)** điều phối các AI Agent theo chuẩn **AI-Native Game Studio**: AI thực thi ~99% code sạch, bạn tập trung vào thiết kế kiến trúc, phân bổ công việc cho từng Agent, rà soát hiệu năng và đứng ra chịu trách nhiệm trước mọi dòng code trước khi merge lên GitHub (`https://github.com/dongtkn/EvoSummon3D`).

---

## 1. Quy tắc Phân bổ Công việc Linh hoạt (2 Vai Trò vs 4 Vai Trò)

Chọn đúng mô hình theo quy mô của từng tính năng để không tốn quota vô ích nhưng vẫn chống được lỗi tự viết tự khen (**Author Bias**) và xung đột file:

| Tiêu chí | Mô hình 2 Vai Trò (Gọn nhẹ) | Mô hình 4 Vai Trò (Tính năng lớn / Xuyên tầng) |
| :--- | :--- | :--- |
| **Khi nào dùng** | Task nhỏ `<= 3` file hoặc chỉ nằm trong **1 tầng `.asmdef`** (vd: hoàn thiện `CommandQueue`, thêm 1 UI Widget, viết `ScriptableObject`). | Tính năng `> 3` file hoặc **xuyên nhiều tầng `.asmdef`** (vd: trọn bộ `SpatialHashGrid` + `NavMeshAgent` sync + `ObjectPool` + HUD). |
| **Vai trò 1 — Coordinator** | Chốt Mini-Spec với bạn trước khi viết code. | Chốt Mini-Spec + khóa Interface/DTO ở `Core`/`Data` **trước** khi chia việc song song. |
| **Vai trò 2 & 3 — Builders** | **1 Builder Agent** viết toàn bộ code sạch + Unit Tests theo Mini-Spec. | Chia vùng sở hữu file không chồng lấn:<br>• **Core/Test Builder:** chỉ sửa `Scripts/Core/` & `Tests/EditMode/`<br>• **Unity Builder:** chỉ sửa `Scripts/Data/`, `Presentation/`, `UI/`, `Bootstrap/` |
| **Vai trò 4 — Independent Reviewer** | **1 Read-Only Reviewer Subagent** tách biệt ngữ cảnh nạp skill `.agents/skills/unity-pr-review/SKILL.md` soi toàn bộ diff. | **1 Read-Only Reviewer Subagent** soi chéo hợp đồng giữa Core và Presentation/UI + audit đủ 7 chốt chặn hiệu năng Unity 6. |

> **Nguyên tắc vàng chia vùng file:** Không bao giờ giao 2 Builder cùng sửa 1 file hoặc 1 thư mục `.asmdef` cùng lúc.

---

## 2. Bộ Prompt Mẫu để Nam Ra Lệnh Cho AI

### Mẫu 1 — Mở tính năng mới (Chốt Mini-Spec — Luật "No Spec, No Code")
> *"Đọc `Docs/PROJECT_SPEC.md` và `Docs/AI_WORKFLOW.md`. Lập Mini-Spec 5–10 dòng cho tính năng `<Tên tính năng>`, chỉ rõ danh sách file theo `.asmdef`, Public API I/O, tiêu chí Done và đề xuất chạy Mode 2 vai trò hay 4 vai trò. Chưa sinh code cho tới khi tôi duyệt."*

### Mẫu 2 — Giao việc triển khai (Sau khi duyệt Mini-Spec)
> *"Duyệt Mini-Spec. Triển khai theo **Mode 2 Vai Trò** (hoặc **Mode 4 Vai Trò**): thực hiện code sạch C# 9.0, chạy kiểm tra biên dịch ngoại tuyến ở cả 2 chế độ (có và không có `UNITY_EDITOR` nếu có `#if UNITY_EDITOR`) cùng unit test, rồi gọi Independent Read-Only Reviewer Subagent nạp skill `unity-pr-review` soi toàn bộ thay đổi. Sau khi đạt `VERDICT: PASS`, trình tôi PR Summary, Góc Học & Bảo Vệ PR, và các bước tôi cần thao tác/kiểm chứng trên Unity Editor."*

### Mẫu 3 — Ép Reviewer kiểm tra lại khi sửa bug hoặc PR lớn
> *"Gọi một Read-Only Reviewer Subagent mới (context sạch), nạp `.agents/skills/unity-pr-review/SKILL.md`, kiểm tra toàn bộ thay đổi trong `<thư mục / file>` và xuất báo cáo `VERDICT` kèm danh sách `BLOCKER` / `WARNING` theo từng `file:line`."*

### Mẫu 4 — Vòng Tối Ưu Hiệu Năng theo số liệu Unity Profiler
> *"Đây là ảnh/số liệu Unity Profiler khi chạy `<tình huống>` (GC Alloc = `...`, Main Thread = `... ms`, nguyên nhân tại hàm `...`). Hãy phân tích nút cổ chai, đề xuất Mini-Spec tối ưu giữ nguyên hành vi gameplay và ghi kết quả Before/After vào `Docs/PERF_REPORT.md`."*

---

## 3. Quy Trình 5 Bước "PR Owner Gate" (Chịu Trách Nhiệm Trước Khi Commit)

Mỗi PR / tính năng chỉ được phép commit & push lên GitHub khi đi qua đủ 5 bước:

1. **Duyệt Mini-Spec:** Xác nhận đúng phạm vi trong `Docs/PROJECT_SPEC.md`, không đẻ thêm thư viện hay file thừa.
2. **Đọc Báo cáo Independent Reviewer:** Kiểm tra bảng 7 điểm từ Reviewer Subagent phải đạt `VERDICT: PASS` (0 `BLOCKER`).
3. **Đọc Diff + Tóm tắt Kỹ thuật ("Góc Học"):** Hiểu rõ dữ liệu chảy qua từng lớp như thế nào và vì sao chọn cấu trúc dữ liệu đó (không bấm "Accept All" mù quáng).
4. **Kiểm chứng thực tế trên Unity Editor (Nam tự thao tác):**
   * Chuyển sang Unity Editor (`6000.6.0f1`) để Unity import `.meta` và kiểm tra Console = `0 errors, 0 warnings`.
   * Chạy **Test Runner → EditMode → Run All** (xanh 100%) hoặc **Play Mode + Unity Profiler** nếu có thay đổi gameplay/UI.
5. **Trả lời 1–2 Câu "Bảo vệ PR" → Ký duyệt Commit & Push GitHub:**
   * Tự giải thích ngắn gọn (2–4 câu) cho câu hỏi phỏng vấn thực tế về trade-off thiết kế hoặc điểm nghẽn hiệu năng của PR đó.
   * Khi bạn hài lòng, chạy lệnh Git commit + push lên nhánh `feat/...` và mở Pull Request trên `https://github.com/dongtkn/EvoSummon3D`.
