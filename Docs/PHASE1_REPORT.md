# PHASE 1 REPORT: Visual Proof of Concept

Nhánh `phase/1-visual-poc`. **Trạng thái: chưa đủ điều kiện đóng Phase 1.** Phần tôi tự kiểm chứng được đã làm xong và có số đo; phần còn lại cần người thử và điện thoại thật (xem "Cần bạn làm").

## 1. Đã làm được gì

Một vertical slice chạy được trong Unity 6000.3.16f1 (URP, Linear, portrait):

- Bàn 8×8 dạng khay gỗ + nệm quilted (rãnh lưới lõm nhẹ, hai tông ô xen kẽ rất nhẹ), tray 3 ô dạng đệm, phòng Cozy Cat Room tối giản ở rìa (tường kem, cửa sổ, rèm, cây, đèn dây, sàn gỗ, thảm).
- **Mèo sinh tự động theo footprint** (SDF + Surface Nets, chạy trong Unity Editor): thân mũm mĩm có eo mềm giữa các ô (số ô đếm được ngay), đầu, hai tai, đuôi cuộn trên lưng, mặt có 8 biểu cảm, họa tiết tabby, tất sáng, mõm sáng. 37 hướng shape đều sinh được và qua validator; 12 hướng (Single, Short, Chubby, Curled, Relaxing) có prefab dùng trong PoC.
- Kéo thả bằng `IPointerSource` (touch/chuột): nhấc mèo, nâng lên ~1.5 ô so với ngón tay, ghost snap theo grid (hợp lệ: viền liền; không hợp lệ: viền đứt + dấu ✗), highlight hàng/cột sẽ hoàn thành, thả hợp lệ thì squash + nảy + chuyển sang biểu cảm thư giãn, thả sai thì lắc + mặt bối rối + bay về tray.
- Animation squishy: spring tập trung (không Animator), squash/stretch bảo toàn thể tích, nghiêng theo chuyển động, jiggle vertex shader, tai/đuôi trễ, thở, chớp mắt, cử động tai/đuôi; chuyển Low/Medium/High và Reduce Motion.
- Shader tự viết: `PB/CatLit` (wrap lighting, xấp xỉ SSS, rim mềm, AO baked, mask 3 kênh), `PB/CatFace`, `PB/ContactShadow`, `PB/GhostCells`. SRP Batcher: một CBUFFER dùng chung cho mọi pass.
- HUD: Settings, điểm, high score, feedback ("Lovely!"...), panel debug (Reset, Quality, Reduce motion, góc camera 60/65/70/75°, Grayscale).
- Hạ tầng: Domain pure C# (thư viện 37 shape, BoardModel + bitboard, GameEngine), PCG32, spring, object pool, `PocSession`.

## 2. Số đo thật

Tất cả là **desktop Editor trên máy dev (RTX 3050), không phải thiết bị di động**, trừ khi ghi khác. Chưa có điện thoại Android kết nối.

### Test tự động: 37 test, tất cả đạt
- EditMode 27: thư viện shape (37 hướng), bàn cờ, PCG32 (vector tham chiếu), spring (quét 6×6×6 tổ hợp tham số), generator mèo (37 shape đều qua footprint F1/F4 + ngân sách tam giác), và các test hồi quy cho từng lỗi Codex tìm ra.
- PlayMode 10: kéo thả qua con trỏ giả (đặt đúng ô, thả ngoài bàn, thả chồng), **fuzz 40 lần kéo thả ngẫu nhiên** (kể cả thả khi animation đang chạy): view khớp model và mọi mèo đúng neo ô sau khi settle; chụp ảnh; đo.

### Footprint và mesh
- 37/37 shape: 0 đỉnh ngoài footprint (lề 0.04), thân ≤ 0.58, đầu/tai/đuôi ≤ 0.93 (giới hạn 0.95).
- Single 1.2k tam giác, Short 1.5k, Chubby 2.1k, Curled/Relaxing 2.2k, BigChubby ≈ 3.9k (xem `Docs/phase1/cat-footprint-report.txt`).

### Tương phản mèo × ô board, đo trong engine có ánh sáng (`Docs/phase1/contrast-in-engine.csv`)
Cả **10/10 màu ≥ 2.2:1** (thấp nhất Dusty Rose 2.23, Grey Tabby 2.27, Black 2.27; cao nhất White 3.76). Lần đo đầu cho 2/10 trượt (Dusty Rose 2.06, Grey Tabby 2.10); xem phát hiện số 4.

### GC
0 byte cấp phát: 600 frame kéo + ghost, và 600 tick idle của 10 mèo (đo bằng `GC.GetAllocatedBytesForCurrentThread`, chỉ phần code của dự án trong đường animation/ghost).

### Render (UnityStats, desktop; `perf-phase1*.json`)

