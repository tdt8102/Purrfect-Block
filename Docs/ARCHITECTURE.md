# ARCHITECTURE: Purrfect Blocks

Trạng thái: **Bản nháp Phase 0, chờ duyệt.** Các quyết định cần phê duyệt đánh dấu **[ADR-n]**, tổng hợp ở cuối file.

## 1. Nguyên tắc

1. **Domain là nguồn sự thật duy nhất** của trạng thái board. Model 3D, animation, physics, camera không bao giờ quyết định gameplay.
2. **Model-first, view-follows.** Lần đặt được ghi vào Domain ngay khi thả; Presentation chỉ chạy hiệu ứng. Nhờ vậy không có input lock chờ animation, và không có cách nào để animation làm lệch grid.
3. **Deterministic.** Cùng seed + cùng chuỗi nước đi ⇒ cùng kết quả, trên mọi máy. Nền tảng cho bot, replay lỗi, Daily Challenge.
4. **Data-driven.** Số liệu gameplay nằm trong ScriptableObject; Domain chỉ nhận POCO bất biến dựng từ SO lúc khởi động.
5. **Không alloc trong gameplay loop.** Struct, buffer tái sử dụng, pool.

## 2. Các layer và chiều phụ thuộc

```
 ┌──────────────── Infrastructure (Composition Root, GameManager mỏng, Bootstrap) ────────────────┐
 │                                                                                                │
 │  Presentation ──────────▶ Gameplay ──────────▶ Domain          (pure C#, không UnityEngine)    │
 │  (MonoBehaviour, View,    (GameSession,         (BoardModel, PlacementValidator,               │
 │   Animation, VFX, UI)      StateMachine,         LineClearSystem, PartialClearResolver,        │
 │        │                   CatGenerator,         ScoreSystem, ComboSystem, GameOverValidator)  │
 │        ▼                   BoardAnalyzer,                ▲                                     │
 │     Services ─────────────▶ Difficulty, Level)           │                                     │
 │  (Save, Audio, Haptic, Ads, IAP, Analytics, Settings) ───┘                                     │
 └────────────────────────────────────────────────────────────────────────────────────────────────┘
```

Quy tắc: mũi tên là "được phép tham chiếu". Domain không tham chiếu ai. Gameplay chỉ tham chiếu Domain. Services chỉ tham chiếu Domain (và interface của Gameplay nếu cần). Presentation không bao giờ gọi hàm ghi của BoardModel; nó gửi `Command` cho `GameSession`.

## 3. Assembly Definitions

| Assembly | Thư mục | Engine refs | Phụ thuộc |
|---|---|---|---|
| `PB.Utils` | Scripts/Utils | Không | none (Pcg32, SpringFloat, ObjectPool<T>, EventBus) |
| `PB.Domain` | Scripts/Domain | **Không** (`noEngineReferences`) | Utils |
| `PB.Gameplay` | Scripts/Gameplay | **Không** (xem ADR-02) | Domain, Utils |
| `PB.Services` | Scripts/Services | Có | Domain, Gameplay (interface), Utils |
| `PB.Presentation` | Scripts/Presentation | Có | Gameplay, Domain (đọc), Services (interface), Utils |
| `PB.Infrastructure` | Scripts/Infrastructure | Có | tất cả |
| `PB.Editor` | Editor | Editor | tất cả |
| `PB.Tests.EditMode`, `PB.Tests.PlayMode` | Tests | | tương ứng |

Lợi ích: Domain và Gameplay chạy test và simulation nhanh trong EditMode, hoặc ngoài Unity, không cần scene.

## 4. Domain Layer (pure C#)

**Kiểu dữ liệu**

```csharp
readonly struct CellCoord { byte Row, Col; }                       // 0..7
struct CellState {                                                 // 4 byte, copy rẻ
    ushort CatInstanceId;  // 0 = trống
    byte   LocalIndex;     // chỉ số ô trong shape của instance (cho pattern/visual)
    byte   ColorId;        // màu gameplay-config, chỉ để hiển thị
}
sealed class CatShape {                                            // bất biến, dựng từ ShapeLibrary
    ShapeId Id; CellCoord[] Cells;   // chuẩn hoá, sắp row-major, gốc (0,0)
    int Width, Height, CellCount;
    ulong[] PlacementMasks;          // [64] mask bitboard theo anchor, 0 nếu vượt biên
}
struct CatStyle { int BreedId, ColorId, SkinId, PersonalityId; }   // opaque với Domain
sealed class CatInstance { ushort Id, ParentId; ShapeId Shape; CatStyle Style; }
sealed class BoardModel {
    const int Size = 8;
    CellState[] cells;       // 64, nguồn sự thật
    ulong occupancy;         // bitboard dẫn xuất, luôn đồng bộ
    // Chỉ GameEngine được gọi các hàm ghi (internal)
}
```

