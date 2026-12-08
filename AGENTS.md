# AGENTS.md: quy tắc cho AI coding assistant

Đọc file này trước khi làm bất cứ việc gì trong repo. Chi tiết kỹ thuật ở [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md).

## Quy trình

1. Kiểm tra trạng thái hiện tại (README, CHANGELOG, `git status`) trước khi sửa.
2. Chỉ đọc file liên quan tới nhiệm vụ.
3. Không tự viết lại hệ thống đã chạy. Không mở rộng phạm vi.
4. **Xin phê duyệt trước khi đổi kiến trúc hoặc Art Direction.**
5. Chạy test sau mỗi thay đổi quan trọng. Không báo "xong" khi chưa chạy và thấy kết quả.
6. Không chuyển phase nếu acceptance criteria của phase chưa đạt (xem [ROADMAP.md](Docs/ROADMAP.md)).
7. Cập nhật tài liệu liên quan và [CHANGELOG.md](CHANGELOG.md) trong cùng thay đổi.
8. Git theo phase: nhánh `phase/N-tên`, commit nhỏ, không commit secret, API key, `Library/`, `Temp/`, `UserSettings/`.

## Ranh giới kiến trúc (bắt buộc)

- `Domain` là pure C#: asmdef `noEngineReferences: true`, **không** `using UnityEngine`. Không biết gì về model, animation, physics, audio, UI.
- Chiều phụ thuộc: `Presentation → Gameplay → Domain` và `Services → Domain`. Domain không tham chiếu layer nào khác. Presentation không ghi trực tiếp vào BoardModel.
- Trạng thái board chỉ nằm trong `BoardModel`. Rigidbody, Animator, Transform, collider **không bao giờ** quyết định vị trí hay trạng thái gameplay.
- Mọi random gameplay đi qua `IRandom` có seed (PCG32 tự cài). Cấm `UnityEngine.Random` và `System.Random` trong Domain và Gameplay.
- Generator không nhận bất kỳ thông tin nào về quảng cáo, IAP hay ví người chơi. Không thay đổi luật hay độ khó để ép xem quảng cáo.
- Cấu hình gameplay (điểm, combo, trọng số, độ khó) nằm trong ScriptableObject. Không hardcode số.
- Không `Instantiate`/`Destroy` trong gameplay loop; dùng pool. Không cấp phát GC trong `Update` hay trong vòng lặp gameplay.
- Không có `Update()` riêng trên từng mèo: một `CatAnimationSystem` tick tất cả.
- Cosmetic (breed, skin, accessory, expression) không bao giờ đổi footprint hay luật.

## Gotchas (bài học từ Phase 1)

- Không dùng `??` / `?.` với đối tượng Unity (`GetComponent<T>() ?? AddComponent<T>()` ném `MissingComponentException`); dùng `TryGetComponent`.
- Camera orthographic vẫn phải **đặt gần** (`CameraController.Distance` ≈ 11): shadow distance của URP đo theo độ sâu từ vị trí camera, camera ở xa thì không có shadow nào được vẽ.
- Công cụ đo phải tự kiểm chứng (assertion "tier tắt shadow không được nhiều tam giác hơn tier có shadow") trước khi tin số liệu.
- Mọi pass của một shader dùng **cùng một CBUFFER** (`PBCatInput.hlsl`) để giữ SRP Batcher. Không `MaterialPropertyBlock` cho thân mèo; dùng material instance theo từng mèo, tạo một lần.
- Test PlayMode cần GPU: không truyền `-nographics`, không dùng `WaitForEndOfFrame`.
- Màu: project dùng Linear; ngưỡng tương phản đo **trong engine** (ảnh chụp có ánh sáng), không tin số tính từ mã hex.
- Phase 2 phải: tái dùng ID instance, đặt `ScoringConfig`, định cỡ prewarm pool (xem PHASE1_REPORT).

## Công nghệ

- Ưu tiên công cụ miễn phí (Blender, Krita, Audacity...). Không cài package khi chưa cần; thêm package phải ghi lý do vào CHANGELOG.
- Không dùng asset, source, âm thanh có giấy phép không rõ. Mọi asset ngoài phải ghi nguồn và giấy phép vào `Docs/ASSET_LICENSES.md` (tạo khi có asset đầu tiên).

## Phân công gợi ý

- Ưu tiên Codex hoặc review kỹ: Core gameplay, architecture, block generator, save, automated test, performance.
- Có thể dùng assistant khác: UI, Editor tool, cosmetic, tài liệu, component phụ.

## Cấu trúc thư mục Unity (từ Phase 1)

```
Assets/_Game/{Art,Audio,Animations,Configs,Data,Prefabs,Scenes,Scripts/{Domain,Gameplay,Presentation,Services,Infrastructure,Utils},Tests/{EditMode,PlayMode},Editor}
```

Mỗi thư mục Scripts có một `.asmdef` (xem ARCHITECTURE §3).
