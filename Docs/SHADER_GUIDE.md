# SHADER_GUIDE: Purrfect Blocks

Mục tiêu: chất liệu plush/clay mềm, nhẹ cho GPU di động. Tất cả giá trị là **mục tiêu thiết kế**; chỉ kết luận hiệu năng sau khi đo trên thiết bị ([PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md)).

## 1. Danh sách shader

| Shader | Dùng cho | Ghi chú |
|---|---|---|
| `PB/CatLit` | Thân, đầu, đuôi, tai | HLSL viết tay cho URP, tương thích SRP Batcher |
| `PB/CatFace` | Mặt (submesh) | Unlit/lit-lite, atlas biểu cảm, 7 material dùng chung |
| `PB/BoardLit` | Khay, đệm, môi trường tĩnh | Lit nhẹ + lightmap/AO |
| `PB/ContactShadow` | Bóng đệm dưới mèo (Low, và bóng phụ Mid/High) | Quad gradient tròn |
| `PB/GhostCells` | Layer ghost/highlight 64 ô | Một mesh, một draw call |
| `PB/ParticleSoft` | Particle | Alpha blend nhẹ |

Viết HLSL tay thay vì Shader Graph để kiểm soát số ALU, keyword và tính tương thích SRP Batcher. Có thể dựng nguyên mẫu bằng Shader Graph khi thử nghiệm.

## 2. `PB/CatLit`

**Dữ liệu vào**

| Nguồn | Nội dung |
|---|---|
| Vertex color | R = trọng số jiggle, G = AO baked, B = độ dày (SSS) |
| UV0 | Atlas dùng chung (họa tiết mask) |
| UV1 | Toạ độ liên tục theo ô cho họa tiết (giữ pattern qua fragment) |
| Mask RGB | R = màu nền, G = màu phụ (đốm/sọc), B = điểm nhấn/mặt nạ |
| Material | 4 màu palette của giống, `_Roughness`, `_SSSColor`, `_RimColor` |

**Mô hình ánh sáng (rẻ, mềm):**

1. Half-Lambert: `ndl = dot(N, L) * 0.5 + 0.5`, bình phương nhẹ để mềm.
2. **Xấp xỉ SSS:** `sss = pow(saturate(dot(N, -L) * 0.5 + 0.5), p) × thickness × _SSSColor`; thêm vào vùng terminator, tông ấm (không dùng SSS thật).
3. Ambient: gradient/SH baked + AO từ vertex G.
4. Specular: rất rộng và yếu (roughness ≥ 0.7), chỉ để có highlight mềm; không bóng nhựa.
5. **Rim mềm:** với camera ortho cố định, hướng nhìn là hằng số trong shader, nên rim chỉ cần `dot(N, V_const)`. Mục đích chính là **tách mèo khỏi ô** (tương phản, xem ART_DIRECTION §3), đặc biệt Black Cat và các màu pastel gần tông board.
6. Detail "plush": normal map nhỏ lặp (128 px) rất nhẹ, tùy chọn (tắt ở Low).

**Biến dạng đỉnh (lightweight):**

- Squash/stretch chính làm bằng **scale của transform trên CPU** (không tốn GPU, đúng tuyệt đối).
- Shader chỉ thêm **jiggle**: `offset = jiggleWeight × _JiggleVec`, với `_JiggleVec` do spring tính ở CPU. Biên độ bị kẹp để lúc nghỉ về **đúng 0**.
- Mọi biến dạng chỉ là hình ảnh; lúc nghỉ mesh nằm trong footprint (CAT_DESIGN_GUIDE F1).

**Dữ liệu theo từng mèo mà vẫn giữ SRP Batcher:** dùng **material instance riêng cho mỗi `CatView`, tạo một lần khi pool khởi tạo** và ghi bằng `Shader.PropertyToID` (không alloc). SRP Batcher gom theo shader variant, không theo material, nên vài chục material instance cùng shader vẫn gọn. **Không dùng `MaterialPropertyBlock`** cho body (mất SRP Batcher ở renderer đó). Đây là giả thuyết cần **benchmark ở Phase 1** (rủi ro R-03, [ROADMAP.md](ROADMAP.md)).

Mặt: đổi biểu cảm bằng cách **hoán đổi sang một trong 7 material dùng chung** của submesh mặt.

## 3. Quality tiers (shader keyword)

| Tính năng | Low | Medium | High |
|---|---|---|---|
| Half-Lambert + AO + rim | Có | Có | Có |
| SSS xấp xỉ | Tắt | Bật | Bật |
| Detail normal | Tắt | Tắt | Bật |
| Jiggle trong shader | Tắt (chỉ squash CPU) | Bật | Bật, secondary chi tiết |
| Bóng | Blob `ContactShadow` | 1 cascade 1024 soft | 1 cascade 2048 |
| Post | Tắt | LUT grading | LUT + bloom rất nhẹ |

Dùng `shader_feature_local` / multi_compile hạn chế để số variant nhỏ; strip variant không dùng khi build. Mục tiêu fragment: ≤ 2 texture sample, không nhánh động, ưu tiên `half`.

## 4. Board và môi trường

- Khay/đệm: mesh có lõm ô thật (bevel thấp) + AO bake; ít vertex.
- Lightmap baked cho tĩnh (Mixed directional hoặc AO vertex); cân nhắc theo benchmark. Chỉ **một** directional real-time.
- **Layer ghost/highlight:** một mesh 64 quad dùng `PB/GhostCells`, cập nhật vertex color/UV từ mảng cấp sẵn khi trạng thái ô đổi (không alloc). Ghost phân biệt bằng **hình/nét + màu** (không chỉ màu).
- Contact shadow: quad gradient; kích thước/alpha theo độ cao khi nhấc.
- Color grading: URP Volume + LUT (Medium/High). Low: tinh chỉnh bằng màu ánh sáng và vật liệu, không dùng post.

## 5. Kiểm chứng shader (Phase 1, bước 9)

1. Ảnh chụp thiết bị thật: mèo × Board Inset, đo lại tương phản trong ánh sáng thật; kiểm grayscale và mô phỏng mù màu.
2. Frame Debugger: xác nhận SRP Batcher hoạt động cho body, mặt, board.
3. GPU time trước/sau SSS, jiggle, detail normal trên thiết bị Low và Mid.
4. Kiểm lỗi hiển thị: banding ở gradient mềm, rim lộ, nhiễu pattern giữa các ô và trên fragment.

**Phương án dự phòng nếu mèo vẫn chìm:** thêm outline "inverted hull" mỏng hoặc viền AO mạnh hơn; chỉ làm sau khi đo, vì tốn thêm draw/vertex.