**Bitboard** giúp mọi truy vấn rẻ: hợp lệ = `mask != 0 && (occ & mask) == 0`; đếm vị trí hợp lệ của một shape = duyệt 64 anchor; hàng/cột đầy = `(occ & lineMask) == lineMask`; mô phỏng hàng loạt cho bot và generator rất nhanh. Test property bắt buộc: bitboard luôn khớp `cells[]` (xem [TEST_PLAN.md](TEST_PLAN.md)).

**Hệ thống (stateless, nhận dữ liệu qua tham số):** `PlacementValidator`, `LineClearSystem` (tính `clearedRows`, `clearedCols`, `clearedCellMask` duy nhất ⇒ ô giao nhau chỉ một lần), `PartialClearResolver` (§7), `ScoreSystem`, `ComboSystem`, `GameOverValidator` (chỉ xét piece còn trong tray).

**Điểm vào duy nhất để đổi trạng thái:**

```csharp
sealed class GameEngine {
    GameState State { get; }                         // board, tray, score, combo, instance table
    bool CanPlace(int trayIndex, CellCoord anchor);
    MoveResult Place(int trayIndex, CellCoord anchor);   // atomic, hoặc throw nếu bất hợp lệ
    void   SetTray(ReadOnlySpan<TrayPiece> pieces);      // generator ở Gameplay gọi
}
```

`MoveResult` mô tả đầy đủ những gì đã xảy ra (đủ để Presentation dựng toàn bộ hiệu ứng mà không đọc lại Domain): ô vừa đặt, `clearedRows/Cols` (bitmask 8 bit), `clearedCellMask`, danh sách `FragmentPlan` (§7), `ScoreDelta` (điểm đặt, điểm clear, combo bonus, perfect bonus), `ComboState`, `PerfectClear`, `TrayEmpty`, `GameOver`. `MoveResult` là một đối tượng do `GameEngine` sở hữu và dùng lại (buffer `FragmentPlan[64]` có sẵn, không alloc mỗi nước): đọc ngay sau `Place`, không giữ qua nước đi kế. `GameEngine.PlaceRaw` đặt mèo không clear/không điểm cho trạng thái đầu level, công cụ debug và test.

## 5. Gameplay Layer (pure C#)

| Thành phần | Trách nhiệm |
|---|---|
| `GameSession` | Một ván: sở hữu `GameEngine`, generator, RNG streams, `ScoreSystem`. Nhận `Command` từ UI, trả `MoveResult`, phát event qua `IEventBus`. Không biết gì về Unity. |
| `GameStateMachine` | Boot → Home → Playing → Paused → GameOver → (Revive) → Playing. Trạng thái con của Playing: Idle, Dragging. **Không có state "Resolving" chặn input**: hiệu ứng clear chạy song song. |
| `CatGenerator` | §6 |
| `BoardAnalyzer` | Phân tích board cho generator, debug tool, độ khó. |
| `DifficultyManager` | Chọn `DifficultyProfile` theo mode, tiến trình, mốc điểm. Chỉ nhìn **dữ liệu gameplay** (điểm, độ đầy board). |
| `LevelManager` | Adventure/Daily: nạp `LevelDefinition`, mục tiêu, điều kiện thắng. (Phase 6) |

`GameManager` (MonoBehaviour) **không** chứa logic: chỉ khởi tạo `GameSession` và nối nó với Presentation/Services ở Composition Root.

## 6. Adaptive Cat Generator

**Tách trách nhiệm** (ba RNG stream độc lập, cùng sinh ra từ master seed):

| Stream | Quyết định | Vì sao tách |
|---|---|---|
| `Shape` | ShapeId của từng piece | Đổi giống/màu/skin không làm đổi chuỗi hình ⇒ Daily và replay ổn định |
| `Style` | Breed, màu, skin, personality | Mở khóa giống mới không phá seed cũ |
| `Cosmetic` | Biểu cảm, hành vi idle ngẫu nhiên | Hoàn toàn trình bày; có thể dùng RNG khác, không ghi save |

