# Kế hoạch kiểm thử Purrfect Blocks

**Phase 0 · Kế hoạch.** Luật và fixture mặc định theo [GDD §3–5](GDD.md#3-luật-classic-mode). Unity 6000.3.16f1, URP, Android/iOS, portrait 1080×1920. Domain là pure C#, asmdef `noEngineReferences: true`, chạy EditMode không cần scene. Gameplay dùng PCG32 qua `IRandom`; save lưu cả trạng thái RNG.

## Kim tự tháp test

| Tầng | Phạm vi và vị trí |
|---|---|
| Unit + property/fuzz (nhiều nhất) | Unity Test Framework, `Assets/_Game/Tests/EditMode`, test Domain/Gameplay và save qua thư mục tạm. |
| Simulation | Test harness EditMode chạy batchmode không mở Editor UI. Logic pure C# có thể chạy bằng runner .NET độc lập ngoài Unity với cùng fixture và cấu hình. |
| PlayMode | `Assets/_Game/Tests/PlayMode`, kiểm tra scene, prefab, input và đồng bộ view. |
| Visual QA | Duyệt ảnh/video từng fixture có rủi ro, đối chiếu lưới và các bước PlayMode. |
| Device (ít nhất) | Smoke test, gián đoạn hệ điều hành và benchmark trên Android/iOS thật. |

- [ ] Ưu tiên test tầng thấp nhất bắt được lỗi. Ghim seed, config và phiên bản shape library. Khi fail, lưu seed, replay và trạng thái tại nước lỗi.
- [ ] Dùng Unity Test Framework và công cụ miễn phí sẵn có. Package bổ sung như Memory Profiler cần xin duyệt trước.

## Bộ test bắt buộc

| ID | Kiểm thử | Tiêu chí pass |
|---|---|---|
| U01 | BoardModel khởi tạo | 8×8, 64 ô trống, bitboard bằng 0, bảng instance rỗng. |
| U02 | CatShape và PlacementValidator | Đặt hợp lệ ở giữa/sát mép cập nhật đúng `catInstanceId`, `localIndex`, `colorId` và bitboard. Từ chối piece không còn trong tray ở luồng Gameplay, vượt biên cả bốn phía và overlap. Board, tray, điểm và RNG giữ nguyên sau lần đặt sai. |
| U03 | LineClearSystem, từng hàng/cột | Hàng đủ 8/8 clear đúng 8 ô. Cột đủ 8/8 clear đúng 8 ô. Line 7/8 và tọa độ ô còn lại giữ nguyên. |
| U04 | Multi-line và giao nhau | Clear đồng thời mọi line đầy từ cùng snapshot sau đặt. Hai hàng đầy clear 16 ô. Một hàng + một cột giao nhau tính 2 line và đúng 15 ô duy nhất. |
| U05 | PartialClearResolver | Tham số hóa toàn bộ 513 kịch bản từ [script shape library](../Tools/phase0/shape_library_check.py). Tập ô mảnh rời đúng bằng tập ô gốc trừ ô clear, không trùng, giữ tọa độ. Mọi footprint khớp library, giữ breed/color. Cùng input cho cùng kết quả kể cả khi thay seed/trạng thái RNG. |
| P01 | Footprint mesh/prefab (PlayMode) | Overlay grid với prefab ở pose chuẩn, kiểm pivot và bounds chiếu lên board so với envelope của footprint. Kiểm silhouette ở ô khuyết và từng hướng. Breed, skin và accessory giữ cùng footprint logic. |
| U06 | GameOverValidator | Chỉ duyệt piece còn trong tray qua mọi anchor. Một piece còn đặt được thì tiếp tục. Chỉ piece đã dùng đặt được thì Game Over. Tray hết sinh hand mới rồi kiểm hand đó. |
| U07 | ScoreSystem | Điểm đặt = số ô. Fixture clear 1/2/3/4/5/6+ line lần lượt 10/30/60/100/150/210 trước multiplier. Hai line ở ComboCount 2 thêm 37 điểm clear (30 × 1.25, floor). Điểm đặt tính riêng. |
| U08 | ComboSystem | Một lần đặt clear nhiều line chỉ tăng combo 1. Hai miss liên tiếp giữ combo, miss thứ ba reset. Clear reset MissCount. Multiplier theo config, mặc định `[1.0, 1.0, 1.25, 1.5, 1.75, 2.0]`, clamp ở cuối bảng. |
| U09 | Perfect Clear | Clear để board rỗng cộng thêm 500 theo config, ngoài điểm đặt và clear thường. Còn một ô thì không có bonus. |
| U10 | SaveService round-trip giữa ván | JSON có version. Reload fixture có fragment giữ board/instance, breed/color, tray, điểm/combo và trạng thái PCG32. Chạy tiếp cùng replay cho cùng kết quả. |
| U11 | Save version migration | Mỗi version cũ được hỗ trợ có fixture. Load ra dữ liệu tương đương ở schema hiện tại, điền default theo quy tắc migration đã duyệt. Save/load lại vẫn giữ tiến độ. |
| U12 | Corrupt save và atomic write | JSON cắt cụt, field sai kiểu, tham chiếu lỗi hoặc version chưa hỗ trợ trả lỗi có kiểm soát, không crash. Mô phỏng ngắt trước/sau rename để load được snapshot đã commit cũ/mới tương ứng. File tmp dở dang không thay thế save hợp lệ. |
| U13 | Seed reproducibility | Cùng seed, config và chuỗi nước đi cho cùng board, hand, score từng bước. Kiểm dependency/source của Domain/Gameplay để cấm `UnityEngine.Random` và `System.Random`. |
| U14 | CatGenerator, BoardAnalyzer, DifficultyManager | Replay phủ Random/Weighted/Board-aware/Rescue/Challenge. Hand đủ 3 piece hợp lệ trong library. Đối chiếu BoardAnalyzer với oracle vét cạn trên fixture. Rescue có ≥1 piece đặt được khi library có ít nhất một placement hợp lệ. Generator chạy trong budget đã duyệt, gồm fixture board chật/phân mảnh. |
| U15 | Daily Weighted | Với cùng seed ngày UTC và cùng config, dùng replay khác nhau để tạo board khác nhau. So sánh theo chỉ số hand, các shape/hướng và thứ tự phải giống hệt giữa các lượt chơi, kể cả sau Resume. |
| U16 | Generator độc lập monetization | Kiểm tra chữ ký interface, DTO, dependency qua reflection hoặc source review. Không có đầu vào hay đường truy cập trạng thái ad, IAP, ví hoặc số lần thua. |

**Fixture library.** 37 hướng, 13 family: Single, Short, Long, Stretch, ExtraLong, Chubby 2x2, BigChubby 3x3, Sleeping 2x3, CurledMini L3, Curled L4/J4, Relaxing T, Twisted S/Z, BigCurled 5 ô. Script Phase 0 đã kiểm 513 kịch bản, 0 mảnh ngoài library.

## Property/fuzz

- [ ] Sinh chuỗi nước hợp lệ và lần thử đặt sai với seed cố định. Kiểm sau đặt, clear, sinh hand và reload. Dựng lại bitboard từ cell array và so khớp từng bit.
- [ ] Mỗi ô có `catInstanceId` trỏ đến instance tồn tại. Đối chiếu ngược footprint, anchor và `localIndex` của mỗi instance với cell array, mỗi ô chỉ có một chủ sở hữu.
- [ ] So hợp các placement hợp lệ và tập ô clear với oracle vét cạn. Khi fail lưu seed, config và replay ngắn nhất tái hiện được.

## Simulation bots và báo cáo

| Bot | Chính sách |
|---|---|
| Random | Chọn ngẫu nhiên đều trong các cặp piece–vị trí hợp lệ. |
| Casual | Ưu tiên clear với nhiễu có seed. Thường chọn thứ tự piece kém hơn thứ tự tốt nhất hiện thấy. |
| Skilled | Greedy một nước theo heuristic ưu tiên clear, ít lỗ và ít biên răng cưa. |
| Expert | Duyệt cả 3! thứ tự của hand đầy. Xét mọi vị trí hợp lệ khi mở rộng mỗi trạng thái, dùng beam search để giữ các nhánh tốt qua cả hand và ưu tiên occupancy thấp. Ghim beam width và tie-break. |

Chạy N ván cho mỗi cặp bot × độ khó với cùng danh sách seed cố định (đề xuất N = 1.000), tách RNG bot khỏi RNG gameplay. Ghim trần số nước trước khi chạy. Ván chạm trần đánh dấu censored. Xuất CSV theo ván và CSV/JSON tổng hợp theo bot × độ khó, kèm seed, config, version fixture, host và trần số nước.

| Cột/trường | Định nghĩa |
|---|---|
| Average Score | Điểm trung bình tại Game Over hoặc trần nước, ghi rõ tỷ lệ censored. |
| Average Session Length | Số placement trung bình đến Game Over/trần nước. |
| Number of Placements | Số lần đặt hợp lệ, theo ván và tổng. |
| Line Clear Frequency | Số lần đặt clear ≥1 line / tổng placement. |
| Combo Frequency | Số lần đặt clear và đạt ComboCount ≥2 / tổng placement. |
| Game Over Rate | Số ván vào Game Over / số ván bắt đầu trong trần đã ghi. |
| Immediate Dead Hand Rate | Số hand mới có 0 nước hợp lệ ngay lúc sinh / tổng hand mới. |
| Board Occupancy | Tỷ lệ ô có mèo / 64 ngay sau resolve mỗi placement, báo mean và p95. |
| Shape Distribution | Số lượng và tỷ lệ piece sinh theo shape/hướng và family. |
| Generation Time | Mean/p95/max ms mỗi lần sinh hand, dùng đồng hồ monotonic khi đã warm-up. |
| Soft-lock Rate | Tỷ lệ ván có ít nhất một trạng thái ổn định với tray còn piece, 0 placement theo oracle nhưng luồng vẫn ở trạng thái chơi, chưa chuyển Game Over sau khi xử lý hết transition. Đếm cả board trống nhiều nhưng phân mảnh. Ghi số ô trống và hand để chẩn đoán. Dead hand chuyển Game Over đúng không tính vào chỉ số này. |

**Ngưỡng đề xuất, sẽ hiệu chỉnh sau lần chạy đầu.** Áp dụng cho Classic với bot Skilled để so độ khó. Báo đủ chỉ số cho cả bốn bot.

| Độ khó | Average Session Length tối thiểu (nước) | Immediate Dead Hand Rate tối đa | Soft-lock Rate tối đa |
|---|---:|---:|---:|
| Beginner | 60 | 0.5% | 0% |
| Easy | 50 | 1% | 0% |
| Normal | 40 | 2% | 0% |
| Hard | 30 | 3% | 0% |
| Expert | 20 | 5% | 0% |

- [ ] Mọi độ khó phải đạt 0 vi phạm invariant. Ghi nhận ngân sách sinh hand bằng ms sau khi thống nhất phần main-thread dành cho generator và thiết bị tham chiếu. Luật hand thứ ba trong GDD còn thiếu định nghĩa định lượng cho “gần như không còn chỗ”.
- [ ] Lưu baseline đã duyệt gồm seed, config, fixture, build, host và CSV/JSON. Khi đổi generator/score, chạy lại cùng seed và dùng bootstrap ghép cặp theo seed với CI 95% cho chênh lệch các chỉ số chính. Nếu CI cho thấy giảm vượt dung sai đã duyệt hoặc vi phạm ngưỡng cứng, giữ gate đỏ. Chỉ cập nhật baseline khi thay đổi cân bằng đã được duyệt.

## PlayMode và Visual QA

| Checklist | Cách kiểm |
|---|---|
| ☐ Model khớp footprint | Chạy P01 và duyệt overlay lưới ở góc camera gameplay, gồm shape lõm và fragment. |
| ☐ Animation bám grid | Quay từng frame của place/clear. Điểm neo của mèo đã đặt khớp ô và pose cuối trở về đúng footprint. |
| ☐ Mèo không xuyên nhau bất hợp lý | Duyệt video board chật, nhiều idle và clear đồng thời. Dừng ở frame biến dạng mạnh nhất để kiểm. |
| ☐ Partial clear không gây hình ảnh bị cắt phản cảm | Duyệt chuyển tiếp từ mèo nguyên sang fragment. Mảnh có silhouette hoàn chỉnh, ô clear thể hiện mèo đi ngủ/nhận thưởng. |
| ☐ Input trong lúc animation | Bắt đầu kéo piece tiếp theo giữa clear, thả hợp lệ và xác minh board/điểm cập nhật ngay, không rơi hay nhân đôi input. |
| ☐ Ghost đúng | Replay pointer vào mép, góc, ô chồng và vị trí có snap assist. So anchor/ô ghost và trạng thái hợp lệ với validator ngay frame nhận pointer. |
| ☐ View khớp Model | Debug gọi `BoardView.AssertMatchesModel` sau đồng bộ view của place/clear/refill/resume. So từng ô, gồm fragment. FX tạm thời không tính là occupancy. |
| ☐ Reduce Motion + High Contrast | Thử riêng và kết hợp. Reduce Motion bỏ squish mạnh/shake/bounce lớn, vẫn đọc được ghost và feedback. High Contrast tăng tương phản và phân biệt ghost hợp lệ/không hợp lệ bằng viền/chấm/biểu tượng khi xem ảnh xám. |

## Thiết bị thật

- [ ] Android/iOS theo tier đã xác nhận. Thử portrait 16:9, 21:9 và tablet 4:3, notch/safe area, text scale, vùng chạm 48dp theo GDD và thao tác một tay. Thử bật/tắt riêng Music, SFX, Vibration, chơi Classic offline.
- [ ] Monkey test cơ bản với chuỗi thao tác có seed hoặc video tái hiện. Tap nhanh, kéo đa điểm, kéo ra ngoài, đổi focus, pause/resume lặp. Không crash, treo, đặt lặp, kẹt pointer hoặc sai board.
- [ ] Cuộc gọi giả lập/đến, background rồi resume trong lúc kéo và clear. Touch cũ được hủy an toàn. View, board, tray và điểm khớp trạng thái đã commit.
- [ ] Kill app giữa ván, gồm lúc ghi save và sau clear tạo fragment. Mở lại qua Resume, so với snapshot commit gần nhất và replay nước tiếp theo để xác nhận cả RNG.
- [ ] Chạy benchmark theo [Performance Budget](PERFORMANCE_BUDGET.md), đính kèm log và capture của từng thiết bị.

## Cổng QA theo phase

Các gate QA dưới đây bổ sung cho [ROADMAP.md](ROADMAP.md) (số phase khớp Roadmap). Gate trước phải tiếp tục xanh khi qua gate sau.

| Phase | Bằng chứng QA cần xanh |
|---|---|
| 0 | `shape_library_check.py` pass (513 kịch bản, 0 mảnh ngoài library); TEST_PLAN và PERFORMANCE_BUDGET được duyệt. |
| 1 (Visual PoC) | P01 trên 3–5 shape PoC; PlayMode smoke kéo–thả trên máy thật; capture hiệu năng thiết bị Mid và Low đối chiếu ngân sách. |
| 2 (Core Gameplay) | U01–U06 và property/fuzz xanh; U05 chạy đủ 513 kịch bản; U10 round-trip cơ bản. |
| 3 (Intelligent) | U07–U09, U13, U14, U16 xanh; simulation 4 bot × 5 độ khó có baseline được duyệt. |
| 4 (Visual Production) | P01 và Visual QA xanh trên mọi asset/animation đưa vào build; U15 chuẩn bị khi có Daily. |
| 5 (Classic hoàn chỉnh) | U10–U12 đầy đủ (save/migration/corrupt); PlayMode, accessibility, gián đoạn thiết bị, Resume sau kill app, benchmark đạt theo tier. |
| 6 (Content) | U15 (Daily parity) và regression Classic khi thêm mode/nội dung. |
| 7 (Commercial) | U16 và regression Classic offline với mock/live ad-IAP tương ứng build; frequency cap có test; hiệu năng bản phát hành. |
| 8 (QA & Release) | Toàn bộ suite xanh, ma trận thiết bị, soak 10 phút, build Android/iOS chạy trên máy thật. |

## CLI và báo cáo

Sau khi có Unity project, tạo thư mục báo cáo trong repo và thay hai placeholder bằng đường dẫn tuyệt đối.

```bash
/home/thaotd/Unity/Hub/Editor/6000.3.16f1/Editor/Unity \
  -batchmode -nographics -runTests -testPlatform EditMode \
  -projectPath "<path>" -testResults "<xml>"
```

- [ ] Với PlayMode, dùng `-testPlatform PlayMode` và XML riêng. Với simulation EditMode, lọc suite theo tên đã đăng ký bằng `-testFilter`. Xác nhận XML có đúng suite, có test chạy và không có failure.
- [ ] Đề xuất `qa-reports/<build>/<run>/` cho XML, log, CSV/JSON, ảnh/video và Profiler capture. Loại báo cáo lớn khỏi Git, lưu dưới dạng QA/CI artifact và giữ đường dẫn trong baseline.
