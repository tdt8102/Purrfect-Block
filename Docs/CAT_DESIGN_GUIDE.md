# CAT_DESIGN_GUIDE: Purrfect Blocks

Hướng dẫn thiết kế nhân vật mèo và thư viện hình dạng. Nguyên tắc số 1: **mèo là hình thể của polyomino**, không phải khối vuông gắn mặt mèo; nhưng footprint luôn đúng từng ô.

## 1. Thư viện hình dạng (Cat Shape Library)

Vì không có xoay, mỗi **hướng** là một `ShapeId` riêng. Library lõi gồm **37 hướng thuộc 15 họ thiết kế** (13 họ gốc, cộng J và Z là gương của L và S); mỗi **hướng** có một body mesh **sinh trực tiếp từ footprint của hướng đó** (không xoay mesh gốc: đầu luôn phải hướng về camera; xem ASSET_PRODUCTION_GUIDE §1.1). Quy ước: `Row` tăng xuống dưới, `Col` tăng sang phải, toạ độ chuẩn hoá có ô nhỏ nhất ở (0,0).

| Family (tên mèo) | Hình | Ô | Số hướng | Ghi chú nhận dạng |
|---|---|---|---|---|
| Single Cat | 1×1 | 1 | 1 | Mèo tròn, đầu và thân gộp, mũm nhất |
| Short Cat | 1×2 | 2 | 2 (H, V) | Mèo nằm dài ngắn, đầu một đầu |
| Long Cat | 1×3 | 3 | 2 | Mèo nằm dài |
| Stretch Cat | 1×4 | 4 | 2 | Đang duỗi người |
| Extra Long Cat | 1×5 | 5 | 2 | Duỗi hết cỡ, mèo "bánh mì dài" |
| Chubby Cat | 2×2 | 4 | 1 | Ngồi bánh bao |
| Big Chubby Cat | 3×3 | 9 | 1 | Mèo khổng lồ ngồi tròn, đầu ở một góc |
| Sleeping Cat | 2×3 / 3×2 | 6 | 2 | Nằm ngủ chữ nhật |
| Curled Mini | L 3 ô | 3 | 4 | Cuộn nhẹ |
| Curled Cat | L tetromino (+ J gương) | 4 | 4 (L) + 4 (J) = 8 | Đuôi cuộn theo chữ L |
| Relaxing Cat | T | 4 | 4 | Hai tay dang ra, nằm thư giãn |
| Twisted Cat (S) / Lazy Cat (Z) | S, Z | 4 | 2 + 2 = 4 | Vặn mình |
| Big Curled | L 5 ô (cạnh 3) | 5 | 4 | Mèo cuộn lớn |
| **Tổng** | | | **37** | 37 mesh sinh tự động (13 thiết kế gốc) |

Phân phối spawn mặc định (`spawnWeight`) nằm trong `CatShapeDefinition`, chỉnh theo độ khó trong `DifficultyProfile`.

**Biến thể bổ sung (Phase 4+, cần duyệt từng cái):** T5, Plus, U, P-pentomino, v.v. Mỗi shape mới **phải** chạy lại [`Tools/phase0/shape_library_check.py`](../Tools/phase0/shape_library_check.py) (thêm vào `FAMILIES`) để chứng minh mọi mảnh sau Partial Clear vẫn nằm trong library (hoặc chấp nhận phân rã tham lam), rồi chạy test `Partial_Clear_AllScenarios`.

### Kết quả kiểm chứng Partial Clear (Phase 0, đã chạy)

```
library orientations: 37
scenarios: 513   unresolved fragments: 0
fragment size histogram: 1:323  2:168  3:84  4:20  6:4
```

