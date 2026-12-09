# PHASE 2 REPORT: Core Gameplay

Trạng thái: **code và test tự động xong; chưa thử trên thiết bị; chờ bạn duyệt để đóng phase.**

## 1. Đã làm

| Hạng mục | Nơi |
|---|---|
| Line clear (hàng/cột/giao nhau, một snapshot) | `Domain/LineClearSystem.cs` |
| Partial Clear: tách mảnh clear/còn lại, xác định, không cấp phát | `Domain/PartialClearResolver.cs` |
| Bảng instance + tái dùng ID, bất biến `InstancesConsistent` | `Domain/BoardModel.cs` |
| Điểm, combo (grace), Perfect Clear | `Domain/ScoringRules.cs`, `GameEngine.ScoreMove`; số liệu ở `ScoringConfig` (SO) |
| Game Over chỉ xét piece còn trong tray | `Domain/GameOverValidator.cs`, `Gameplay/GameSession.cs` |
| Phiên chơi + generator đơn giản sau interface | `Gameplay/GameSession.cs`, `IHandGenerator.cs` |
| View: mảnh clear/còn lại, Game Over, text phản hồi | `PocGameView`, `PocHud`, `CatAnimationController` |

**Chơi trong Editor:** mở `Assets/_Game/Scenes/Phase2_Game.unity` rồi bấm Play (board trống, kéo mèo từ tray lên board bằng chuột). Dựng lại bằng menu `Tools > Purrfect > Phase 1 > Build everything` (dựng cả `Phase1_PoC` và `Phase2_Game`).

## 2. Bằng chứng

- EditMode **45/45** (Phase 1: 27, Phase 2: +18). PlayMode **13/13** (+3: scene game bắt đầu với board trống; tray theo camera khi đổi kích thước; cả ván qua view).
- U05: đúng **513** kịch bản (sinh lại trong test bằng cùng phép liệt kê với `Tools/phase0/shape_library_check.py`), mỗi kịch bản kiểm: hợp các mảnh = ô clear / ô còn lại, không chồng lấn, mỗi mảnh khớp shape library tại đúng anchor, cùng input cho cùng plan.
- Fuzz: 300 ván ngẫu nhiên, sau **mỗi** nước: bitboard = mảng ô, bảng instance khớp từng ô và `LocalIndex`, không còn hàng/cột đầy, occupancy mới = (cũ ∪ vừa đặt) − ô clear, điểm không giảm, ≤ 64 instance. Test cũng khẳng định fuzz có chạm clear (>100) và mảnh còn lại (>20).
- Determinism: cùng seed cho cùng ván; đổi số style (cosmetic) không đổi bàn cờ/điểm.
- PlayMode: bot chơi qua `PocGameView.PlaceFromTray` đến Game Over; `AssertMatchesModel` sau mỗi nước (khi còn đang animation) và sau khi dừng (đúng lưới); `Factory.RuntimeCreates == 0` (pool đủ); Game Over hiện và ẩn khi chơi lại.

## 3. Nợ từ Phase 1 đã xử lý

- Tái dùng ID instance: có (≤ 255, test 66 000 lượt đặt).
- `ScoringConfig`: có, ở `Assets/_Game/Configs/ScoringConfig.asset`.
- Định cỡ prewarm: Single 40, shape generator phát 6, shape chỉ là mảnh 3. Đo bằng test (bot đặt mỗi 80 ms) trên desktop, **chưa xác nhận trên thiết bị**.

## 4. Còn thiếu / hạn chế

1. **Chưa chơi trên thiết bị** (tiêu chí "một ván hoàn chỉnh trên thiết bị").
2. Hiệu năng vẫn hoãn theo quyết định ngày 2026-12-09 (xem CHANGELOG Phase 1). Phase 2 thêm 25 prefab mèo (đủ 37 shape) và pool lớn hơn nên số draw call/bộ nhớ chưa đo.
3. Mèo vừa thả bị clear một phần: mảnh xuất hiện ngay tại ô đích, chưa có "puff" che (R-07, Phase 2–4).
4. Generator ngẫu nhiên không nhìn board, nên Game Over đến sớm (bot trong test thua sau ~16 nước). Generator thích ứng là Phase 3.
5. Phân rã tham lam cho mảnh ngoài library chưa cài (chỉ cần với shape mở rộng).
6. Không có Save/Resume (Phase 5); U10 "round-trip cơ bản" trong cổng Phase 2 của TEST_PLAN chưa làm vì chưa có save: **cần bạn quyết định** hoãn sang Phase 5 hay làm bản tối thiểu ở đây.

## 5. Cách chạy lại

```
Unity -batchmode -nographics -projectPath . -executeMethod PB.Editor.PocBuild.BuildAll -quit   # dựng lại prefab + scene
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults qa-reports/editmode.xml
Unity -batchmode            -projectPath . -runTests -testPlatform PlayMode -testResults qa-reports/playmode.xml
```
