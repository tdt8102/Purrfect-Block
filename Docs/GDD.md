# GDD: Purrfect Blocks

Trạng thái: **Bản nháp Phase 0, chờ duyệt.** Mọi con số điểm, trọng số, ngưỡng ở đây là **giá trị khởi đầu**, nằm trong ScriptableObject và sẽ chỉnh bằng simulation bot ([TEST_PLAN.md](TEST_PLAN.md)).

## 1. Tầm nhìn

Một game giải đố đơn giản để học, có chiều sâu để giỏi lên, và cảm giác chạm thỏa mãn như bóp một món đồ chơi plush. Người chơi không "đặt khối", họ "đưa những chú mèo mũm mĩm về chỗ ngủ".

**Trụ cột thiết kế (dùng để xử lý mọi tranh luận):**

1. **Đọc được trước, đẹp sau.** Board, footprint của mèo, ghost preview phải đọc được ngay trên màn hình 5.5" ở khoảng cách tay. Khi decoration xung đột với readability thì bỏ decoration.
2. **Mềm và có phản hồi.** Mọi tương tác có squash/stretch, âm thanh mềm, haptic nhẹ. Phản hồi chỉ là hình ảnh và âm thanh, không bao giờ đổi trạng thái gameplay.
3. **Công bằng và không áp lực.** Không đồng hồ, không ép xem quảng cáo, không đổi luật ngầm. Thua là do lựa chọn của người chơi hoặc vận may, không phải do hệ thống trừng phạt.
4. **Không có bạo lực.** Mèo không bị phá, cắt, nổ. Clear = mèo vui vẻ đi ngủ hoặc nhận thưởng.

**Đối tượng:** người chơi casual 16–60 tuổi, phiên chơi 3–10 phút, một tay, chơi lúc nghỉ ngơi.

## 2. Vòng lặp chơi

```
Thấy 3 mèo → chọn mèo → kéo lên board → thả → (clear?) → điểm/combo
   ↑                                                            │
   └── hết 3 mèo thì sinh bộ mới ←── còn mèo đặt được? ─Không→ Game Over → thưởng/Revive → ván mới
```

Vòng ngoài: điểm cao → mở khóa giống mèo, màu, phụ kiện, theme phòng → muốn thử lại và sưu tập.

## 3. Luật Classic Mode

| # | Luật |
|---|---|
| R1 | Board 8×8, ban đầu trống. |
| R2 | Mỗi lượt có 3 cat piece trong tray. Người chơi đặt theo thứ tự tùy ý. |
| R3 | Không xoay piece. Mỗi hướng là một shape riêng (xem [CAT_DESIGN_GUIDE.md](CAT_DESIGN_GUIDE.md)). |
| R4 | Một vị trí hợp lệ khi mọi ô của piece nằm trong board và trống. Không chồng lấn. |
| R5 | Sau mỗi lần đặt, mọi hàng và cột được lấp đầy 8/8 ô sẽ clear **đồng thời**. |
| R6 | Nhiều hàng và cột clear cùng lúc. Ô giao nhau chỉ clear và tính **một lần**. |
| R7 | Các ô còn lại **đứng yên**, không rơi xuống. |
| R8 | Khi dùng hết 3 piece thì sinh bộ 3 mới. |
| R9 | Game Over khi **không piece nào còn trong tray** đặt được hợp lệ ở bất kỳ vị trí nào. Kiểm tra ngay sau khi đặt và sau khi sinh bộ mới. |
| R10 | Không giới hạn thời gian suy nghĩ. Không đồng hồ đếm ngược. |
| R11 | Perfect Clear: sau khi clear mà board trống hoàn toàn. |