Mọi mảnh còn lại của mọi shape lõi đều là shape hợp lệ trong library. Chi tiết thuật toán: [ARCHITECTURE.md §7](ARCHITECTURE.md#7-partial-cat-clear).

## 2. Quy tắc footprint (cứng, kiểm bằng tool)

| # | Quy tắc |
|---|---|
| F1 | Mọi đỉnh mesh nằm trong hợp các lăng trụ ô của shape, thu vào ~4% mỗi cạnh (để hai mèo cạnh nhau không chạm nhau). Tool `ValidateFootprint` fail nếu có đỉnh ngoài. |
| F2 | Đầu nằm trên **một ô chỉ định** (head cell) của shape; tai nằm hoàn toàn trong ô đó. Không có tai/đuôi/chân nhô sang ô khác ngoài footprint. |
| F3 | Đuôi vắt **trên lưng hoặc dọc thân, trong footprint**; không thò ra ngoài biên. |
| F4 | Chiều cao: thân ≤ 0.6 ô; đầu, tai và đuôi ≤ **0.95** ô (nới từ 0.85 sau thử nghiệm Phase 1: ở camera 65° vật cao h chỉ che `0.42h` ô phía sau). |
| F5 | Mỗi ô phải đọc được: có **cell cue** (nếp gấp/lõm mềm ở ranh giới ô trên lưng, độ sâu ~0.03 ô) để đếm ô ngay cả với thân dài hoặc 3×3. Không dùng đường kẻ cứng. |
| F6 | Silhouette nhìn từ trên xuống phải phản ánh đúng polyomino (kể cả chỗ lõm của L, T, S, Z). |
| F7 | Thân mèo bo tròn liên tục (không cạnh sắc); các phần nối giữa ô là cổ nối mềm, không khe hở. |
| F8 | Cosmetic (breed, màu, phụ kiện) tuân thủ F1–F6; phụ kiện nằm trong footprint (nơ, mũ nhỏ trên đầu, khăn quanh cổ). |

## 3. Cách mỗi hình dạng "uốn" thành mèo

Một thân mèo = **chuỗi/khối các "đoạn thân" mũm mĩm tròn**, mỗi ô là một đoạn. Hợp các đoạn được **smooth-union** để thành một khối liền mạch (xem [ASSET_PRODUCTION_GUIDE.md](ASSET_PRODUCTION_GUIDE.md)). Quy tắc ví dụ:

| Family | Bố cục thân | Đầu | Đuôi |
|---|---|---|---|
| Short/Long/Stretch/Extra Long | Thân dài như bánh mì, bụng đệm đều | Ô đầu mút, nghiêng nhẹ | Cuộn trên lưng ở mút kia |
| Chubby | Bánh bao 2×2, hai chân trước thấy ở mép | Một ô góc, hơi nghiêng | Cuộn quanh một cạnh trong footprint |
| Big Chubby | Gò lớn, vai tròn | Ô trung tâm hoặc góc theo thiết kế (chốt ở Master Cat) | Quấn quanh thân |
| Sleeping | Nằm ngủ, mắt nhắm | Ô đầu ở một đầu, gối đầu lên chân | Gập trên lưng |
| Curled/Curled Mini/Big Curled | Thân gập tại góc L, cổ nối mềm | Ô đầu ở mút cánh ngắn | Cuộn trên đoạn dài |
| Relaxing (T) | Thân ngang, "chân" T là phần bụng/chân thò xuống | Đầu ở ô giữa của chân T hoặc đầu thanh ngang | Dọc thanh ngang |
| Twisted/Lazy (S/Z) | Thân vặn nhẹ ở giữa | Ô đầu ở mút | Theo đường cong của S/Z |

Head cell, hướng đầu và vị trí đuôi của từng hướng nằm trong `CatShapeDefinition` (anchor), tránh hard-code trong code.

## 4. Đặc điểm nhân vật (chibi)

Cơ thể mũm mĩm, chân ngắn, đầu tròn, tai nhỏ, má phúng phính, đuôi mềm; mắt và miệng tối giản nhưng biểu cảm; silhouette tròn, hữu cơ. Không dùng tỷ lệ mèo thật.

Mắt là hai chấm/vòng cong đơn giản, miệng chữ "ω" nhỏ; má hồng nhẹ theo giống. Biểu cảm làm bằng **face atlas** (xem §6).

## 5. Giống mèo

Dùng chung mesh, texture mask, material; giống = **palette + pattern mask + material variant** (xem SHADER_GUIDE: kênh mask R/G/B).

| Giống | Màu chủ đạo (token) | Hoa văn (phục vụ nhận biết không bằng màu) | Ghi chú tương phản vs Board Inset |
|---|---|---|---|
| Orange Tabby | Peach | Sọc cam đậm trên lưng + mặt "M" | 2.77 |
| Grey Tabby | xám sáng `#B8B6BE` | Sọc xám đậm | Xám trung (#9A9AA6) chỉ 1.72, **dùng ≥ `#B8B6BE` (2.39)** |
| Cream Cat | Cream `#F6E3C0` | Trơn, má hồng | 3.8 |
| White Cat | `#FAF6F0` | Trơn, tai hồng | 4.45 |
| Black Cat | than `#3D3841` | Trơn, mắt sáng | `#4F4A54` chỉ 1.8 nên **dùng ≤ `#3D3841` (2.38)**, rim sáng bắt buộc |
| Tuxedo | than + trắng | Ngực/chân trắng, "nơ" lông | Như Black |
| Calico | trắng + Peach + than | Mảng đốm lớn ba màu | |
| British Shorthair | Pastel Blue | Trơn, má to | 2.72 |
| Scottish Fold | Cream/Peach | Tai cụp (tai gập vào trong footprint) | |
| Siamese | Cream thân + điểm nâu đậm `#5A4636` | Mặt nạ + tai/chân/đuôi sẫm | Điểm nâu phải đủ tối so với board |
| Ragdoll | Cream + Lavender | Mặt nạ + chân trắng | |
| Persian | `#E8D9C8` | Trơn, mặt dẹt, lông xù (chỉ bằng form) | 3.47 |

Các số tương phản là phép tính WCAG ở Phase 0 chưa có ánh sáng; Phase 1 đo lại trong engine. Giống mở khóa dần (xem GDD §7).

## 6. Biểu cảm và personality

**Biểu cảm (7):** Happy, Sleeping, Surprised, Confused, Excited, Slightly Angry, Relaxed. Mặt là **submesh riêng** dùng material từ face atlas dùng chung, đổi biểu cảm bằng đổi material dùng chung (không MaterialPropertyBlock). Chớp mắt = frame phụ của atlas.

**Personality (8)** chỉ ảnh hưởng trình bày:

| Personality | Tempo thở | Idle đặc trưng | Biểu cảm mặc định | Phản ứng khi đặt |
|---|---|---|---|---|
| Sleepy | chậm | Ngáp, cuộn tròn | Relaxed/Sleeping | Ngủ nhanh |
| Lazy | chậm | Duỗi chân, nằm ườn | Relaxed | Squash lớn, chậm hồi |
| Happy | vừa | Vẫy đuôi, đung đưa | Happy | Nảy nhẹ |
| Curious | vừa | Nghiêng đầu, động tai | Surprised nhẹ | Nhìn quanh |
| Grumpy | vừa | Vẫy đuôi gắt, hừ | Slightly Angry | Hừ một tiếng rồi dịu |
| Shy | chậm | Co người, che mặt | Relaxed | Rúc vào |
| Playful | nhanh | Giật đuôi, nhún | Excited | Nảy nhiều |
| Hungry | vừa | Liếm môi, nhìn bát | Happy | Meow đòi ăn |

Hành vi idle: thở nhẹ, chớp mắt, vẫy đuôi, cử động tai, ngáp, duỗi chân, cuộn tròn, meow nhẹ (xác suất thấp, cooldown dài, có biến thể và pitch, không lặp gây khó chịu). Trong Classic: **chỉ trình bày**, không đổi luật hay xác suất sinh shape. Adventure có thể mở rộng sau (cần duyệt).

## 7. Phụ kiện

Bow, Small hat, Scarf, Ribbon, Flower, Collar. Gắn vào socket của đầu/cổ trong footprint (F8). Chỉ cosmetic. Mỗi phụ kiện một mesh nhỏ dùng chung giữa các giống (có biến thể màu).

## 8. Quy trình duyệt từng shape mới

1. Có trong `CatShapeDefinition` (toạ độ, head cell, anchor đuôi).
2. Chạy kiểm chứng library + Partial Clear.
3. Sinh body mesh, chạy `ValidateFootprint`.
4. Test silhouette 96 px/ô và camera 65°.
5. Chỉ khi pass mới nhập vào `ShapeLibrary` và spawn weight.