**Strategy** (`IGenerationStrategy`): Random, Weighted, BoardAware, Rescue, Challenge. `DifficultyProfile` (SO) chỉ chọn strategy và tham số: trọng số theo nhóm shape (nhỏ/thẳng "dễ chịu" so với lớn/lằng ngoằng), `TargetPlayableOrderings`, `CandidateCount`, ngưỡng kích hoạt Rescue, ngân sách tính toán.

**Board-aware (thuật toán):**

1. `BoardAnalyzer.Analyze(board)`: độ đầy, các vùng trống liên thông (flood-fill trên bitboard), ô/vùng "khó lấp" (vùng trống không chứa vừa nổi shape nhỏ nhất còn lại trong library theo thống kê), hàng/cột còn ≤ 2 ô, `PlacementCount[shape]` cho cả 37 shape.
2. Trọng số hiệu lực `w(shape) = base(difficulty) × g(analysis)`. Với độ khó thấp: tăng shape lấp được vùng khó và hoàn thành hàng; độ khó cao: giảm dần các shape "cứu", tăng shape lớn. Không bao giờ đưa trọng số về 0 hết các shape đặt được.
3. Sinh `K` hand ứng viên từ trọng số, mô phỏng mỗi hand: thử 6 hoán vị thứ tự, DFS đặt greedy trong ngân sách (đếm số nút). Đo `playableOrderings` (số thứ tự đặt hết 3 piece), `expectedClears`, `occupancyAfter`.
4. Chọn ứng viên gần nhất với mục tiêu của `DifficultyProfile`.
5. **Rescue**: kích hoạt khi độ đầy vượt ngưỡng hoặc mọi ứng viên có `playableOrderings = 0`; ép **ít nhất một piece đặt được ngay** (khi còn chỗ). Không đảm bảo thắng.

**Ngân sách tính toán = số "đơn vị" xác định (số nút duyệt), không phải thời gian đồng hồ.** Dùng thời gian thật sẽ làm kết quả phụ thuộc máy, phá determinism. Đồng hồ (Stopwatch) chỉ dùng để *đo* trong test và telemetry; mục tiêu p95 ≤ 2 ms trên thiết bị Mid ([PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md)). Nếu hết ngân sách, trả ứng viên tốt nhất hiện có (vẫn xác định).

**Ràng buộc công bằng (kiểm bằng test):** chữ ký `IGenerationContext` chỉ chứa `BoardModel` (read-only), điểm, độ khó, RNG; **không** có trường nào về ad/IAP/ví/số lần thua.

**Daily Challenge** dùng `WeightedStrategy` (không phụ thuộc board) với seed theo ngày ⇒ mọi người cùng nhận chuỗi piece giống hệt.

## 7. Partial Cat Clear

**Vấn đề:** một mèo (polyomino) có thể nằm vắt qua hàng hoặc cột bị clear. Chỉ các ô trong hàng/cột đầy bị xóa; các ô còn lại phải ở nguyên chỗ (luật R7) mà **không** được hiển thị một mèo bị cắt, và không để model chiếm cả những ô đã clear.

**Nguyên tắc:** Domain lưu occupancy **theo từng ô**; mèo chỉ là nhãn nhóm (`CatInstanceId`). Hình học của clear là chuyện của Domain, còn *hình hài* mèo sau clear là chuyện của Presentation, nhưng dựa trên kế hoạch tách mảnh **xác định do Domain tính**.

**Thuật toán `PartialClearResolver`** (chạy ngay sau `LineClearSystem`, trong cùng `Place`):

```
for mỗi CatInstance có ô nằm trong clearedCellMask (duyệt theo Id tăng dần):
    cleared   = các ô của instance thuộc clearedCellMask
    remaining = các ô còn lại
    nếu remaining rỗng: instance bị clear hoàn toàn  -> không có fragment còn lại
    ngược lại:
      comps = các thành phần liên thông 4-hướng của remaining
              (sắp theo ô row-major nhỏ nhất của từng thành phần)
      với mỗi comp:
          key = chuẩn hoá(comp)             // dịch về gốc, sắp row-major
          nếu ShapeLibrary có key -> fragment = shape đó
          ngược lại -> phân rã tham lam: lặp lại { tại ô row-major thấp nhất chưa phủ,
                       chọn shape library LỚN NHẤT vừa khít trong phần chưa phủ,
                       tie-break theo thứ tự library }, cuối cùng fallback 1 ô   // Phase 2 cài tạm: tách thẳng thành các ô Single (shape lõi không bao giờ cần)
          cấp CatInstanceId mới (ParentId = instance gốc), kế thừa Style + ColorId
    cùng cách tách cho cleared (comps của `cleared`) -> các "cleared fragment" để diễn hoạt
```

