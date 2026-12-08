# Ngân sách hiệu năng Purrfect Blocks

**Phase 0 · Ngân sách thiết kế.** Unity 6000.3.16f1, URP, Android/iOS, portrait tham chiếu 1080×1920. Chỉ kết luận đạt sau khi đo bằng Profiler trên thiết bị thật.

## Ngân sách theo tier

| Chỉ số | Low | Mid | High |
|---|---|---|---|
| Thiết bị tham chiếu **cần xác nhận** | Android 3 GB RAM, Mali-G52/Adreno 610 | Adreno 618/Mali-G76 | Flagship gần đây / iPhone 12+ |
| FPS | 30 ổn định, khóa `Application.targetFrameRate = 30` | 60 | 60 |
| Frame time | 33.3 ms | 16.6 ms | Theo mục tiêu 60 FPS |
| CPU main | ≤ 14 ms | ≤ 6 ms | — |
| Render thread | — | ≤ 8 ms | — |
| GPU | ≤ 25 ms | ≤ 12 ms | — |
| Batches/draw calls | ≤ 80 | ≤ 120 | ≤ 180 |
| SetPass calls | ≤ 15 | ≤ 25 | ≤ 35 |
| Tam giác trên màn hình | ≤ 80k | ≤ 150k | ≤ 250k |
| Tam giác diorama | ≤ 25k | ≤ 40k | ≤ 40k |
| Atlas mèo | 1024 | 2048 | 2048 |
| RAM đỉnh | ≤ 300 MB | ≤ 400 MB | ≤ 400 MB |
| Cold start tới Home | ≤ 6 s | ≤ 4 s | — |
| Bóng | Blob contact shadow, không real-time shadow | 1 cascade 1024 soft | 1 cascade 2048 |
| Particle sống đồng thời | ≤ 100 | ≤ 300 | ≤ 600 |
| Post-processing | Tắt | Chỉ color grading (LUT) | Color grading (LUT) + bloom rất nhẹ, threshold cao |
| Mèo chạy idle đầy đủ mỗi frame | ≤ 8 | ≤ 24 | Tất cả, tối đa 64 |

| Hạng mục chung | Giới hạn |
|---|---|
| GC | 0 B cấp phát/frame trong gameplay, gồm kéo, đặt, clear, sinh hand. Không `GC.Collect` trong gameplay. |
| Mesh mèo | Single-cell ≤ 1.2k tris. Mỗi ô thêm ≤ 600 tris. BigChubby 3x3 ≤ 5k tris. |
| Texture | Atlas môi trường 2048, nén ASTC 6x6, tổng texture memory ≤ 80 MB. |
| Kích thước | AAB tải về ≤ 100 MB (mục tiêu 80 MB), cài đặt ≤ 200 MB. |
| Vào ván | ≤ 2 s. |
| Ánh sáng | 1 directional real-time + baked ambient. Shadow distance ≤ 15 m, không real-time light nào khác. |
| VFX | Tất cả particle dùng pool. Overdraw trong suốt trung bình ≤ 2.5x toàn màn hình. |
| Post-processing | Không SSAO, không DoF, không motion blur. |
| Idle | Mèo ngoài nhóm idle đầy đủ cập nhật round-robin hoặc đứng yên. Không có Animator component trong gameplay. Một `CatAnimationSystem` tick tất cả. |
| Input | Ghost cập nhật cùng frame với pointer. Trễ hiển thị mèo bám theo ngón tay ≤ 50 ms. |
| Pin/nhiệt | p95 frame time vẫn trong ngân sách sau 10 phút chơi liên tục. |

## Số đo Phase 1 (desktop, không phải thiết bị)

Nguồn: [phase1/perf-phase1.json](phase1/perf-phase1.json), [phase1/perf-phase1-worstcase.json](phase1/perf-phase1-worstcase.json), `UnityEditor.UnityStats`, GPU RTX 3050. **Chưa có số đo thiết bị Low/Mid.** Trường hợp xấu nhất = 64 mèo đơn trên bàn.