| Kịch bản | Tier | Batches | SetPass | Tam giác | Shadow caster |
|---|---|---:|---:|---:|---:|
| 13 mèo (có sẵn trên bàn + tray) | Low | 130 | 7 | 53k | 0 |
| | Medium / High | 210 | 8 | 90k | 80 |
| **Xấu nhất: 64 mèo đơn** | Low | 508 | 8 | 111k | 0 |
| | Medium / High | 858 | 10 | 203k | 350 |

CPU hệ animation: **0.12 ms/frame cho 64 mèo** (desktop; chưa đo trên điện thoại).

## 3. Phát hiện và thay đổi so với Phase 0

1. **Blender không có trên máy** (cài cần root). Pipeline sinh thân vẫn đúng hướng đã duyệt (sinh theo footprint, offline, thành mesh tĩnh), nhưng chạy bằng C# trong Unity Editor. Lợi: không cần cài gì, test được bằng EditMode, chạy được batchmode.
2. **37 mesh thân sinh trực tiếp theo từng hướng**, không xoay 13 mesh gốc: đầu luôn hướng về camera, và việc sinh gần như miễn phí.
3. **Mặt phải hướng lên camera.** Camera nghiêng 65° làm mặt dựng đứng chỉ còn ~42% chiều cao (`cos 65°`); tâm mặt được nâng 42° trên mặt trước đầu. Giới hạn chiều cao đầu (kể cả tai, đuôi) nới từ 0.85 lên **0.95** vì ở 65° vật cao h chỉ che `0.42h` ô phía sau.
4. **Cửa sổ độ sáng của ô board.** Muốn mọi màu từ Đen tới Trắng đạt ≥ 2.2:1, độ sáng ô board sau chiếu sáng phải nằm trong khoảng hẹp ≈ **0.19–0.23**. Tông ô sáng ban đầu (0.247) nằm ngoài nên Dusty Rose và Grey Tabby trượt; chỉnh `#9A7656` → `#937152` (tông ô thứ hai) là đủ. Quy tắc này áp dụng cho mọi theme (ART_DIRECTION §3).
5. **Shadow thời gian thực không vẽ ở bất kỳ tier nào** cho tới khi sửa: camera ortho đặt cách 60 đơn vị, vượt shadow distance của URP (đo theo độ sâu từ camera). `CameraController.Distance` = 11. Chuyển tier cũng có lỗi MSAA lệch một bậc (đã sửa). Bài học: công cụ đo phải tự kiểm chứng; test hiện có assertion "Low không được nhiều tam giác hơn Medium".
6. **Ngân sách tam giác/draw call Phase 0 bị vượt** (xem §4).
7. Các lỗi tôi tự gây và đã sửa: `??` với đối tượng Unity (null giả), Euler spring mất ổn định khi bỏ qua damping, `Screen.*` thay vì kích thước camera, SDF meshing lãng phí cho hình đều (khung board 45.8k tam giác → ~600 bằng sweep giải tích).
8. **Codex rà soát Domain/Utils** (chế độ chỉ đọc), 9 mục, đã xử lý: slot đã dùng vẫn đặt được; ID instance bị tiêu cả khi đặt bị từ chối, và tràn về 0 làm lệch bitboard; `CatShape` lộ mảng sửa được; `CellCoord` kiểu byte biến toạ độ âm thành hợp lệ; danh sách family rỗng; RNG shape/style chung một stream; spring mất ổn định (f=20Hz, ζ=1 → -336). Chưa sửa, ghi nhận: pool vẫn tạo mới khi hết hàng (56 lần ở kịch bản 64 mèo), điểm đặt còn hardcode (Phase 3 sẽ thay bằng `ScoringConfig`).

## 4. Vấn đề hiệu năng cần quyết định

Mỗi mèo hiện có **7 renderer** (thân, đầu, 2 tai, đuôi, mặt, bóng). SRP Batcher giữ SetPass rất thấp (7–10), nhưng số draw call tăng theo số mèo. So với ngân sách Phase 0:

| Chỉ số | Ngân sách Mid | Đo (13 mèo) | Đo (64 mèo) |
|---|---:|---:|---:|
| Batches | ≤ 120 | 210 | 858 |
| Tam giác | ≤ 150k | 90k | 203k |
| SetPass | ≤ 25 | 8 | 10 |

Ngân sách Low (≤ 80 batch, ≤ 80k tam giác) cũng vượt ở trường hợp xấu nhất (508 / 111k). **Chưa kết luận được đây có phải vấn đề thật trên điện thoại hay không**, vì với SRP Batcher mỗi draw rẻ và chưa có số đo thiết bị. Đề xuất, theo thứ tự rẻ → đắt, cần bạn duyệt (đổi kiến trúc):

