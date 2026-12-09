# Changelog

Định dạng theo [Keep a Changelog](https://keepachangelog.com/). Mỗi phase kết thúc bằng một tag.

## [Unreleased]: Phase 2, Core Gameplay

### Added
- Domain: `LineClearSystem` (hàng/cột đầy từ một snapshot, ô giao nhau tính một lần), `PartialClearResolver` (tách mèo thành mảnh bị clear / mảnh còn lại, xác định, không cấp phát), `GameOverValidator` + `TrayPiece`, `ScoringRules` (điểm đặt, `LineScores`, combo + grace, Perfect Clear), `MoveResult`/`FragmentPlan`, bảng `CatInstance` trong `BoardModel` với **tái dùng ID** (tối đa 255), `Bits` (bitboard helper), `ShapeLibrary.TryGetByOriginMask`.
- `GameEngine.Place` giờ thực hiện đủ: đặt → clear → tách mảnh → điểm/combo. `GameEngine.PlaceRaw` đặt không clear/không điểm (trạng thái ban đầu của level, công cụ debug, test).
- Gameplay: `GameSession` (thay `PocSession`), `IHandGenerator` + `SimpleHandGenerator` (generator thích ứng là Phase 3).
- Infrastructure: `ScoringConfig` (ScriptableObject, số liệu GDD §4) → `ScoringRules`.
- Presentation: mảnh bị clear là actor nhảy rồi biến mất, mảnh còn lại là mèo thường (ngơ ngác rồi ngồi lại); HUD Game Over + "Play again"; text phản hồi theo bảng GDD §4; đủ 37 prefab mèo (mảnh có thể là shape bất kỳ); pool prewarm cho mọi shape.
- Scene `Phase2_Game.unity` (board trống, chơi đến Game Over); `PocSceneBuilder.Build` nhận `scenePath`/`prefillBoard`, `Phase1_PoC` giữ nguyên.
- Test: 18 EditMode mới (U01–U06, 513 kịch bản, điểm/combo, fuzz 300 ván, determinism), 3 PlayMode mới (scene game; tray theo camera; cả ván qua view đến Game Over).

### Changed
- `GameEngine` nhận `ShapeLibrary` (+ `ScoringRules` tuỳ chọn); `Place` trả `MoveResult` (đối tượng dùng lại, đọc ngay trước nước đi kế).
- Mảnh **bị clear** không nhận `CatInstanceId` (`NewInstanceId = 0`, chỉ là actor VFX); mảnh còn lại nhận ID mới, `ParentId` = ID gốc. Mảnh không có trong library (chỉ với shape mở rộng sau này) tạm tách thành từng ô `Single` thay vì phân rã tham lam (ARCHITECTURE §7).

### Fixed
- Tray nằm sai chỗ (đè lên board) sau khi Game view đổi kích thước: `CameraController.Applied` kích hoạt đặt lại tray. Có test hồi quy `Tray_follows_the_camera_when_the_screen_size_changes`.

### Known issues
- Chưa thử một ván trên thiết bị; hiệu năng vẫn hoãn (xem Phase 1).
- Mèo vừa thả bị clear một phần thì các mảnh xuất hiện ngay tại ô đích (chưa có "puff" che chuyển đổi).
- Generator chưa nhìn board nên Game Over đến sớm (Phase 3).

## Phase 1, Visual Proof of Concept (chưa đóng: còn nợ duyệt Master Cat, silhouette, squishy, hiệu năng)

### Added
- Unity 6000.3.16f1 project (URP 17.3, Linear, portrait), asmdefs theo ARCHITECTURE §3. Packages ngoài module mặc định: Input System 1.14.0, URP 17.3.0, Test Framework 1.6.0, uGUI 2.0.0 (đã duyệt ở ADR-07/ADR-01).
- Domain: thư viện 37 shape, `BoardModel` (+bitboard), `GameEngine`, `PlacementValidator` qua `BoardModel.CanPlace`; Utils: `Pcg32`, `SpringFloat`, `ObjectPool`; Gameplay: `PocSession`.
- Bộ sinh mèo (Editor, SDF + Surface Nets) + `FootprintValidator`; shader `PB/CatLit`, `PB/CatFace`, `PB/ContactShadow`, `PB/GhostCells`; 3 tier URP; scene `Phase1_PoC`; HUD; kéo thả; animation squishy.
- 37 test (27 EditMode, 10 PlayMode) gồm fuzz kéo thả, đo GC, đo render, đo tương phản trong engine; `Docs/PHASE1_REPORT.md`, `Docs/phase1/` (ảnh + số đo), `Docs/ASSET_LICENSES.md` (font Fredoka, OFL).

### Changed
- Giới hạn chiều cao đầu/tai/đuôi 0.85 → 0.95 (CAT_DESIGN_GUIDE F4). Tông ô board thứ hai `#9A7656` → `#937152` (cửa sổ độ sáng, ART_DIRECTION §3). `CameraController.Distance` 60 → 11 (shadow distance của URP đo theo độ sâu).
- Pipeline sinh thân chạy trong Unity Editor thay vì Blender (Blender không có trên máy; hướng sinh theo footprint không đổi).
- `CellCoord` dùng int (không còn tràn byte); `CatShape` bất biến; `GameEngine.Place` nguyên tử và không tiêu ID khi bị từ chối; RNG shape/style tách stream; spring ổn định theo cả damping.

### Decisions
- 2026-12-09: chủ dự án cho chuyển sang Phase 2 mà **chưa** đo hiệu năng trên thiết bị và chưa làm kế hoạch giảm draw call (PHASE1_REPORT §4). Nợ này phải trả trước Phase 4.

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