| Chỉ số | Ngân sách Mid/Low | Đo, 13 mèo (Low / Med) | Đo, 64 mèo (Low / Med) |
|---|---|---|---|
| Batches | ≤ 120 / ≤ 80 | 130 / 210 | 508 / 858 |
| SetPass | ≤ 25 / ≤ 15 | 7 / 8 | 8 / 10 |
| Tam giác | ≤ 150k / ≤ 80k | 53k / 90k | 111k / 203k |
| CPU `CatAnimationSystem` | (chưa có ngân sách riêng) | | 0.12 ms/frame cho 64 mèo |
| GC trong đường kéo/ghost/idle | 0 B | 0 B | 0 B |

Kết luận: SetPass và GC đạt; **batch (7 renderer/mèo) và tam giác vượt ngân sách ở trường hợp xấu nhất**. Việc ngân sách batch có cần giữ nguyên hay chuyển trọng tâm sang SetPass + thời gian render thread phải quyết định sau khi đo trên điện thoại thật; các phương án giảm: [PHASE1_REPORT §4](PHASE1_REPORT.md#4-vấn-đề-hiệu-năng-cần-quyết-định). Shadow distance thực tế phụ thuộc khoảng cách camera ortho (xem AGENTS.md "Gotchas").

## Quality preset

| Preset | Cấu hình |
|---|---|
| Low | Simple contact shadows, giảm particle, deformation cơ bản, giảm idle, post-processing tắt. |
| Medium | Soft shadow, deformation chuẩn, VFX chuẩn, ambient effects và LUT. |
| High | Lighting tăng cường trong giới hạn 1 directional real-time, secondary animation chi tiết, shadow tốt hơn, thêm hiệu ứng môi trường và bloom nhẹ. |

Chọn preset tự động ở lần chạy đầu dựa trên RAM/GPU. Người chơi có thể đổi trong Settings. Lưu lựa chọn để dùng ở lần mở sau.

## Cách đo

| Hạng mục | Công cụ và cách kiểm |
|---|---|
| CPU / GPU / frame pacing / GC | Unity Profiler trên player build, CPU Timeline xem main và render thread, GPU module nếu thiết bị hỗ trợ, kiểm `GC.Alloc` ở từng frame thao tác. Frame Timing Manager ghi phân phối frame time và p95 sau soak. Ghi riêng CPU/GPU và thời gian frame thực tế. |
| Batches / SetPass / tris / overdraw | Lấy counters từ Profiler Rendering. Dùng Frame Debugger xem pass, draw call và nguyên nhân tách batch. Dùng capture/overdraw debug view để tính trung bình số lượt fragment trong suốt trên toàn màn hình, gồm pixel không có lớp trong suốt. |
| RAM / texture | Profiler Memory và `adb shell dumpsys meminfo <package>` trên Android. Ghi peak trong toàn kịch bản và metric RAM dùng để chấm. Memory Profiler là package **cần xin duyệt** trước khi cài, dùng snapshot riêng với lượt đo timing. |
| Frame pacing và pin Android | Lưu `adb shell dumpsys gfxinfo <package> framestats` và `adb shell dumpsys batterystats` làm dữ liệu bổ trợ. Ưu tiên Unity frame timing cho frame gameplay. Ghi trạng thái nhiệt và pin lúc đầu/cuối. |
| iOS | Dùng Unity Profiler trên máy thật. Bổ sung Instruments/Metal nếu cần kiểm frame, memory hoặc nhiệt. |
| Start / size | Đo từ launch khi process đã dừng tới Home tương tác được, từ Play tới ván nhận input. Lấy dung lượng tải Android theo APK phân phối từ AAB cho thiết bị và dung lượng cài trên máy. Ghi rõ nguồn và đơn vị. |
| Input / particle / idle | Marker theo frame cho pointer và cập nhật ghost. Quay tốc độ cao để đối chiếu chạm/kéo với chuyển động hiển thị. Ghi peak particle sống và số mèo idle đầy đủ theo frame trong cùng replay. |

## Benchmark trên thiết bị thật

- [ ] Ghim build, seed, cấu hình generator, fixture/replay và nhịp đặt của bot Skilled. Ghi thiết bị, OS, RAM/GPU, preset, độ phân giải render, refresh rate, độ sáng, pin, sạc và nhiệt độ ban đầu. Giữ điều kiện giống nhau khi so baseline.
- [ ] Đo cold start và thời gian vào ván. Chạy bot Skilled đúng 5 phút với seed cố định, ghi cả kéo, đặt, clear, sinh hand. Chạy thêm replay board lấp dày, clear nhiều dòng liên tiếp và Perfect Clear để bắt spike. Ghim snapshot và thứ tự thao tác.
- [ ] Chơi liên tục 10 phút bằng replay đại diện, lấy p95 tại cuối lượt theo cùng cửa sổ lấy mẫu giữa các build. Ghi biến động nhiệt/pin. Lặp lại cùng kịch bản trên từng tier.
- [ ] Dùng build có Profiler để chẩn đoán, tắt Deep Profile khi lấy timing. Đối chiếu frame pacing, start và RAM ở cấu hình phát hành. Lưu dữ liệu thô và đường dẫn capture cùng kết quả.

| Build / thiết bị / OS | Tier / preset | Kịch bản | Chỉ số / đơn vị | Kết quả (mean/p95/max hoặc peak) | Ngân sách | Pass/Fail | Capture |
|---|---|---|---|---|---|---|---|
| | | | | | | | |
| | | | | | | | |

## Cạm bẫy và thứ tự xử lý

| Cạm bẫy | Cách xác định |
|---|---|
| MaterialPropertyBlock | Renderer dùng MaterialPropertyBlock mất SRP Batcher. Kiểm lý do batch trong Frame Debugger và chi phí CPU của nhóm renderer đó. |
| Shader deformation | Chi phí tăng theo vertex và pass, gồm shadow caster. So GPU timing cùng replay khi giảm/hạ deformation. |
| Particle overdraw | Pool giảm cấp phát nhưng các lớp trong suốt vẫn tốn GPU. Đo ở clear liên tiếp và Perfect Clear. |
| Alpha ghost | Quad trong suốt lớn hoặc nhiều lớp highlight có thể tăng overdraw. Kiểm diện tích draw và trật tự pass, giữ dấu hiệu hợp lệ/không hợp lệ. |

1. Loại công việc thừa đã đo được, sửa allocation và pooling, bỏ renderer/pass trùng.
2. Giảm overdraw của particle và lớp môi trường, rồi giảm batch/material/SetPass. Giữ footprint và khả năng đọc ghost.
3. Hạ mesh/texture môi trường nếu vượt tris/RAM. Hạ secondary animation, deformation, idle, shadow và hiệu ứng theo hotspot và phạm vi preset đã duyệt.
4. Đo lại cùng replay/tier sau từng thay đổi. Nếu vẫn vượt, ghi capture và trình duyệt thay đổi preset hoặc ngân sách.

## Ghi chú phản biện

- Giới hạn BigChubby 3x3 ≤ 5k chặt hơn phép cộng 1.2k + 8 × 600 = 6k. Áp dụng đồng thời hai giới hạn.
- Các ngân sách CPU main, render thread và GPU là giới hạn riêng, vì pipeline có thể chạy chồng. Chưa có giới hạn riêng cho High, render thread Low và cold start High.
- Chưa có mức tiêu hao pin, ngưỡng nhiệt hoặc cửa sổ p95 cuối lượt được duyệt. Mốc 10 phút kiểm hiệu năng duy trì, đồng thời ghi pin/nhiệt.
- AAB là artifact upload. Cần xác nhận chỉ số tải theo thiết bị và giới hạn tương ứng cho iOS. Xác nhận khả năng hỗ trợ ASTC 6x6 và chi phí fallback trên model Low được chọn.
- Cần chốt phần main-thread dành riêng cho sinh hand, ngưỡng đo trên thiết bị và mức dung sai cho các counter phụ thuộc backend.
