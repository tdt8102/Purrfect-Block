# ART_DIRECTION: Purrfect Blocks

Trạng thái: **Bản nháp Phase 0, chờ duyệt.** Mọi thay đổi Art Direction sau khi duyệt phải được phê duyệt lại ([AGENTS.md](../AGENTS.md)).

## 1. Một câu

**Premium Cozy Stylized 3D Cat Puzzle Game**: người chơi chạm vào những chú mèo plush mềm mại trong một căn phòng diorama thu nhỏ, ánh nắng ấm qua cửa sổ.

Không phải "Block Blast đổi texture thành mèo". Chất mèo xuất hiện ở **hình thể** (thân uốn theo polyomino), **chuyển động** (squash/jiggle), **môi trường**, **UI**, **âm thanh**.

## 2. Từ khóa và điều cấm

| Làm | Không làm |
|---|---|
| Cozy, wholesome, squishy, chubby, soft 3D | Flat 2D làm phong cách chính, pixel art |
| Clay-like, plush toy, handmade, tactile | Mèo realistic, lông thật/hair simulation |
| Pastel ấm, warm lighting, soft shadow | Neon puzzle chung chung, tối kịch tính |
| Rounded geometry, miniature diorama | Khối vuông cạnh sắc, bloom/gloss quá đà |
| Satisfying, relaxing, charming | Placeholder chất lượng thấp trong bản cuối |
| Decoration ở rìa | AI-generated artifact, chi tiết gây nhiễu board |

## 3. Bảng màu

**Main palette (theo yêu cầu):**

| Token | Hex | Vai trò chính |
|---|---|---|
| Warm Cream | `#F5EBDD` | Panel UI, tường, nền |
| Peach | `#F2B8A0` | Mèo (Orange Tabby, Cream), điểm nhấn ấm |
| Dusty Rose | `#DDA5AE` | Mèo, ruy băng, phụ kiện |
| Sage Green | `#A8C3A0` | Mèo, cây cảnh, đồ gỗ |
| Pastel Blue | `#A9C7DF` | Mèo (British Shorthair, Grey Tabby), rèm |
| Lavender | `#C5B5DD` | Mèo, gối, phụ kiện |
| Honey Yellow | `#F3D38B` | Highlight, ghost hợp lệ, ánh sáng |
| Warm Brown | `#B99173` | Gỗ sáng, viền, khung UI |

**Token dẫn xuất cho khả năng đọc (đề xuất, cần duyệt):**

| Token | Hex | Dùng cho |
|---|---|---|
| Board Inset | `#8F6B4E` | Mặt ô trống của board (deeper Warm Brown) |
| Ink Brown | `#4A3A2E` | Chữ, outline UI |
| Invalid Soft Red | (chọn ở Phase 1, tông hồng-đỏ nhạt) | Ghost không hợp lệ, luôn kèm nét đứt + dấu "x" |

**Số đo tương phản (WCAG relative luminance, tính ở Phase 0, chưa tính ánh sáng trong engine):**

| Màu mèo | vs `#B99173` (Warm Brown) | vs `#8F6B4E` (Board Inset) |
|---|---|---|
| Honey `#F3D38B` | 1.97 | 3.31 |
| Peach `#F2B8A0` | 1.65 | 2.77 |
| Pastel Blue `#A9C7DF` | 1.62 | 2.72 |
| Lavender `#C5B5DD` | 1.50 | 2.52 |
| Sage `#A8C3A0` | 1.49 | 2.51 |
| Dusty Rose `#DDA5AE` | 1.37 | 2.30 |
| Warm Cream `#F5EBDD` | 2.42 | 4.07 |

Kết luận: nếu dùng Warm Brown nguyên bản làm nền ô, mèo pastel gần như chìm (1.4–1.65). Với Board Inset đậm hơn tất cả đạt ≥ 2.3. Chữ Ink Brown trên Warm Cream đạt 9.2:1.

**Cửa sổ độ sáng của ô board (đo ở Phase 1, [phase1/contrast-in-engine.csv](phase1/contrast-in-engine.csv)):** muốn mọi màu từ Black đến White đạt ≥ 2.2:1, độ sáng tương đối của ô board *sau chiếu sáng* phải nằm trong khoảng hẹp ≈ **0.19–0.23** (cận dưới do Black, cận trên do Dusty Rose và Grey Tabby). Hai tông ô xen kẽ vì thế rất gần nhau: `#8F6B4E` và `#937152` (đo trong engine: 0.205 và 0.225). Mọi theme và mọi giống mèo mới phải kiểm lại cửa sổ này.

**Ngưỡng thiết kế:** màu thân mèo so với ô trống ≥ **2.2:1** về luminance, cộng **rim/AO mềm** ở mép để tách khỏi ô (xem [SHADER_GUIDE.md](SHADER_GUIDE.md)). Con số cuối phải **đo lại trong engine có ánh sáng** ở Phase 1, trên ảnh chụp thiết bị. Dusty Rose là màu rủi ro nhất; có thể phải đậm nhẹ hơn.

Giới hạn bão hòa: một màn hình không có quá 2–3 màu bão hòa cao; môi trường luôn bão hòa thấp hơn mèo.

**Color-blind:** mèo phân biệt được bằng **hoa văn** (sọc, đốm, hai màu, mặt nạ Siamese...) chứ không chỉ bằng màu. Ghost và trạng thái UI phân biệt bằng hình dạng/nét, không chỉ đỏ-xanh. Kiểm bằng mô phỏng protanopia/deuteranopia/tritanopia khi duyệt Phase 1.

## 4. Chất liệu mèo

