# ANIMATION_GUIDE: Purrfect Blocks

Hệ squishy là thứ tạo bản sắc hình ảnh. Nguyên tắc: **mềm như plush/jelly, nhưng chỉ là hình ảnh**: không bao giờ làm thay đổi vị trí grid hay trạng thái gameplay.

Mọi con số dưới đây là **giá trị khởi đầu**, tinh chỉnh bằng cảm giác trên máy thật ở Phase 1 (tiêu chí: nhóm thử chấm "squishy" ≥ 4/5).

## 1. Kiến trúc

- **Không dùng Animator.** Một `CatAnimationSystem` (một `Update`) tick mọi mèo đang hoạt động, lưu trạng thái trong mảng struct (SoA) để không alloc và thân thiện cache.
- Mỗi mèo có các **kênh spring**: `Scale` (squash/stretch), `Offset` (nâng, bob), `Tilt` (nghiêng), `Jiggle` (vector), `Ear[]`, `Tail[]` (góc), cùng `Expression`.
- Spring: bán ẩn Euler với bước con cố định (≈1/120 s) để ổn định; tham số `(frequency Hz, dampingRatio)`. Cài trong `Utils` (`SpringFloat`, `SpringVector3`), không alloc.
- Đường cong từ `AnimationProfile` (SO) được lấy mẫu sẵn thành bảng, tra cứu nhanh.
- `AnimationProfile` theo personality; `CatAnimationController` đọc profile và phát "hành động" (Pickup, Drag, Place, Reject, Clear, Idle...). `CatExpressionController` điều khiển mặt. `CatDeformationController` đẩy `Jiggle` vào material.

## 2. Quy tắc bất biến (vì lưới)

1. Mọi animation chỉ tác động **transform con quanh neo ô**; neo ô cố định theo Domain.
2. Khi nghỉ, mọi kênh về **đúng giá trị nghỉ** (snap khi `|x| < ε` và `|v| < ε`). Test PlayMode: sau khi settle, transform của mọi `CatView` trùng neo ≤ 1e-3.
3. Squash/stretch **bảo toàn thể tích**: `sy = 1 + a`, `sx = sz = 1/√(1+a)`.
4. Không Rigidbody, không collider quyết định gameplay. Va chạm giữa mèo (nếu có) chỉ là hiệu ứng, không đổi trạng thái.
5. Animation không khóa input. Nếu người chơi thao tác khi animation đang chạy, hệ thống tiếp tục; `SyncToModel` đảm bảo trạng thái cuối đúng.

## 3. Bảng hành động (giá trị khởi đầu)

| Hành động | Hình ảnh | Thông số | Âm/haptic |
|---|---|---|---|
| **Pickup** | Nâng lên, thân stretch dọc, đuôi/tai bay lên | Nâng 0.35 ô trong ~0.12 s (spring 6 Hz, ζ 0.6); stretch +10%; bóng đổ lớn hơn ×1.15, nhạt hơn | Meow ngắn nhỏ; haptic Light |
| **Dịch trên ngón tay** | Mèo nằm cao hơn ngón ~1.5 ô | `LiftOffset` cấu hình | |
| **Drag** | Bám theo mượt, nghiêng theo hướng | Follow spring 14 Hz, ζ 0.85 (trễ hiển thị ≤ 50 ms); nghiêng ≤ 12° theo vận tốc; tai/đuôi trễ (8 Hz, ζ 0.35) | |
| **Place hợp lệ** | Squash, nảy lại, ngồi thư giãn | Squash −18% trong 0.09 s, overshoot +6%, settle (9 Hz, ζ 0.3); bụi nhẹ; mặt → Relaxed; sau 6–12 s idle → Sleeping | Âm vải/gỗ mềm; haptic Light |
| **Place sai** | Lắc "ơ?", mặt Confused, bay về tray | Lắc ±8° × 3 chu kỳ trong 0.35 s; về tray theo cung 0.25 s | Âm "bụp" nhẹ; không haptic mạnh |
| **Clear (cleared fragment)** | Nhảy vui, rồi đi ngủ về giường | Chuẩn bị squash 0.08 s, nhảy 0.5 ô, cung về bed prop 0.45 s thu nhỏ; **sóng lan 25 ms/ô** dọc hàng/cột; tổng ≤ 0.9 s (nhiều line ≤ 1.2 s) | Purr + chuông nhẹ; haptic Medium |
| **Clear (surviving fragment)** | Ngơ ngác ngẩng đầu rồi ngồi xuống | Mặt Surprised 0.4 s → Relaxed; nảy nhỏ | |
| **Perfect Clear** | Mèo vui xuất hiện quanh board, confetti dấu chân, ánh sáng ấm | ≤ 1.5 s; xung đèn +20% trong 0.4 s | Mẫu haptic ăn mừng |
| **Camera shake** | Rất nhẹ, chỉ khi multi-line | 0.02 đơn vị, 0.15 s; tắt khi Reduce Motion | |