Kết quả (`FragmentPlan[]`) nằm trong `MoveResult`: `{ParentId, ClearedFragments[], SurvivingFragments[]}`, mỗi fragment có `ShapeId`, ô trên board; mảnh còn lại có `NewInstanceId` (ID được tái dùng, tối đa 255 instance sống), mảnh bị clear có `NewInstanceId = 0` vì chỉ là actor VFX. `BoardModel` cập nhật `CellState.CatInstanceId/LocalIndex` cho các ô của survivor sang Id mới. Không dùng RNG, không phụ thuộc thứ tự bất kỳ ngoài Id và row-major ⇒ xác định.

**Kiểm chứng thiết kế (Phase 0):** [Tools/phase0/shape_library_check.py](../Tools/phase0/shape_library_check.py) duyệt mọi shape lõi (37 hướng) × mọi tập clear khả dĩ (hàng/cột cục bộ). Kết quả đã chạy: **513 kịch bản, 0 mảnh nằm ngoài library**; phân bố kích thước mảnh: 1 ô ×323, 2 ô ×168, 3 ô ×84, 4 ô ×20, 6 ô ×4 (từ 3×3 bị clear 1 cột/hàng). Tức bước phân rã tham lam chỉ là dự phòng cho shape mở rộng (Phase 4+), không xuất hiện với shape lõi. Điều này giữ được yêu cầu "mảnh còn lại là mèo có footprint hợp lệ"; trường hợp 1 ô dùng `Single` làm fallback.

**Trình bày (Presentation, `CatFragmentVisualResolver`):**

1. Mèo gốc **không bao giờ bị cắt mesh**. Mỗi fragment (cả cleared lẫn surviving) là một `CatView` lấy từ pool, dùng **body mesh có sẵn của shape của fragment đó**; vì mọi fragment là shape hợp lệ trong library nên luôn có thân mèo kín, mịn.
2. Chuyển đổi: tại frame clear, `CatView` gốc được thay bằng các fragment view, che bằng "puff" mây nhỏ ~0.15 s; fragment kế thừa breed/màu/skin và có pose khởi đầu khớp pose gốc (squash nhẹ).
3. Cleared fragments: nhảy lên vui vẻ, rồi "đi ngủ" về giường (VFX, không phải chấn thương); Surviving fragments: "ngơ ngác ngẩng đầu" rồi ngồi xuống lại (biểu cảm Surprised → Relaxed).
4. Họa tiết (stripe/đốm) của fragment dùng UV theo `LocalIndex` được giữ từ instance gốc, nên các mảnh còn giữ nét nhận diện giống mèo.
5. Cleared view là actor tạm thời thuộc VFX pool, **không thuộc ô board**; ô đã trống ngay trong model nên người chơi đặt mèo mới vào ngay mà không xung đột.

**Save/Load:** fragment chỉ là `CatInstance` bình thường với `ShapeId` hợp lệ và `ParentId` để truy vết; không có trường hợp đặc biệt khi load.

**Trường hợp biên đã tính:** instance bị clear hoàn toàn; instance bị tách thành nhiều mảnh rời; clear giao nhau (hàng + cột cùng lúc, tập clear là hợp duy nhất); fragment 6 ô (Sleeping 2×3, từ BigChubby); Perfect Clear (mọi instance bị clear, không có survivor).

## 8. Save System

Tách **hai file** để hỏng một không mất cả: `run.json` (ván đang chơi) và `profile.json` (high score, collection, tiền, streak, daily history). Settings dùng `settings.json`.

