# ROADMAP: Purrfect Blocks

Quy tắc: **không chuyển phase nếu acceptance criteria của phase hiện tại chưa đạt** và chưa có phê duyệt. Mỗi phase là một nhánh git `phase/N-tên` và kết thúc bằng một tag. Cổng QA chi tiết của từng phase: [TEST_PLAN.md](TEST_PLAN.md).

Thời lượng là **ước lượng thô theo tuần làm việc cho một người + trợ lý AI**, chưa có dữ liệu thực; sẽ hiệu chỉnh ở cuối Phase 1.

## Tổng quan

| Phase | Tên | Ước lượng | Kết quả chính |
|---|---|---|---|
| 0 | Project Planning | ~1 tuần | Bộ tài liệu này, được duyệt |
| 1 | Visual Proof of Concept | 3–4 tuần | Vertical slice: kiểm chứng hình ảnh, game feel, readability, hiệu năng |
| 2 | Core Gameplay | 3 tuần | Board, shape, kéo thả, validation, line clear, Partial Clear, game over |
| 3 | Intelligent Gameplay | 3 tuần | Generator thích ứng, analyzer, difficulty, score, combo, simulation |
| 4 | Visual Production | 6–8 tuần | Giống mèo, thư viện shape đầy đủ, biểu cảm, animation, môi trường, UI, VFX, audio, haptic |
| 5 | Complete Classic Mode | 3 tuần | Home, tutorial, save/load, high score, settings, game over flow, quality presets |
| 6 | Content Expansion | 6–8 tuần | Collection, Adventure, Daily, themes, cosmetics, achievements |
| 7 | Commercial Systems | 3–4 tuần | Ads, IAP, analytics, retention |
| 8 | QA & Release | 4 tuần | Test tự động, profiling, sửa lỗi, thiết bị, build Android/iOS |

## Phase 0: Project Planning (hiện tại)

**Đầu ra:** README, AGENTS, GDD, ARCHITECTURE, ART_DIRECTION, MASTER_ART_REFERENCE, CAT_DESIGN_GUIDE, ASSET_PRODUCTION_GUIDE, SHADER_GUIDE, ANIMATION_GUIDE, ROADMAP, TEST_PLAN, PERFORMANCE_BUDGET, CHANGELOG, wireframe gameplay, script kiểm chứng thư viện shape.

**Acceptance criteria**
- [x] Đã kiểm tra môi trường: không có project cũ; Unity 6000.3.16f1 có sẵn, Android module có, iOS không (máy Linux).
- [x] Thiết kế Partial Cat Clear **được kiểm chứng bằng script**: 513 kịch bản, 0 mảnh ngoài library.
- [x] Số liệu tương phản màu được tính (không phỏng đoán) và dẫn tới đề xuất token Board Inset.
- [ ] Người dùng duyệt các quyết định ở mục "Quyết định cần phê duyệt".
- [ ] Người dùng xác nhận thiết bị tham chiếu (Low/Mid/High) hoặc chấp nhận tier đề xuất.

## Phase 1: Visual Proof of Concept

**Mục đích:** chứng minh chất lượng đồ họa, game feel, khả năng đọc board và hiệu năng **trước khi** sản xuất hàng loạt.

**Phạm vi:** một board 8×8; một Cozy Cat Room tối giản; 3–5 shape (đề xuất Single, Short 1×2, Chubby 2×2, Curled L, Relaxing T); một master cat material; pickup/squish/placement animation; camera; lighting; HUD mẫu. **Chỉ cần kéo-thả và hiệu ứng, chưa cần luật clear đầy đủ.**

**Công việc**
1. Tạo Unity project (6000.3.16f1, URP, Android build target), cấu trúc `Assets/_Game`, asmdef, git, `.gitignore`.
2. Spike pipeline sinh thân (Blender, time-box) cho 3–5 shape + `ValidateFootprint`.
3. Master Cat + `PB/CatLit` + material.
4. Board/tray prototype + camera ortho thử 60/65/70/75°.
5. Kéo-thả, ghost, lift offset, animation squishy, idle.
6. Room prototype + lighting.
7. Benchmark thiết bị Low và Mid; đo tương phản trong engine; thử mù màu.
8. Báo cáo Phase 1: ảnh chụp thiết bị, số đo, ước lượng sản xuất.

