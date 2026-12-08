# ASSET_PRODUCTION_GUIDE: Purrfect Blocks

Mục tiêu: sản xuất **ít asset nhất có thể** mà vẫn đạt chất lượng premium. Quy tắc gốc: **không sản xuất hàng loạt khi Master Cat chưa được duyệt** ([MASTER_ART_REFERENCE.md](MASTER_ART_REFERENCE.md)).

## 1. Giải pháp tạo model mèo mềm

Vấn đề: 37 hướng polyomino, mỗi cái phải là một chú mèo thật sự, footprint chính xác, bo tròn mềm, mà không thể sculpt tay hàng chục mô hình.

| Phương án | Cách làm | Ưu | Nhược |
|---|---|---|---|
| A. Sculpt tay từng shape | Họa sĩ làm 13 thân trong Blender/ZBrush | Chất lượng nghệ thuật cao nhất | Chậm; footprint dễ sai; mỗi lần sửa Master phải làm lại 13 lần |
| **B. Sinh thân theo footprint (khuyến nghị)** | Script Blender (Python, miễn phí) dựng thân từ danh sách ô: mỗi ô là một "đoạn thân" mũm, smooth-union, remesh, làm mịn, decimate, bake AO | Footprint đúng **theo cấu trúc**; thêm shape mới = thêm một dòng dữ liệu; đổi phong cách = đổi tham số rồi sinh lại | Cần tinh chỉnh tham số để đẹp; có thể cần chỉnh tay sau cùng cho vài shape |
| C. Sinh mesh lúc chạy | Marching cubes/SDF trong C# khi chơi | Không cần pipeline ngoài | Tốn CPU/GC trên máy yếu; khó kiểm soát chất lượng; rủi ro hiệu năng |
| D. Khối cứng + đầu mèo | Ghép khối vuông và gắn đầu/đuôi | Rẻ nhất | **Vi phạm yêu cầu** (không phải thân uốn theo polyomino) |

**Khuyến nghị: B**, với **time-box ở Phase 1**: thử B trên 3–5 shape; nếu sau tối đa vài ngày chất lượng không đạt, lùi về A cho các shape đó (số lượng chỉ 13 body). Phương án B tính ở **thời điểm sản xuất (offline)**, kết quả là mesh tĩnh bình thường nên không tốn hiệu năng chạy. C chỉ là phương án dự phòng, không dùng cho gameplay. Cần phê duyệt (**ADR-08**).

### 1.1 Pipeline B chi tiết

```
ShapeLibrary (JSON export từ Unity) ─▶ Blender script ─▶ FBX (body + anchors) ─▶ Unity import ─▶ Validate
```

1. **Input:** footprint (danh sách ô), head cell, tail anchor, tham số (`segmentRadius`, `neckBlend`, `bellySag`, `roundness`).
2. **Dựng:** với mỗi ô một "đoạn thân" (khối tròn dẹt mũm, hơi võng bụng); nối các đoạn kề nhau bằng cổ nối mềm; smooth-union (metaball/voxel remesh).
3. **Làm mịn & giảm số mặt:** Laplacian smooth, decimate tới ngân sách ([PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md): single ≤ 1.2k tris, +600/ô, 3×3 ≤ 5k).
4. **Cell cue:** khắc nếp mềm ở ranh giới ô (CAT_DESIGN_GUIDE F5).
5. **Bake vertex data** (xem SHADER_GUIDE): màu đỉnh R = trọng số jiggle (xa tâm ô/đầu mút lớn hơn), G = AO, B = độ dày (cho SSS xấp xỉ).
6. **UV:** UV0 = atlas chung (mặt, họa tiết mask), UV1 = UV liên tục theo toạ độ ô (để họa tiết không bị đứt giữa các ô và fragment giữ được họa tiết).
7. **Anchors:** empty `Head`, `Tail`, `Paw_*`, `Accessory_*`, `Shadow` xuất cùng FBX.
8. **Xuất FBX** và **Unity AssetPostprocessor** nhập, gán material dùng chung, tạo prefab thân.
9. **`ValidateFootprint`** (Editor tool, tự động, fail CI): mọi đỉnh trong hợp lăng trụ ô thu 4%; chiều cao thân ≤ 0.6 ô, đầu ≤ 0.85 ô; số tam giác trong ngân sách; mesh kín (manifold); UV trong [0,1].
10. **Gương:** J và Z dùng mesh gương của L và S (UV1 gương theo họa tiết), trừ khi họa tiết cần mesh riêng.