```jsonc
// run.json (v1)
{ "version": 1, "mode": "classic", "seed": 123, "rng": {"shape":[s,i], "style":[s,i]},
  "score": 0, "combo": {"count":0, "miss":0}, "nextInstanceId": 12,
  "board": [0,0,3,3,...64 giá trị instanceId...],
  "instances": [{"id":3,"parent":0,"shape":"Short_H","style":{"breed":1,"color":2,"skin":0,"personality":3}}],
  "tray": [{"shape":"Curled_L1","style":{...},"used":false}, ...],
  "stats": {"placements":0,"lines":0}, "crc": "..." }
```

- Lưu sau **mỗi lần đặt**, ghi atomic: ghi `run.json.tmp` → `File.Replace` sang `run.json`, giữ `run.json.bak`. Vài KB nên rẻ, chạy ngoài frame kéo thả.
- Có `version` + migration tuần tự; CRC để phát hiện hỏng. Hỏng ⇒ thử `.bak` ⇒ nếu vẫn hỏng, báo người chơi và bắt đầu ván mới (không crash).
- Lưu thêm khi `OnApplicationPause`/`OnApplicationFocus(false)`.
- Đường dẫn `Application.persistentDataPath`. Không lưu secret.

**Ghi chú từ Phase 1 (rà soát Codex):** `CellCoord` dùng int (không tràn byte, `InBoard` kiểm biên); `CatShape` bất biến (`Cells`/`PlacementMasks` là `ReadOnlySpan`); `GameEngine.Place` nguyên tử, không tiêu ID khi bị từ chối. **Còn mở cho Phase 2:** `ushort InstanceId` chỉ có nghĩa khi mèo còn trên bàn, bảng instance thật phải tái sử dụng ID; hiện đang quay vòng và bỏ qua 0.

## 9. Sự kiện và Dependency Injection

- Domain **không** phát event; nó trả `MoveResult`. `GameSession` dịch thành event struct (`CatPlaced`, `LinesCleared`, `FragmentsSpawned`, `ScoreChanged`, `ComboChanged`, `PerfectClear`, `GameOver`...) qua `EventBus` generic không alloc.
- Presentation, Audio, Haptic, Analytics là subscriber. Subscriber **không** được ghi ngược vào Domain.
- DI: **Composition Root thủ công** trong `PB.Infrastructure` (constructor injection cho class thuần, `Init(...)` cho MonoBehaviour). Cấm static singleton và service locator. Không cài framework DI khi chưa cần (ADR-03).

## 10. Presentation

| Thành phần | Ghi chú |
|---|---|
| `BoardView` | 64 cell decal (ô, ghost, highlight) + bảng `instanceId → CatView`. `AssertMatchesModel()` (debug/test) khẳng định view khớp `BoardModel`. |
| `CatView` | Prefab ghép từ module: body theo shape, head, ears, tail, paws, mặt (submesh), shadow blob. Không có `Update()` riêng; `CatAnimationSystem` tick tập trung. |
| `CatVisualFactory` | Dựng và lấy từ pool; áp breed/skin/accessory từ `CatStyle`. |
| `CatAnimationController`, `CatExpressionController`, `CatDeformationController` | Xem [ANIMATION_GUIDE.md](ANIMATION_GUIDE.md), [SHADER_GUIDE.md](SHADER_GUIDE.md). |
| `DragDropController` | `IPointerSource` (touch/mouse). Chiếu pointer lên **mặt phẳng board** bằng ray ortho ⇒ toạ độ ô. Áp `LiftOffset`. Hỏi `GameSession.CanPlace` để ghost, gửi `PlaceCommand` khi thả. Không tự tính luật. |
| `CameraController` | Ortho cố định, tính `orthographicSize` để board+tray vừa trong safe area mọi tỷ lệ. Shake rất nhẹ (có thể tắt). |
| `EnvironmentController` | Theme, ánh sáng, ambient props theo quality. |
| `VFXManager` | Pool particle, floating text, cleared-fragment actors. |
| `UIManager` | Điều hướng màn hình, Safe Area, Canvas Scaler 1080×1920. |

**Quy tắc đồng bộ:** mọi `CatView` trên board có thể bị "snap về trạng thái đúng" (`SyncToModel`) bất cứ lúc nào (khi pause, resume, hoặc phát hiện lệch). Animation chỉ thay đổi *transform trình bày con* (offset, scale, rotation cục bộ) quanh một neo ô cố định, không đổi neo.

## 11. Configuration (ScriptableObject)