**Hiệu ứng hình ảnh sau clear:** paw-print, sao nhỏ, mây puff, tim, sparkle, floating score text; không mô tả bằng bạo lực (không nổ, không vỡ, không cắt).

## 4. Idle (chạy theo personality)

| Hành vi | Tần suất mặc định | Ghi chú |
|---|---|---|
| Thở | liên tục, biên độ scale ±1.5%, chu kỳ 2.5–4.5 s | Chậm cho Sleepy/Lazy, nhanh cho Playful |
| Chớp mắt | mỗi 2–6 s, 0.12 s | Frame phụ face atlas |
| Cử động tai | mỗi 4–10 s | |
| Vẫy đuôi | theo personality | |
| Ngáp / duỗi / cuộn | hiếm, 30–60 s | Tránh lặp cùng lúc nhiều mèo (ngẫu nhiên hóa pha) |
| Meow nhẹ | cooldown ≥ 20 s mỗi mèo và ≥ 6 s toàn cục | Biến thể + pitch nhẹ, nhỏ tiếng |

Các lựa chọn ngẫu nhiên của idle dùng stream `Cosmetic` (không ảnh hưởng gameplay hay save).

**Idle LOD** (xem PERFORMANCE_BUDGET): số mèo idle đầy đủ mỗi frame Low ≤ 8, Mid ≤ 24, High tất cả; còn lại cập nhật luân phiên (round-robin) hoặc đứng yên. Mèo trong tray luôn ưu tiên cao hơn mèo trên board.

## 5. Biểu cảm

Bảy biểu cảm (Happy, Sleeping, Surprised, Confused, Excited, Slightly Angry, Relaxed) là submesh mặt + face atlas, đổi bằng hoán đổi material dùng chung. Quy tắc: giữ tối thiểu 0.3 s mỗi biểu cảm để không nhấp nháy; ưu tiên: phản ứng sự kiện > idle.

## 6. Quality và Accessibility

| Chế độ | Ảnh hưởng |
|---|---|
| Low | Không spring tai/đuôi (giữ pose), không jiggle, chỉ squash CPU, giảm idle |
| Medium | Squash + jiggle chuẩn, tai/đuôi spring |
| High | Secondary motion chi tiết, nhiều hành vi idle |
| Reduce Motion | Biên độ ×0.3, bỏ shake và bounce lớn; vẫn giữ phản hồi cơ bản |

Tất cả chuyển động đều có thể tắt hoặc giảm bằng `QualityPreset` và Settings.

## 7. Kiểm thử

- PlayMode: sau mọi chuỗi hành động, `AssertAnchorsInGrid` (xem mục 2 quy tắc 2).
- Visual QA: quay từng frame place/clear; kiểm không xuyên nhau bất hợp lý, không có hình bị cắt.
- Benchmark: số mèo idle × chi phí `CatAnimationSystem` mỗi frame trên thiết bị Low.
