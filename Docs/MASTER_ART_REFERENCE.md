# MASTER_ART_REFERENCE: Purrfect Blocks

Tài liệu này là **bản chỉ dẫn để tạo Master Art Reference**, bước 1–3 của quy trình asset. Ở Phase 0 chưa có hình final; nội dung ở đây là đặc tả để họa sĩ/AI tool tạo hình và để duyệt. **Không sản xuất hàng loạt khi Master Cat chưa được duyệt.**

## 1. Gói reference cần tạo (đầu ra của bước "Master Art Reference")

| # | Hạng mục | Nội dung | Dùng để |
|---|---|---|---|
| 1 | Gameplay Screen Concept | 1 ảnh 1080×1920 theo bố cục bên dưới, có đủ trạng thái ô | Duyệt hướng chung, readability |
| 2 | Cat Shape Sheet | 13 family thân mèo (xem [CAT_DESIGN_GUIDE.md](CAT_DESIGN_GUIDE.md)), nhìn từ camera 65° và từ trên xuống | Duyệt silhouette, footprint |
| 3 | Master Cat turnaround | Orange Tabby dạng Short Cat (1×2): 4 góc + biểu cảm | Duyệt tỷ lệ, chất liệu |
| 4 | Expression Sheet | 7 biểu cảm × mặt master | Face atlas |
| 5 | Material study | Plush/clay thử ánh sáng ấm, 3 mức roughness | Shader |
| 6 | Board & Tray study | Khay gỗ + đệm, 3 phương án ô | Duyệt board |
| 7 | Room mood board | Cozy Cat Room, bố cục rìa | Environment |
| 8 | Palette & contrast chart | Mèo × Board Inset ở ánh sáng thực | Duyệt tương phản |
| 9 | UI style tile | Nút, panel, font, icon | UI |

Tất cả phải là tác phẩm gốc, kể cả nếu dùng công cụ AI hỗ trợ concept (xem [ART_DIRECTION.md §11](ART_DIRECTION.md#11-quy-trình-duyệt-art)).

## 2. Gameplay Screen Concept

Wireframe bố cục: [concepts/gameplay-screen-wireframe.svg](concepts/gameplay-screen-wireframe.svg). Bảng vùng chi tiết: [GDD.md §10.1](GDD.md#101-concept-màn-hình-classic-gameplay-10801920).

Mô tả khung hình mục tiêu (nhìn từ camera nghiêng 65°, ortho):

- **Trung tâm:** khay gỗ bo tròn + đệm quilted, lưới 8×8, ô lõm nhẹ; vài chú mèo đã ngồi/ngủ trên board với các hoa văn khác nhau; một hàng gần hoàn thành sáng ấm.
- **Phía trên:** HUD gọn trên nền gần như trong suốt: nút Settings (bánh răng bọc vải) bên trái; điểm hiện tại **lớn** ở giữa; High Score nhỏ hơn bên dưới với vương miện.
- **Dưới board:** tray 3 slot như 3 chiếc đệm nhỏ; mỗi slot một chú mèo thu nhỏ đang idle (thở, chớp mắt), không che nhau.
- **Rìa/phía sau:** cửa sổ có nắng chiếu chéo từ trên-trái, rèm linen, cây trong chậu terracotta, góc sofa, thảm, cuộn len; tất cả bão hòa thấp và mờ nhẹ về độ tương phản so với board.
- **Đang kéo:** mèo nâng cao hơn ngón tay ~1.5 ô, bóng đổ dài ra, ghost footprint phẳng trên board.

## 3. Quy tắc cho Master Cat

Master Cat là mèo dùng để chốt toàn bộ hệ thống nhân vật. Tiêu chí duyệt (phải đạt **tất cả**):

| Tiêu chí | Cách kiểm |
|---|---|
| Footprint chính xác | Mô hình nằm trong tập ô, kiểm tự động (bounds + voxel); chừa lề 4% mỗi cạnh |
| Silhouette | Thu nhỏ còn 96 px mỗi ô: người xem đếm đúng số ô và nhận ra hình ≥ **95%** (thử với ≥ 5 người) |
| Không gây hiểu nhầm | Tai, đuôi, chân không nhô ra ngoài footprint; không che ô lân cận ở camera 65° |
| Tính cách | Nhận ra ít nhất 3 trong 8 personality chỉ bằng pose/mặt |
| Chất liệu | Plush/clay đọc được, không bóng nhựa, không "lông" |
| Tương phản | ≥ 2.2:1 so với Board Inset ở ánh sáng thực (xem ART_DIRECTION §3) |
| Chi phí | Trong ngân sách tam giác ([PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md)) |
| Khả năng mở rộng | Cùng rig/anchor/material dùng được cho cả 13 family |

Sau khi duyệt, **đóng băng**: thay đổi sau đó là thay đổi Art Direction cần phê duyệt lại.

## 4. Rubric duyệt Phase 1

Mỗi tiêu chí chấm Đạt/Không đạt kèm ảnh chụp **trên thiết bị thật** (không chỉ trong Editor):

1. Đọc board trong 1 giây: số ô trống, mèo nào ở đâu.
2. Ghost hợp lệ/không hợp lệ phân biệt được cả khi tắt màu (grayscale).
3. Hàng sắp hoàn thành nhìn ra ngay.
4. Mèo đang kéo không che ô đích.
5. Cảm giác "squishy" trong tay (kéo, thả) được ≥ 4/5 điểm từ nhóm thử.
6. Hiệu năng trong ngân sách ở thiết bị Mid, và thiết bị Low chạy ổn định (xem ROADMAP Phase 1 gate).
