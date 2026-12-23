# Chế độ và độ khó của Pocket Arcade

Đối chiếu với APK 1089194 của `games.qkabi.offlinegames` phiên bản 2.23.0. Màn chọn được xác định qua dữ liệu mà các scene cấu hình truyền vào trò và qua mã khởi tạo thực tế. Bản Unity có 6 trò với một cấu hình và 29 trò có nhiều cấu hình.

## Một cấu hình

| Trò | Cấu hình |
| --- | --- |
| 2048 | Bàn cố định 4 × 4. |
| Balloon Volley | Một thử thách, 200 bóng, ngưỡng thắng 140. |
| Desert Dash | Chạy tính điểm, một chế độ. |
| Orchard Drop | Ghép quả tính điểm, một chế độ. |
| Element Clash | Kéo viên nguyên tố trên bàn 6 cột × 5 hàng để tạo chuỗi và gây sát thương. |
| Tower Stack | Xếp tháp tính điểm, một chế độ. |

## Nhiều cấu hình

| Trò | Lựa chọn trong Unity |
| --- | --- |
| Arrow Escape | Unity dùng bộ Arrow Classic riêng gồm 334 màn Easy, 333 Medium và 333 Hard, kích thước theo từng bàn. |
| Beat Blocks | Bảy bài, mỗi bài có ba độ khó. |
| Spring Jump | Ba độ khó với khoảng cách và bề rộng bục khác nhau. |
| Bubble Shooter | 4, 5 hoặc 6 màu, 5, 6 hoặc 7 hàng đầu, thêm hàng sau 5, 4 hoặc 3 phát trượt. |
| Pin Circle | APK dùng mốc 12/16/20 ghim, Unity giữ mốc riêng 13/17/21. Đạt mốc nhận 10/20/30 Gold tương ứng. Khi va chạm, cộng thêm phần thưởng theo số ghim còn lẻ, làm tròn xuống. |
| Dots and Boxes | Bàn từ 1 đến 9 ô mỗi cạnh theo bước 2. Chơi hai người hoặc đấu máy, chọn đi trước hay sau. |
| Downwell | Normal tăng tốc và Endless giữ tốc độ. |
| FreeCell | Ba độ khó dựa trên tỉ lệ cặp bài có lá nhỏ bị lá lớn đè trong mỗi cột. Easy 0–25%, Medium 25–75%, Hard 75–100%. Nếu không đạt sau 256 lần xáo, dùng thứ tự dễ hoặc khó nhất cho nhóm bài đó. Có thể tải lại ván gần nhất. Bốn kiểu bài trong Unity được chọn miễn phí. |
| Five in a Row | Bàn 13 × 13. Đấu máy có ba độ khó, mặc định Medium. Chọn hồng để đi trước hoặc vàng để đi sau. Có nút bắt đầu riêng cho hai người. |
| Headcount | Easy, Medium, Hard bắt đầu với 3, 5, 7 nhân vật. Mỗi vòng thêm một lượt vào. Xác suất đi qua ống khói lần lượt là 10%, 20%, 30%. Xác suất người ngoài hành tinh là 1%, 5%, 10%. Chỉ nhập số người trong nhà, điểm cộng bằng tổng số nhân vật bên trong. |
| Hoofbeat | Bật Endless để giữ 2 giây mỗi bước. Normal giảm 1% mỗi bước, tối thiểu 0,1 giây. Hai chế độ lưu kỷ lục riêng. |
| Klondike | Easy, Medium và Hard rút 1, 2 và 3 lá mỗi lượt. Tối đa ba lá mở, chỉ lá trên cùng được di chuyển. Thưởng tối đa ở 3, 4,5 và 6 phút, giảm dần về 0 ở 9, 13,5 và 18 phút. |
| Number Slide | Kích thước 3 × 3 đến 9 × 9. Tính thời gian hoặc số nước. |
| Liquid Sort | 6, 10 hoặc 15 ống, tương ứng 3, 4 hoặc 5 lớp mỗi ống. |
| Ludo (chỉ có trong APK) | Cấu hình người/máy từng ghế, số xúc xắc để vào bàn, cho phép nhảy qua quân, bắt quân và ô an toàn. |
| Memory Pairs | 6 × 6, 8 × 8 hoặc 10 × 10, tính thời gian hoàn thành. |
| Memory Keys | 4, 6 hoặc 8 phím. Chuỗi bắt đầu với bốn lượt sáng và dài thêm sau mỗi lượt đúng. |
| Minesweeper | Bàn 13 cột. Normal dùng 13, 18 hoặc 23 hàng. Thử thách cho chỉnh hàng, mìn và thời gian. |
| Paddle Duel | Ba mức máy, chọn bên hoặc chơi hai người. Trận kết thúc ở 5 điểm. |
| Quick 100 | Normal 20, 100 hoặc 200 bóng. Challenge 10–400 bóng, 00:00–10:00. APK có tùy chọn gợi ý ở màn chọn hoặc khi tạm dừng. Trong Unity, nhấn Hint khi chơi để dùng 1 vé cho mỗi lần gợi ý. |
| Schulte Table | Bảng từ 3 × 3 đến 9 × 9. |
| Snake | Bàn 17 × 27, nhịp đo trên giả lập TapTap khoảng 317, 233 hoặc 167 ms mỗi ô. |
| Spider Solitaire | 1, 2 hoặc 4 chất tùy độ khó. |
| Spin Stop | Normal tăng tốc và siết thời gian, Endless giữ tốc độ và thời gian. |
| Stair Dash | Normal giảm thời gian cho từng bước, Endless giữ thời gian mỗi bước. |
| Shelf Sort | 3, 4 hoặc 5 hàng kệ, dùng nhóm 6, 11 hoặc 16 loại món để sinh bàn. |
| Sudoku | Mục tiêu bỏ 36, 46 hoặc 56 ô. Bộ sinh Unity kiểm tra nghiệm duy nhất. |
| Falling Blocks | Bàn 10 × 20. Normal tăng tốc theo điểm, Endless chỉnh tốc độ 1–10. |
| Tic-Tac-Toe | Chơi hai người hoặc đấu máy ba mức, chọn đi trước hay sau. |
| Marble Trail | Normal hoặc Endless, chọn đường bi, 4–6 màu và đường ngắm. Endless có ba mức tốc độ. |

## Phạm vi đối chiếu

Thông số đã đọc từ các scene `*_config_overlay.tscn`, các script khởi tạo tương ứng và scene `difficulty_slider.tscn` trong APK. Kiểm kê REA `ev_f2525c52ec467b01d869d9a3926e1ef4b43c564660fe6462c5cc85ad5cf6f33c` xác nhận đúng gói APK. Các bảng, bài chia, biểu đồ nhịp và đối thủ vẫn dùng triển khai Unity. Quick 100 hiện đủ số bóng và Element Clash dùng luật ghép nguyên tố. Xem [kiểm tra gameplay](Gameplay-35.md) để biết các khác biệt còn lại. Tùy chọn ảnh trang trí bảng của Klotski và nội dung mở khóa TCG nằm ngoài các thay đổi này.
