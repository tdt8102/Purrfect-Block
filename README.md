# Purrfect Blocks

Game mobile Cozy Casual Puzzle: cơ chế lấy cảm hứng từ Block Blast, nhân vật là những chú mèo mũm mĩm, mềm như đồ chơi plush, sống trong một căn phòng diorama thu nhỏ. Thiết kế, nhân vật, UI và âm thanh đều là bản gốc; không dùng asset hay source của game tham chiếu.

- Engine: Unity 6000.3.16f1 (Unity 6.3 LTS, đã cài sẵn trên máy), URP, C#
- Nền tảng: Android, iOS. Màn dọc, tham chiếu 1080×1920, 60 FPS (máy yếu: 30 FPS ổn định)
- Gameplay là lưới 2D 8×8 thuần C#. Hiển thị là stylized 3D. Hai phần này tách hoàn toàn.
- Offline hoàn toàn cho Classic Mode.

## Trạng thái

| Mục | Giá trị |
|---|---|
| Phase hiện tại | **Phase 1, Visual PoC: đã dựng xong, chờ duyệt hình ảnh và đo trên thiết bị** ([PHASE1_REPORT.md](Docs/PHASE1_REPORT.md)) |
| Phase 0 | Đã duyệt, tag `phase-0` |
| Unity project | Unity 6000.3.16f1, mở thư mục này bằng Unity Hub; scene `Assets/_Game/Scenes/Phase1_PoC.unity` |

## Tài liệu

| File | Nội dung |
|---|---|
| [GDD.md](Docs/GDD.md) | Thiết kế game chi tiết, luật chơi, điểm, combo, chế độ chơi, UX, concept màn hình |
| [ARCHITECTURE.md](Docs/ARCHITECTURE.md) | Kiến trúc kỹ thuật, các layer, luồng dữ liệu, Partial Cat Clear, Save, RNG |
| [ART_DIRECTION.md](Docs/ART_DIRECTION.md) | Art Direction chính thức, màu, board, môi trường, camera, ánh sáng, UI |
| [MASTER_ART_REFERENCE.md](Docs/MASTER_ART_REFERENCE.md) | Concept màn hình gameplay, quy tắc cho Master Cat, tiêu chí duyệt |
| [CAT_DESIGN_GUIDE.md](Docs/CAT_DESIGN_GUIDE.md) | Cat Shape Library, quy tắc footprint, personality, biểu cảm, giống mèo |
| [ASSET_PRODUCTION_GUIDE.md](Docs/ASSET_PRODUCTION_GUIDE.md) | Giải pháp tạo model mềm, danh sách asset, tối ưu chi phí, pipeline |
| [SHADER_GUIDE.md](Docs/SHADER_GUIDE.md) | Shader mèo, board, shadow, quality tier |
| [ANIMATION_GUIDE.md](Docs/ANIMATION_GUIDE.md) | Hệ squishy: spring, squash/stretch, idle, state animation |
| [ROADMAP.md](Docs/ROADMAP.md) | Các phase, acceptance criteria, **sổ rủi ro kỹ thuật** |
| [TEST_PLAN.md](Docs/TEST_PLAN.md) | Unit test, bot mô phỏng, visual QA |
| [PERFORMANCE_BUDGET.md](Docs/PERFORMANCE_BUDGET.md) | Ngân sách hiệu năng theo preset |
| [PHASE1_REPORT.md](Docs/PHASE1_REPORT.md) | Kết quả Phase 1: số đo, phát hiện, acceptance, việc cần bạn làm |
| [ASSET_LICENSES.md](Docs/ASSET_LICENSES.md) | Nguồn và giấy phép asset ngoài |
| [CHANGELOG.md](CHANGELOG.md) | Lịch sử thay đổi |
| [AGENTS.md](AGENTS.md) | Quy tắc cho AI coding assistant |

Wireframe màn gameplay: [Docs/concepts/gameplay-screen-wireframe.svg](Docs/concepts/gameplay-screen-wireframe.svg)
Script kiểm chứng thiết kế: [Tools/phase0/shape_library_check.py](Tools/phase0/shape_library_check.py)

## Cần bạn quyết định để đóng Phase 1

Chi tiết và bằng chứng ở [PHASE1_REPORT.md](Docs/PHASE1_REPORT.md#6-cần-bạn-làm). Tóm tắt: duyệt hình ảnh Master Cat và chọn góc camera; chạy thử trên điện thoại Android thật (hoặc cho tôi `adb` để đo); test nhận dạng silhouette với ≥ 5 người; duyệt kế hoạch giảm draw call; cho biết có push lên GitHub không.
