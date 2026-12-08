# Changelog

Định dạng theo [Keep a Changelog](https://keepachangelog.com/). Mỗi phase kết thúc bằng một tag.

## [Unreleased]: Phase 1, Visual Proof of Concept

### Added
- Unity 6000.3.16f1 project (URP 17.3, Linear, portrait), asmdefs theo ARCHITECTURE §3. Packages ngoài module mặc định: Input System 1.14.0, URP 17.3.0, Test Framework 1.6.0, uGUI 2.0.0 (đã duyệt ở ADR-07/ADR-01).
- Domain: thư viện 37 shape, `BoardModel` (+bitboard), `GameEngine`, `PlacementValidator` qua `BoardModel.CanPlace`; Utils: `Pcg32`, `SpringFloat`, `ObjectPool`; Gameplay: `PocSession`.
- Bộ sinh mèo (Editor, SDF + Surface Nets) + `FootprintValidator`; shader `PB/CatLit`, `PB/CatFace`, `PB/ContactShadow`, `PB/GhostCells`; 3 tier URP; scene `Phase1_PoC`; HUD; kéo thả; animation squishy.
- 37 test (27 EditMode, 10 PlayMode) gồm fuzz kéo thả, đo GC, đo render, đo tương phản trong engine; `Docs/PHASE1_REPORT.md`, `Docs/phase1/` (ảnh + số đo), `Docs/ASSET_LICENSES.md` (font Fredoka, OFL).

### Changed
- Giới hạn chiều cao đầu/tai/đuôi 0.85 → 0.95 (CAT_DESIGN_GUIDE F4). Tông ô board thứ hai `#9A7656` → `#937152` (cửa sổ độ sáng, ART_DIRECTION §3). `CameraController.Distance` 60 → 11 (shadow distance của URP đo theo độ sâu).
- Pipeline sinh thân chạy trong Unity Editor thay vì Blender (Blender không có trên máy; hướng sinh theo footprint không đổi).
- `CellCoord` dùng int (không còn tràn byte); `CatShape` bất biến; `GameEngine.Place` nguyên tử và không tiêu ID khi bị từ chối; RNG shape/style tách stream; spring ổn định theo cả damping.

### Known issues
- Ngân sách batch/tam giác Phase 0 bị vượt trên desktop (xem PHASE1_REPORT §4); chưa đo trên thiết bị.
- `ObjectPool` vẫn tạo mới khi hết hàng; điểm đặt hardcode (Phase 3).

## Phase 0, Project Planning (đã duyệt, tag `phase-0`)

### Added
- Bộ tài liệu Phase 0: README, AGENTS, GDD, ARCHITECTURE, ART_DIRECTION, MASTER_ART_REFERENCE, CAT_DESIGN_GUIDE, ASSET_PRODUCTION_GUIDE, SHADER_GUIDE, ANIMATION_GUIDE, ROADMAP (kèm sổ rủi ro và danh sách quyết định), TEST_PLAN, PERFORMANCE_BUDGET.
- Wireframe màn gameplay `Docs/concepts/gameplay-screen-wireframe.svg`.
- `Tools/phase0/shape_library_check.py`: kiểm chứng thư viện 37 hướng shape đóng kín dưới Partial Clear (513 kịch bản, 0 mảnh ngoài library).

### Notes
- `TEST_PLAN.md`, `PERFORMANCE_BUDGET.md` được Codex soạn từ brief và số liệu cố định, sau đó được rà soát và căn lại số phase theo ROADMAP.
- Wireframe SVG do agy soạn, được kiểm XML, render thử bằng Chrome headless và chỉnh một nhãn bị chồng chéo.
- Chưa có Unity project, chưa có code game, chưa cài package nào.
- Chờ phê duyệt Phase 0 trước khi bắt đầu Phase 1.