### 1.2 Modular cat (bộ phận dùng chung)

| Bộ phận | Số lượng khởi điểm | Ghi chú |
|---|---|---|
| Thân theo shape | 13 mesh gốc | Sinh bằng pipeline B |
| Đầu | 1 (variant má/mõm qua blend shape nhỏ hoặc 2–3 mesh) | Gắn vào anchor `Head` |
| Tai | 3 kiểu: tròn nhỏ, nhọn nhỏ, cụp (Scottish Fold) | Chuyển động qua transform |
| Đuôi | 3–4 kiểu: ngắn, dài, xù, cụp | Dạng chuỗi 2–3 đoạn, spring |
| Chân/đệm | 1 mesh dùng chung, lắp ở mép thân | |
| Mặt | 1 submesh + face atlas 7 biểu cảm (+ frame chớp) | Material dùng chung |
| Giống mèo | 12 bộ palette + mask (không thêm mesh) | Kênh R/G/B của mask |
| Phụ kiện | 6 loại × 2 biến thể | Cosmetic, trong footprint |

Số mesh duy nhất ≈ 13 thân + 1–3 đầu + 3 tai + 4 đuôi + 1 chân + 12 phụ kiện ≈ **34**, đủ cho 37 hướng × 12 giống × nhiều màu. So với "mỗi tổ hợp một model" (hàng trăm), đây là mức giảm ~10×.

## 2. Danh sách asset đầy đủ

### Nhân vật
13 thân; đầu; tai ×3; đuôi ×4; chân; face atlas (7 biểu cảm + blink); mask giống ×12 (hoặc atlas); material: `Cat_<Breed>` ×12 + face ×7; phụ kiện ×12 mesh; animation profile ×8 (personality); icon giống ×12 cho Collection.

### Board & Tray
Khay gỗ (mesh + 2–3 material), đệm quilted, mesh/atlas lõm ô, decal ô (trống, ghost hợp lệ, ghost không hợp lệ, sắp hoàn thành), 3 slot tray, shadow blob, bed prop (đích của "đi ngủ").

### Môi trường Theme 1: Cozy Cat Room (kit module)
Sàn gỗ, tường kem, thảm, cửa sổ + rèm, sofa, bàn gỗ nhỏ, kệ sách + sách, cây ×3 (lá, chậu terracotta), giường mèo, gối ×3, hộp các-tông, cột cào, bát ăn, cuộn len ×3, đồ chơi ×3, đèn dây. Khoảng **25–30 module**, dùng chung giữa các theme.

### Theme mở rộng (Phase 6)
Mỗi theme: bảng màu + ánh sáng + 8–12 prop mới + tái dùng ≥ 60% module cũ.

### UI
Panel kem (9-slice), nút (3 trạng thái), thanh/ô số điểm, popup (Pause, Game Over, Revive, New High Score, Reward), icon (dấu chân, cá, vương miện, bánh răng, sao, tim, khóa), font bo tròn (OFL), splash/logo, icon app, màn hình Home.

### VFX
Paw-print particles, sao nhỏ, mây "puff", tim nhỏ, sparkle, confetti dấu chân, Zzz (có thể là sprite), floating score text, glow ấm cho hàng sắp hoàn thành. Tất cả dùng chung 1–2 atlas particle.

### Audio (tự sản xuất hoặc giấy phép rõ)
Nhạc nền 3 loop (acoustic/piano/lo-fi), ambience phòng, ambience mưa (theme Rainy), meow ×8 biến thể, purr loop, pickup ×3, placement ×4 (gỗ/vải), landing mềm, clear theo bậc ×5, combo, perfect clear, UI ×10. Mỗi biến thể có pitch ngẫu nhiên nhẹ.

### Shader & kỹ thuật
`PB/CatLit`, `PB/BoardLit`, `PB/ContactShadow`, `PB/GhostCells`, `PB/ParticleSoft`, URP Volume Profile ×3 (Low/Med/High), LUT color grading, quality preset ×3.

