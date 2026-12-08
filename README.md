# Purrfect Blocks

Game mobile Cozy Casual Puzzle: cơ chế lấy cảm hứng từ Block Blast, nhân vật là những chú mèo mũm mĩm, mềm như đồ chơi plush, sống trong một căn phòng diorama thu nhỏ. Thiết kế, nhân vật, UI và âm thanh đều là bản gốc; không dùng asset hay source của game tham chiếu.

- Engine: Unity 6000.3.16f1 (Unity 6.3 LTS, đã cài sẵn trên máy), URP, C#
- Nền tảng: Android, iOS. Màn dọc, tham chiếu 1080×1920, 60 FPS (máy yếu: 30 FPS ổn định)
- Gameplay là lưới 2D 8×8 thuần C#. Hiển thị là stylized 3D. Hai phần này tách hoàn toàn.
- Offline hoàn toàn cho Classic Mode.

## Trạng thái

| Mục | Giá trị |
|---|---|
| Phase hiện tại | **Phase 0, Project Planning: chờ phê duyệt** |
| Unity project | Chưa tạo (tạo ở Phase 1 sau khi Phase 0 được duyệt) |
| Code game | Chưa có. Phase 0 chỉ có tài liệu và một script kiểm chứng thiết kế |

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
| [CHANGELOG.md](CHANGELOG.md) | Lịch sử thay đổi |
| [AGENTS.md](AGENTS.md) | Quy tắc cho AI coding assistant |

Wireframe màn gameplay: [Docs/concepts/gameplay-screen-wireframe.svg](Docs/concepts/gameplay-screen-wireframe.svg)
Script kiểm chứng thiết kế: [Tools/phase0/shape_library_check.py](Tools/phase0/shape_library_check.py)

## Cần bạn quyết định để đóng Phase 0

Danh sách đầy đủ ở cuối [ROADMAP.md](Docs/ROADMAP.md#quyết-định-cần-phê-duyệt). Ba việc quan trọng nhất:

1. Duyệt hướng tạo model: sinh thân mèo theo footprint bằng SDF trong Blender (free), thay vì sculpt tay từng hình.
2. Duyệt luật combo mặc định và các con số điểm (đều chỉnh được qua ScriptableObject).
3. Chọn thiết bị tham chiếu để benchmark. Máy Linux này build được Android; iOS cần macOS.