Clear một phần polyomino (mèo nằm vắt qua hàng bị clear nhưng một phần ở hàng khác): xem [ARCHITECTURE.md §7](ARCHITECTURE.md#7-partial-cat-clear). Về gameplay, **mỗi ô là một ô độc lập**; mèo chỉ là lớp trình bày.

**Personality, breed, màu, phụ kiện trong Classic chỉ ảnh hưởng trình bày.** Chúng không đổi luật, không đổi xác suất sinh shape.

## 4. Điểm và Combo

Mọi giá trị nằm trong `ScoringConfig` và `ComboConfig` (ScriptableObject).

**Điểm đặt:** `1 điểm × số ô của piece`.

**Điểm clear:** `LineScores[số hàng + số cột clear]` rồi nhân `ComboMultiplier`.

| Số line | 1 | 2 | 3 | 4 | 5 | 6+ |
|---|---|---|---|---|---|---|
| LineScores (khởi đầu) | 10 | 30 | 60 | 100 | 150 | 210 |

Số line đếm hàng và cột riêng (một hàng và một cột = 2 line). Số ô clear dùng cho thống kê và VFX là **số ô duy nhất** (hàng + cột giao nhau là 15 ô, không phải 16).

**Combo (luật rõ ràng):**

- `ComboCount` tăng 1 mỗi lần đặt có clear ≥ 1 line.
- Lần đặt không clear làm tăng `MissCount`. Khi `MissCount > ComboGraceMoves` (mặc định **2**, tức combo sống qua tối đa 2 lần đặt không clear liên tiếp) thì `ComboCount = 0`.
- Lần đặt có clear đặt lại `MissCount = 0`.
- `ComboMultiplier = ComboMultipliers[min(ComboCount, Length-1)]`, mặc định `[1.0, 1.0, 1.25, 1.5, 1.75, 2.0]` (chỉ số = ComboCount; combo đầu tiên chưa có thưởng).
- Điểm clear = `LineScores[n] × ComboMultiplier`, làm tròn xuống.

**Perfect Clear:** `+500` (cấu hình), cộng thêm điểm clear thường.

**High Score:** lưu cục bộ, theo từng mode. Daily Challenge có best riêng theo ngày.

**Feedback text** (ưu tiên từ trên xuống, chỉ hiện một dòng):

| Điều kiện | Text |
|---|---|
| Perfect Clear | Sweet Dreams! |
| ComboCount ≥ 3 | Cozy Combo! |
| ≥ 4 line | Meowmazing! |
| 3 line | Purrfect! |
| 2 line | Paw-some! |
| 1 line | Lovely! |

Phase 4 sẽ thêm biến thể text và localization (xem §12).

## 5. Sinh piece (tóm tắt, chi tiết ở ARCHITECTURE §6)

Strategy: Random, Weighted, Board-aware, Rescue, Challenge. Độ khó: Beginner, Easy, Normal, Hard, Expert. Seeded RNG cho mọi thứ.

Nguyên tắc công bằng (ràng buộc cứng):

- Generator không nhìn thấy trạng thái quảng cáo, IAP, ví, số lần thua.
- Hand thứ ba không được "chắc chắn không đặt được" trừ khi board đã gần như không còn chỗ. **Rescue không đảm bảo thắng**, chỉ đảm bảo ít nhất một piece trong hand đặt được ngay khi có thể (chống "dead hand" vô lý).
- **Daily Challenge dùng Weighted (không Board-aware)** để mọi người nhận **cùng chuỗi piece** với cùng seed. Board-aware phụ thuộc nước đi nên không so sánh công bằng được.

## 6. Chế độ chơi

### 6.1 Classic (Phase 2–5, ưu tiên cao nhất)
Vô tận, High Score, Adaptive Generator, auto save sau mỗi lần đặt, Resume khi mở lại, offline.

### 6.2 Daily Challenge (Phase 6)
Seed cố định theo ngày: `seed = Hash(UTC date "YYYYMMDD" + salt)`. Luật như Classic, generator Weighted. Có lịch, lịch sử hoàn thành, phần thưởng ngày. Offline: dùng giờ máy. Chống chỉnh giờ chỉ cần ở mức nhẹ (không có bảng xếp hạng online ở bản đầu, nên không cần chống gian lận).

### 6.3 Adventure (Phase 6)
Level thủ công, board có trạng thái ban đầu. Mục tiêu: đạt điểm, clear N hàng/cột, thu thập mèo theo giống, thu thập đồ chơi. Một số level giới hạn lượt. Mechanic mở rộng (Sleeping Cat, Hungry Cat, Toy Collector, Cardboard Box, Yarn Ball, Frozen Cushion, Special Cat, Obstacle Tile) được thêm dần dưới dạng `CellModifier` trong Domain, **không ảnh hưởng Classic**. Chỉ làm sau khi Classic hoàn chỉnh.

## 7. Cat Collection (Phase 6)

Album sưu tập: giống mèo, màu lông, phụ kiện (Bow, Small hat, Scarf, Ribbon, Flower, Collar), skin. Xem animation và biểu cảm trong Cat Detail, đặt tên riêng cho mèo. Mở khóa qua mốc điểm, số line, streak, Daily, achievement, mua cosmetic. **Không có gacha ngẫu nhiên có trả tiền.** Cosmetic không đổi footprint và không đổi luật.

Giống mèo: Orange Tabby, Tuxedo, Calico, British Shorthair, Scottish Fold, Siamese, Ragdoll, Persian, Black, White, Grey Tabby, Cream. Bản đầu (Phase 4) có 4 giống khởi đầu (Orange Tabby, Grey Tabby, Cream, White), các giống còn lại mở khóa dần.

## 8. Retention

Daily Login, Daily Challenge, Missions (3 nhiệm vụ nhẹ mỗi ngày), Achievements, Collection, Room Themes, Cosmetic Unlocks, Personal Records, Streak (có "khăn bảo vệ streak" mỗi tuần thay vì phạt nặng), Seasonal Events (Phase 7+).

## 9. Monetization (Phase 7, dùng Mock trước)

| Hạng mục | Quy tắc |
|---|---|
| Rewarded: Revive | Tối đa 1 lần mỗi ván (cấu hình). Revive: mèo trong vùng 3×3 đông nhất đi ngủ (clear, không tính điểm), sinh hand bằng Rescue. |
| Rewarded: phần thưởng thêm | Nhân đôi thưởng Daily, mở khóa cosmetic sớm. Luôn tùy chọn. |
| Interstitial | Chỉ tại điểm nghỉ tự nhiên: sau màn Game Over trước khi về Home hoặc ván mới. **Không** trong lúc kéo thả, animation clear, hay lúc đang có combo. |
| Frequency cap | Không có ad trong 3 ván đầu. Cooldown tối thiểu 180 giây giữa hai interstitial, tối đa N lần mỗi giờ (cấu hình). |
| Remove Ads (IAP) | Gỡ interstitial. Rewarded vẫn tự nguyện. |
| IAP khác | Premium Cat Skin Packs, Premium Room Themes, Cosmetic Packs. |
| Ràng buộc | Core gameplay chạy offline, không phụ thuộc ad. Generator **không** biết ad state. Interface Ad/IAP có Mock cho prototype. |

## 10. Giao diện và màn hình

Phong cách: UI bo tròn, panel kem ấm, viền gỗ, họa tiết vải, font bo tròn, icon theo chủ đề mèo, ít rối. Không dùng skin mặc định của Unity trong bản cuối.

| Màn hình | Mục đích | Phase |
|---|---|---|
| Splash | Logo, tải ban đầu | 5 |
| Home | Chơi Classic (nút chính), Daily, Adventure, Collection, Shop, Settings | 5 |
| Classic Gameplay | Xem bên dưới | 1–2 |
| Pause | Tiếp tục, Home, Settings | 5 |
| Game Over / Revive / New High Score | Tổng kết, Revive (nếu có), chơi lại | 5 |
| Tutorial | Tương tác 3 bước, ít chữ | 5 |
| Settings | Music, SFX, Vibration, Quality, Reduce Motion, High Contrast, Language | 5 |
| Adventure Map, Daily Challenge, Cat Collection, Cat Detail, Theme Selection, Shop, Statistics, Reward Popup | Content | 6–7 |

### 10.1 Concept màn hình Classic Gameplay (1080×1920)

Wireframe đầy đủ: [concepts/gameplay-screen-wireframe.svg](concepts/gameplay-screen-wireframe.svg). Bố cục theo vùng:

| Vùng | y (px @1080×1920) | Nội dung |
|---|---|---|
| Safe-area top | 0–80 | Chừa notch/status bar (đọc `Screen.safeArea`) |
| HUD | 80–330 | Trái: nút Settings (bánh răng bọc vải). Giữa: **Current Score** lớn. Dưới Score: High Score với icon vương miện nhỏ. |
| Combo/Feedback | 330–430 | Text "Paw-some!", chỉ số Combo. Overlay, không chiếm layout, nằm phía trên board |
| **Board** | 430–1330 | Khay gỗ 8×8 bo tròn, ngang ≈ 960 px, cell ≈ 112 px (trước khi nghiêng camera) |
| Tray | 1400–1780 | 3 slot ngang đều nhau, mỗi slot ≈ 340 px; piece thu nhỏ vừa slot |
| Safe-area bottom | 1780–1920 | Chừa home indicator. Không đặt tương tác ở đây |
| Background | toàn màn | Diorama phòng mèo ở **rìa**: cửa sổ, cây, sofa, thảm, đồ chơi. Không che board hoặc tray |

Quy tắc: board là trọng tâm thị giác (độ tương phản và độ sáng cao nhất ở giữa). Decoration rìa có độ bão hòa thấp hơn. Tray đủ cao để ngón tay không che piece khi chọn.

**Trạng thái board cần phân biệt rõ (không dựa vào màu đơn thuần):**

| Trạng thái | Biểu diễn |
|---|---|
| Ô trống | Lõm nhẹ, tông vải/gỗ |
| Ô có mèo | Thân mèo (có hoa văn theo giống) |
| Ghost hợp lệ | Footprint phẳng trên board, viền sáng mềm + chấm góc |
| Ghost không hợp lệ | Footprint viền đứt + biểu tượng nhỏ, tông đỏ nhạt (không dựa mỗi màu đỏ) |
| Hàng/cột sắp hoàn thành khi đặt piece này | Các ô còn lại của hàng/cột sáng ấm, các mèo trong đó "ngẩng đầu" nhẹ |

## 11. Tương tác kéo thả

Chi tiết số liệu ở [ANIMATION_GUIDE.md](ANIMATION_GUIDE.md).

- Hỗ trợ touch và mouse qua `IPointerSource`.
- Nhấc: mèo nâng lên, stretch nhẹ, meow ngắn, bóng đổ xa hơn, **dịch lên trên ngón tay** `LiftOffset ≈ 1.5 cell` (cấu hình) để không che board.
- Kéo: follow mượt (spring), nghiêng theo hướng chạy, ghost snap theo grid, highlight hàng/cột có thể hoàn thành.
- Thả hợp lệ: squash, bounce, âm mềm, chuyển sang pose thư giãn hoặc ngủ.
- Thả sai: lắc nhẹ, mặt bối rối, tự bay về tray. **Board không đổi.**
- Model-first: lần đặt được ghi vào Domain **ngay lúc thả**; animation chỉ là trình bày. Người chơi có thể nhấc piece tiếp theo ngay, không bị khóa input chờ animation clear.
- `SnapAssistRadius` (mặc định 0 = tắt): tùy chọn trợ giúp cho Beginner, chỉ dịch tới vị trí hợp lệ gần nhất nếu bật.

## 12. Accessibility

- Không truyền tải thông tin chỉ bằng màu: mỗi giống mèo có **hoa văn** riêng (sọc, đốm, hai màu...), ghost có hình dạng/viền khác nhau.
- High Contrast: tăng tương phản board/mèo, viền footprint.
- Reduce Motion: tắt squish mạnh, camera shake, bounce lớn; vẫn giữ phản hồi cơ bản.
- Tắt riêng Music, SFX, Vibration.
- Text scale, vùng chạm tối thiểu 48dp, hỗ trợ Safe Area và tỷ lệ 16:9 tới 21:9 (cả tablet 4:3 ở mức chấp nhận được).
- Localization-ready (string table). Ngôn ngữ ban đầu: English; Vietnamese là mục tiêu kế tiếp.

## 13. Ngoài phạm vi (khi chưa được duyệt)

Online leaderboard, multiplayer, tài khoản, xoay piece (chỉ có thể là mode riêng sau này), cốt truyện dài, camera xoay trong Classic.

## 14. Câu hỏi mở cho thiết kế

1. Luật combo mặc định (Grace = 2) có phù hợp? Sẽ kiểm bằng simulation.
2. Revive: clear vùng 3×3 đông nhất hay hand mới "dễ"? Đề xuất cả hai, đo bằng bot.
3. Có cho phép `SnapAssistRadius` bật mặc định ở Beginner không?