### Dữ liệu
`ShapeLibrary` (37 hướng), `CatShapeDefinition` ×37, `BreedDefinition` ×12, `CatDefinition` (sinh tự động), `ScoringConfig`, `ComboConfig`, `DifficultyProfile` ×5, `AnimationProfile` ×8, `AudioProfile`, `ThemeDefinition`, `AdPolicy`.

## 3. Tiết kiệm chi phí sản xuất

| Đòn bẩy | Cách làm | Hiệu quả dự kiến |
|---|---|---|
| Sinh thân theo dữ liệu | Pipeline B | Thêm shape = thêm một dòng dữ liệu |
| Giống = palette + mask | 12 giống, 0 mesh thêm | Không nhân số mesh |
| Atlas dùng chung | 1 atlas mèo, 1 atlas môi trường, 1 atlas particle | Ít material, ít draw call |
| Animation procedural | Spring/curve thay vì clip riêng | Không cần animator, không cần keyframe riêng từng shape |
| Kit module môi trường | 25–30 module tái dùng giữa 10 theme | Theme mới chủ yếu là sắp xếp lại + đổi màu |
| Công cụ miễn phí | Blender, Krita, Inkscape, Audacity, LMMS/Ardour, font OFL | Không chi phí license |
| Mock service | Mock Ad/IAP đến Phase 7 | Không phụ thuộc SDK sớm |
| Làm theo lớp ưu tiên | Classic trước; Collection/Adventure/Daily sau | Tránh sản xuất nội dung chưa kiểm chứng |

**MVP asset (Phase 1):** 3–5 shape, 1 Master Cat (Orange Tabby), 1 room tối giản, board + tray, ~10 VFX, ~10 SFX. Phần còn lại chỉ sản xuất sau khi Master được duyệt.

**Chính sách AI hỗ trợ:** công cụ AI sinh ảnh chỉ dùng cho concept/reference nội bộ; asset cuối là bản gốc do làm tay hoặc sinh bằng pipeline của dự án; loại bỏ artifact. Nhạc/âm thanh chỉ dùng nếu giấy phép rõ ràng (CC0 hoặc tự làm), ghi vào `Docs/ASSET_LICENSES.md`.

**Ước lượng công sức:** chưa đưa số giờ/ngày cụ thể ở Phase 0 vì chưa có prototype; ước lượng chính thức sẽ ra ở cuối Phase 1 dựa trên thời gian thực tế làm Master Cat và 3–5 shape.

## 4. Quy trình sản xuất 12 bước

| # | Bước | Đầu ra | Cổng duyệt |
|---|---|---|---|
| 1 | Art Direction | ART_DIRECTION.md | Phase 0 |
| 2 | Character Concept | Concept mèo, biểu cảm | Duyệt hướng |
| 3 | Gameplay Screen Concept | Ảnh 1080×1920 | Duyệt bố cục |
| 4 | Cat Shape Sheet | 13 family | Footprint + silhouette |
| 5 | **Master Cat Model** | 1 mèo hoàn chỉnh | **Duyệt cứng** (xem MASTER_ART_REFERENCE §3) |
| 6 | Animation Prototype | Pickup, drop, idle, squish | Cảm giác tay, ≥ 4/5 |
| 7 | Board Prototype | Board + tray + ghost | Readability |
| 8 | Environment Prototype | Room tối giản | Không gây nhiễu board |
| 9 | Shader & Lighting Validation | Ảnh/số đo trên máy | Hiệu năng + tương phản |
| 10 | Asset Production | Phần còn lại | Theo `ValidateFootprint` |
| 11 | Integration | Prefab, config | Test tự động |
| 12 | Visual QA | Báo cáo | Checklist TEST_PLAN |

Không chuyển bước 10 nếu bước 5–9 chưa đạt.

## 5. Quy ước

- Tên: `Cat_Body_<Family>`, `Cat_Head_<Variant>`, `Mat_Cat_<Breed>`, `Tex_<Atlas>_<Res>`, `Env_<Module>`.
- Import: Read/Write tắt; mesh compression bật; texture ASTC 6x6 (Android) / ASTC (iOS); sRGB đúng; mip theo nhu cầu; atlas ≤ 2048.
- Mọi asset ngoài: ghi nguồn + giấy phép + ngày vào `Docs/ASSET_LICENSES.md`.
- Không commit file nguồn lớn (`.blend` nặng, `.psd`) vào git chính; dùng Git LFS khi cần (quyết định ở Phase 1).