| SO | Nội dung |
|---|---|
| `ShapeLibrary` / `CatShapeDefinition` | Shape ID, toạ độ, pivot, prefab thân, **spawn weight**, unlock |
| `CatDefinition` | Cat ID, ShapeID, Grid Coordinates, Pivot, Model/Prefab, Material Variant, Breed, Color, Animation Profile, Audio Profile, Spawn Weight, Unlock Condition (đúng danh sách trong yêu cầu) |
| `BreedDefinition` | Giống, bảng màu, pattern, material variants, unlock |
| `ScoringConfig`, `ComboConfig` | LineScores, bonus, ComboGraceMoves, ComboMultipliers |
| `DifficultyProfile` ×5 | Strategy, trọng số nhóm shape, mục tiêu playable orderings, ngưỡng Rescue, ngân sách |
| `AnimationProfile`, `AudioProfile`, `QualityPreset`, `ThemeDefinition`, `AdPolicy`, `LevelDefinition` | Trình bày, dịch vụ, nội dung |

`ConfigBuilder` (Infrastructure) đọc SO một lần lúc khởi động và tạo POCO bất biến cho Domain/Gameplay (Domain không biết `ScriptableObject`). **[ADR-04]**: `CatDefinition` theo đúng danh sách trường trong yêu cầu, nhưng để tránh phải làm tay hàng trăm asset (37 shape × 12 giống), `CatDefinition` được **sinh bằng Editor tool** từ `CatShapeDefinition × BreedDefinition`, chỉ chỉnh tay khi cần ngoại lệ.

## 12. Object Pooling

`ObjectPool<T>` generic (Utils), prewarm lúc nạp scene: `CatView` (64 board + 3 tray + 16 tạm thời), cell decal 64, floating text 8, mỗi loại particle. Không `Instantiate/Destroy` trong gameplay; có test PlayMode kiểm không phát sinh alloc khi chơi bot.

## 13. Determinism và RNG

`Pcg32` tự cài đặt (trạng thái 128-bit, ghi vào save). Cấm `UnityEngine.Random`, `System.Random` trong Domain và Gameplay (kiểm bằng test tĩnh quét source). Không dùng `float` trong quyết định gameplay quan trọng nếu có thể tránh; trọng số dùng số nguyên (fixed-point) hoặc so sánh ổn định để tránh sai khác giữa kiến trúc CPU (ARM/x86). Không dùng `Dictionary` iteration order làm nguồn quyết định.

## 14. Công cụ Editor (`PB.Editor`)

Một cửa sổ "Purrfect Tools" (Phase 2–3, mở rộng dần): sửa board trực tiếp, spawn shape, chọn breed/skin, preview animation, validate footprint, chọn seed, Force Game Over/Perfect Clear/Partial Clear, hiển thị nước đi hợp lệ, phân tích độ khó, chạy simulation hàng loạt, Adventure Level Editor, import/export JSON, xem report. Là **consumer** của Domain/Gameplay, không chứa logic riêng.

## 15. Quyết định cần phê duyệt

| ID | Quyết định | Lý do / tác động |
|---|---|---|
| ADR-01 | Unity **6000.3.16f1** (6.3 LTS), URP | Đã cài sẵn, có Android module. iOS cần macOS để build. |
| ADR-02 | `PB.Gameplay` là pure C# (không UnityEngine); `GameManager` là MonoBehaviour mỏng ở Infrastructure | Test/simulation nhanh ngoài scene. Lệch nhẹ so với bản mô tả "GameManager thuộc Gameplay Layer". |
| ADR-03 | DI thủ công, không cài VContainer/Zenject | "Không cài package không cần thiết". Xét lại nếu composition root phình to. |
| ADR-04 | `CatDefinition` sinh bằng Editor tool từ shape × breed | Tránh sản xuất tay ~444 asset. |
| ADR-05 | Bitboard `ulong` làm chỉ mục dẫn xuất bên cạnh `CellState[]` | Tốc độ cho generator/bot; có test bất biến. |
| ADR-06 | Ngân sách generator tính theo số nút, không theo thời gian | Giữ determinism. |
| ADR-07 | Input System package (mặc định của template URP) với trừu tượng `IPointerSource` | Input cũ bị deprecate ở Unity 6. |
| ADR-08 | Thân mèo sinh bằng pipeline SDF trong Blender, xem [ASSET_PRODUCTION_GUIDE.md](ASSET_PRODUCTION_GUIDE.md) | Footprint đúng theo cấu trúc, ít công. |