Soft matte, clay-like, plush; roughness cao; highlight mềm; SSS xấp xỉ (wrap lighting + tint ấm ở vùng terminator, không dùng SSS thật); **không** nhựa bóng; **không** lông thật. Chi tiết trong [SHADER_GUIDE.md](SHADER_GUIDE.md). Họa tiết giống mèo vẽ bằng texture mask dùng chung (shared atlas), không phải geometry.

## 5. Board

Khay gỗ/đệm quilted nằm trong miniature room, **không** giống bảng ô vuông kỹ thuật.

- Khung ngoài gỗ sáng bo tròn, mặt trong là đệm vải/quilted (Board Inset).
- Lưới 8×8 thể hiện bằng **lõm nhẹ (indentation) + AO**, không có đường kẻ đậm. Hai tông ô xen kẽ rất nhẹ (chênh vài %) để mắt đếm được ô; kiểm bằng ảnh chụp thiết bị.
- Soft contact shadow dưới khay. Mép bo tròn.
- Trạng thái ô: trống / có mèo / ghost hợp lệ / ghost không hợp lệ / hàng-cột sắp hoàn thành (xem [GDD.md §10.1](GDD.md#101-concept-màn-hình-classic-gameplay-10801920)).
- Highlight hàng/cột sắp hoàn thành: ô trống còn lại ấm lên (Honey), mèo trong hàng ngẩng đầu nhẹ. Không dùng đèn nhấp nháy.
- **Readability > decoration**, luôn.

## 6. Môi trường (miniature diorama)

Theme 1: **Cozy Cat Room**: sàn gỗ sáng, thảm mềm, giường mèo, gối, bàn gỗ nhỏ, sofa, cây cảnh, cửa sổ, rèm, sách, đồ chơi, cuộn len, bát ăn, hộp các-tông, cột cào, đèn dây ấm.

Bố cục: **board và tray ở giữa là trọng tâm**; vật thể trang trí ở **rìa và phía sau**, độ bão hòa thấp hơn, độ tương phản thấp hơn, không che board hoặc tray, không chuyển động mạnh gây phân tán (chỉ ambient nhẹ: rèm lay, hạt bụi nắng, mèo ngủ ở rìa).

Theme mở rộng (mỗi theme: bố cục, bảng màu, ánh sáng, nhóm vật thể riêng, **tái dùng module**): Cozy Bedroom, Cat Café, Japanese Cat Room, Sunny Garden, Rainy Day, Autumn Cottage, Winter Fireplace, Christmas Room, Beach House, Moonlight Bedroom. Chỉ Theme 1 thuộc phạm vi Phase 1; các theme khác Phase 6.

Theme không được đổi độ tương phản cần thiết giữa mèo và board. Mỗi theme phải qua cùng bài kiểm đo tương phản ở mục 3.

## 7. Camera

- Orthographic, cố định, **không xoay** trong Classic.
- Nghiêng thử nghiệm **60°, 65°, 70°, 75°** so với mặt phẳng board (90° = nhìn thẳng từ trên). Mặc định đề xuất **65°**; chọn dứt điểm bằng test ở Phase 1 (tiêu chí: thấy được chiều sâu mèo mà không che ô phía sau, kéo thả chính xác).
- Nghiêng làm board co theo chiều dọc `sin(pitch)` (65° ≈ 0.91), ta dùng mặt phẳng board để chuyển pointer → ô nên không có méo gây lệch kéo thả.
- Khung hình tự khớp safe area cho mọi tỷ lệ (16:9 → 21:9).

## 8. Ánh sáng

Directional ấm (nắng qua cửa sổ), ambient mềm, AO bake cho board và môi trường, soft contact shadow, color grading nhẹ. Post-processing tối thiểu; không hiệu ứng đắt khi chưa có benchmark ([PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md)). Không bloom mạnh, không chói.

## 9. UI

Panel kem ấm bo tròn, viền gỗ, họa tiết vải (khâu, nút), bóng mềm, font bo tròn (chọn font OFL/free, ghi license), icon chủ đề mèo (dấu chân, đệm thịt, cá), cảm giác thủ công, ít rối. Nút to, vùng chạm ≥ 48dp. UI có squash nhẹ khi bấm (cùng ngôn ngữ chuyển động với mèo). Không dùng giao diện mặc định của Unity trong bản cuối.

## 10. Chuyển động và âm thanh (tóm tắt)

Mọi thứ "mềm": spring, overshoot nhỏ, squash/stretch ([ANIMATION_GUIDE.md](ANIMATION_GUIDE.md)). Âm thanh: nhạc acoustic/piano nhẹ, lo-fi, ambience phòng, tiếng vải và gỗ, meow dịu có biến thể và pitch ngẫu nhiên nhẹ; cho tắt nhạc/SFX/rung. Chỉ dùng âm thanh tự sản xuất hoặc có giấy phép rõ ràng, ghi vào `Docs/ASSET_LICENSES.md`.

## 11. Quy trình duyệt art

1. Master Art Reference (concept màn hình, mood board bằng asset gốc): [MASTER_ART_REFERENCE.md](MASTER_ART_REFERENCE.md).
2. **Master Cat** (một mèo hoàn chỉnh + 3–5 shape) duyệt **trước** khi sản xuất hàng loạt.
3. Board + môi trường prototype → kiểm tra ánh sáng/shader/readability trên thiết bị.
4. Chỉ sau đó mới sản xuất asset ([ASSET_PRODUCTION_GUIDE.md](ASSET_PRODUCTION_GUIDE.md)).

**Quy tắc nguồn:** game tham chiếu chỉ để định hướng chất lượng. Không dùng asset/source/nhận diện của chúng; mọi mèo, UI, âm thanh là bản gốc. Dùng công cụ AI sinh ảnh cho concept chỉ để tham khảo nội bộ, không đưa trực tiếp vào bản cuối, và phải loại bỏ artifact trước khi dùng làm reference.