1. **Lớp bóng chung**: một mesh động cho mọi bóng trên bàn (như lớp ghost): −1 draw/mèo.
2. **Lớp mặt chung**: một mesh động chứa mọi mặt (biểu cảm qua UV theo quad): −1 draw/mèo.
3. **Gộp thân + đầu + tai + đuôi thành một mesh/mèo**, chuyển động đầu/tai/đuôi bằng vertex shader (mỗi phần một ma trận từ CPU spring, id phần lưu trong UV2): còn **1 draw/mèo**. Ước tính 64 mèo ≈ 64 + 2 + môi trường ≈ 110 batch.
4. Giảm tam giác: voxel thô hơn cho thân ô thứ N, LOD cho mèo đã "ngủ".

Nên đo trên một điện thoại Low thật trước khi chọn mức nào cần làm.

## 5. Tiêu chí chấp nhận Phase 1

| Tiêu chí | Trạng thái |
|---|---|
| `ValidateFootprint` 100% shape PoC | **Đạt** (12/12 PoC, 37/37 library) |
| Tương phản ≥ 2.2:1 đo trong engine; ghost đọc được ở grayscale/mù màu | **Đạt** (10/10; ảnh mô phỏng `12_colour_vision_simulation.jpg`) |
| 0 B GC/frame khi kéo thả | **Đạt** (đo phần code dự án) |
| SRP Batcher hoạt động | **Gián tiếp**: SetPass 7–10. Chưa xác nhận bằng Frame Debugger |
| Hiệu năng Mid đạt ngân sách; Low ổn định 30 FPS | **Hoãn** theo quyết định của chủ dự án (2026-12-09). Chưa đo trên thiết bị; batch/tam giác vượt ngân sách trên desktop (§4) |
| Master Cat đạt rubric và được duyệt | **Cần bạn duyệt** (ảnh trong `Docs/phase1/`) |
| Silhouette ≥ 95% đếm đúng số ô (≥ 5 người) | **Chưa chạy**; ảnh `11_shape_sheet_*.jpg` và `shape-sheet-legend.txt` đã sẵn sàng |
| Cảm giác squishy ≥ 4/5 | **Chưa chạy** (cần người chơi thử trên máy) |
| Chốt góc camera, phương án model, per-cat material, ước lượng sản xuất | Camera mặc định 65° (ảnh 60° và 75° có sẵn, bạn chọn); phương án B đã dùng được; per-cat material cho SetPass thấp; **chưa có ước lượng sản xuất** (xem dưới) |

Ước lượng sản xuất (thô, từ thời gian làm thật): bộ sinh thân + shader + animation + PoC khoảng một buổi làm việc dài, phần lớn thời gian là lặp vòng "render → nhìn → sửa" (mặt, đuôi, tương phản, shadow). Pipeline sinh mèo cho phép đổi phong cách chỉ bằng đổi tham số rồi sinh lại, nên chi phí sản xuất 37 shape thấp; chi phí lớn là **họa tiết/giống mèo, biểu cảm, âm thanh và môi trường**, chưa làm ở Phase 1.

## 6. Cần bạn làm

1. **Xem ảnh** trong `Docs/phase1/` (đặc biệt `01_initial`, `02_dragging_valid`, `08_pitch60/75`) và cho biết: mèo có đúng hướng "plush, cozy, premium" chưa; chọn góc camera (60/65/70/75°).
2. **Chạy thử trên điện thoại** (nếu build APK thành công: `qa-reports/builds/PurrfectBlocks-Phase1.apk`, bản development), cho tôi biết model máy; bấm bánh răng để đổi Quality/góc camera. Nếu bật USB debugging và nối `adb`, tôi có thể đo hiệu năng trực tiếp.
3. **Test silhouette** với ≥ 5 người bằng `11_shape_sheet_*.jpg` (không cho xem legend): đếm số ô của từng chú mèo.
4. Duyệt hay chỉnh **kế hoạch giảm draw call** (§4) và **ngân sách đã đo**.
5. Báo có muốn tôi **push** nhánh `main`/`phase/0-planning`/`phase/1-visual-poc` và tag lên `https://github.com/tdt8102/Purrfect-Block.git` không (repo từ xa đang trống; tôi chưa push gì).

## 7. Cách chạy lại

```
# dựng toàn bộ asset + scene (idempotent)
Unity -batchmode -nographics -projectPath . -executeMethod PB.Editor.PocBuild.BuildAll -quit
# test
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults qa-reports/editmode.xml
Unity -batchmode            -projectPath . -runTests -testPlatform PlayMode -testResults qa-reports/playmode.xml   # cần GPU, không dùng -nographics
```
Trong Editor: mở `Assets/_Game/Scenes/Phase1_PoC.unity`, bấm Play (menu `Tools > Purrfect > Phase 1 > Build everything` để dựng lại).
Ảnh chụp PlayMode ra `qa-reports/screens/` (git-ignored).