**Acceptance criteria** (trạng thái chi tiết và bằng chứng: [PHASE1_REPORT.md](PHASE1_REPORT.md))
- [ ] Master Cat đạt tất cả tiêu chí ở [MASTER_ART_REFERENCE §3](MASTER_ART_REFERENCE.md#3-quy-tắc-cho-master-cat) và được duyệt. *(chờ bạn duyệt ảnh)*
- [ ] Silhouette: ≥ 95% người thử đếm đúng số ô ở 96 px/ô (≥ 5 người). *(chưa chạy; ảnh test đã sẵn sàng)*
- [x] `ValidateFootprint` pass 100% cho các shape PoC (12/12; 37/37 library).
- [x] Tương phản mèo × ô ≥ 2.2:1 đo **trong engine** (10/10 màu); ghost đọc được ở grayscale và mô phỏng mù màu.
- [ ] Cảm giác squishy ≥ 4/5 (nhóm thử). *(chưa chạy, cần người chơi thử trên máy)*
- [~] Hiệu năng: thiết bị Mid đạt ngân sách; Low ổn định 30 FPS. *(**Hoãn theo quyết định của chủ dự án 2026-12-09**: chưa đo trên thiết bị, kế hoạch giảm draw call ở PHASE1_REPORT §4 chưa làm; phải đo lại trước Phase 4 và không muộn hơn cổng Phase 5)*
- [x] 0 B GC/frame khi kéo thả (đo phần code dự án). SRP Batcher: gián tiếp (SetPass 7–10), chưa xác nhận bằng Frame Debugger.
- [ ] Chốt: góc camera *(mặc định 65°, chờ bạn chọn)*, phương án model *(B, chạy trong Unity Editor)*, per-cat material *(dùng được)*, ước lượng chi phí sản xuất *(thô, xem báo cáo)*.

## Phase 2: Core Gameplay

Board/Shape/Validator/LineClear/Partial Clear/GameOver (Domain, pure C#), `GameSession`, drag-drop hoàn chỉnh, ghost, `BoardView.AssertMatchesModel`.

**Acceptance** (trạng thái và bằng chứng: [PHASE2_REPORT.md](PHASE2_REPORT.md))
- [x] U01–U06 và property/fuzz xanh (EditMode 45/45).
- [x] U05 chạy đủ 513 kịch bản, 0 mảnh ngoài library.
- [~] Chơi được một ván hoàn chỉnh (generator đơn giản): đã chạy tự động đến Game Over qua lớp view (PlayMode); **chưa thử trên thiết bị**.
- [x] Không có ô hiển thị sai so với model (`AssertMatchesModel` sau mỗi nước đi của bot, và sau khi animation dừng).
- [x] Input không bị khóa khi animation chạy (không có state "Resolving"; test thả quân khi hiệu ứng clear còn chạy).

## Phase 3: Intelligent Gameplay

`BoardAnalyzer`, `CatGenerator` (5 strategy), `DifficultyManager`, `ScoreSystem`, `ComboSystem`, bots và simulation, xuất CSV/JSON, baseline.

**Acceptance:** U07–U09, U13–U16 xanh; 4 bot × 5 độ khó có báo cáo với ngưỡng được duyệt (xem TEST_PLAN); generator p95 ≤ 2 ms trên thiết bị Mid; Immediate Dead Hand và Soft-lock Rate trong ngưỡng; seed tái hiện được ván.

## Phase 4: Visual Production

Chỉ bắt đầu khi Master Cat đã duyệt. 12 giống, thư viện shape đầy đủ (37 hướng), biểu cảm, animation theo personality, môi trường Theme 1, UI, VFX, audio, haptic.

**Acceptance:** P01 và Visual QA xanh trên mọi asset; mọi shape qua `ValidateFootprint`; ngân sách hiệu năng đạt theo tier; mọi âm thanh/asset có giấy phép ghi trong `ASSET_LICENSES.md`; kiểm tương phản và mù màu cho cả 12 giống.

## Phase 5: Complete Classic Mode

Splash, Home, Tutorial, Save/Load/Resume, High Score, Settings (Music/SFX/Vibration/Quality/Reduce Motion/High Contrast), Pause, Game Over/Revive (mock), New High Score, Quality Presets (tự chọn lần đầu).

**Acceptance:** chơi Classic từ đầu tới cuối ngoại tuyến; thoát/kill app giữa ván rồi Resume đúng; save hỏng không crash; U10–U12; accessibility checklist; gián đoạn thiết bị; benchmark đạt theo tier; console không có lỗi.

## Phase 6: Content Expansion

Cat Collection, Adventure (`LevelDefinition`, level editor), Daily Challenge (seed theo ngày, lịch, lịch sử), Room Themes, Cosmetics, Achievements. **Không phá Classic** (regression suite).

**Acceptance:** U15 (Daily parity); Adventure có ≥ N level được duyệt (N chốt khi vào phase); cosmetic không đổi footprint (test); regression Classic xanh.

## Phase 7: Commercial Systems

`IAdService`, `IIAPService` (thực + mock), analytics, retention (login, missions, streak), `AdPolicy` (frequency cap, cooldown). Tuân thủ chính sách store, quyền riêng tư và consent theo vùng.

**Acceptance:** không có ad giữa kéo-thả hoặc animation clear (test); U16 xanh; Core Classic chạy ngoại tuyến khi không có SDK; Remove Ads hoạt động; không secret trong repo.

## Phase 8: QA & Release

Toàn bộ suite, simulation hồi quy, profiling trên ma trận thiết bị, sửa lỗi, soak 10 phút, build Android (AAB) và iOS (cần macOS/Xcode).

**Acceptance:** suite xanh; ngân sách hiệu năng đạt trên mọi tier; 0 crash trong monkey/soak; build Android chạy trên máy thật; build iOS chạy trên máy thật (hoặc quyết định hoãn iOS có ghi lý do).

## Sổ rủi ro kỹ thuật

Mức: **C** cao, **T** trung bình, **Th** thấp. "Khi nào biết" là thời điểm có bằng chứng.

| ID | Rủi ro | Mức | Giảm thiểu | Khi nào biết |
|---|---|---|---|---|
| R-01 | Thân mèo organic khó đọc footprint/số ô, đặc biệt shape lớn (3×3, 5 ô) | C | Footprint rules F1–F6, cell cue, `ValidateFootprint`, test silhouette 96 px | Phase 1 |
| R-02 | Pipeline sinh thân (B) cho chất lượng thấp hoặc tốn công chỉnh | C | Time-box; phương án A cho vài shape; thân 13 mesh là số nhỏ | Phase 1 |
| R-03 | Jiggle/biến dạng và per-cat material làm mất SRP Batcher hoặc tốn CPU | T | Squash CPU, jiggle chỉ Mid+; benchmark; phương án thay thế (bone/vertex anim, tắt jiggle) | Phase 1 |
| R-04 | Mèo pastel chìm vào board (tương phản 1.4–1.65 với Warm Brown) | C | Board Inset đậm hơn, rim/AO, đo trong engine; Black Cat/Grey Tabby/Siamese chỉnh màu | Phase 1 |
| R-05 | Camera nghiêng + mèo 3D che ô phía sau, ghost sai chỗ | T | Giới hạn chiều cao (F4), ghost là decal phẳng, thử pitch 60–75°, pointer ↔ board bằng ray-plane | Phase 1 |
| R-06 | Ngón tay che mèo/ô đích; độ trễ bám cảm thấy chậm | T | `LiftOffset`, follow spring ≤ 50 ms, thử người thật | Phase 1 |
| R-07 | Chuyển đổi mèo gốc → fragment trông giả hoặc giật (pop) | T | Puff che; pose/pattern khớp (UV1); fragment luôn là shape hợp lệ; fallback single-cell | Phase 2–4 |
| R-08 | Generator không xác định giữa thiết bị (float, thời gian) hoặc quá chậm | T | Ngân sách theo số nút, fixed-point, PCG32, test seed trên nhiều nền tảng, đo p95 | Phase 3 |
| R-09 | Máy yếu không đạt 30 FPS ổn định | C | Tier Low rút gọn, đo sớm (Phase 1), cắt giảm theo thứ tự trong PERFORMANCE_BUDGET | Phase 1 |
| R-10 | Phình phạm vi (12 giống, 10 theme, Adventure, v.v.) | T | Gate theo phase; Classic trước; asset module tái dùng | Liên tục |
| R-11 | Thiếu họa sĩ chuyên trách → chất lượng "premium" khó đạt | C | Master Cat là cổng cứng; quyết định tự làm hay thuê ngoài ở cuối Phase 1 sau khi có ước lượng thật | Phase 1 |
| R-12 | Giấy phép asset/âm thanh/font không rõ | T | `ASSET_LICENSES.md`, chỉ CC0/tự làm/OFL | Liên tục |
| R-13 | Không build được iOS trên máy Linux này | T | Lập kế hoạch Mac/cloud build ở Phase 7–8; giữ code không phụ thuộc nền tảng | Phase 8 |
| R-14 | Save hỏng hoặc migration lỗi gây mất dữ liệu | T | Atomic write, `.bak`, CRC, version + migration test, tách `run`/`profile` | Phase 5 |
| R-15 | Combo/điểm/độ khó chưa cân bằng (số khởi đầu chưa đo) | T | Simulation bot, ngưỡng hiệu chỉnh sau lần chạy đầu | Phase 3 |
| R-16 | Chính sách ad/IAP/consent/quyền riêng tư của store | T | Mock đến Phase 7, `AdPolicy`, kiểm checklist store, consent theo vùng | Phase 7 |
| R-17 | Khác biệt Unity 6.3/URP 17 (render path, tương thích shader/SRP Batcher) | Th | Ghim phiên bản, spike shader sớm, kiểm bằng Frame Debugger | Phase 1 |
| R-18 | Pastel + accessibility: người mù màu không phân biệt mèo/trạng thái | T | Hoa văn, hình/nét cho ghost, High Contrast, mô phỏng mù màu | Phase 1, 4 |

## Quyết định cần phê duyệt

Cần bạn xác nhận để đóng Phase 0:

**Kiến trúc** (chi tiết ở [ARCHITECTURE.md §15](ARCHITECTURE.md#15-quyết-định-cần-phê-duyệt))
1. ADR-01 Unity 6000.3.16f1.
2. ADR-02 `PB.Gameplay` thuần C#, `GameManager` mỏng ở Infrastructure.
3. ADR-03 DI thủ công.
4. ADR-04 `CatDefinition` sinh bằng Editor tool.
5. ADR-05 Bitboard song song với `CellState[]`.
6. ADR-06 Ngân sách generator theo số nút.
7. ADR-07 Input System package.
8. ADR-08 Pipeline sinh thân bằng Blender (có time-box và phương án A dự phòng).

**Art / Game design**
9. Token dẫn xuất Board Inset `#8F6B4E` và ngưỡng tương phản 2.2:1.
10. Camera mặc định 65° (chốt chính thức ở Phase 1).
11. Điểm/combo khởi đầu: LineScores 10/30/60/100/150/210, ComboGraceMoves 2, multiplier `[1, 1, 1.25, 1.5, 1.75, 2]`, Perfect +500.
12. Daily Challenge dùng Weighted (không Board-aware).
13. Revive: tối đa 1 lần mỗi ván, clear vùng 3×3 đông nhất.

**Vận hành**
14. Ai làm art cuối: tự làm bằng pipeline, hay thuê ngoài (chốt ở cuối Phase 1).
15. Thiết bị tham chiếu thật cho tier Low/Mid/High.
16. Vị trí repo: hiện tại `~/Projects/purrfect-blocks`.

## Việc tiếp theo sau khi Phase 0 được duyệt

Bắt đầu Phase 1: tạo Unity project và nhánh `phase/1-visual-poc`, theo danh sách công việc ở mục Phase 1. Chưa làm gì trong Unity trước khi được duyệt.
