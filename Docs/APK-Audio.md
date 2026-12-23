# Âm thanh Pocket Arcade

Đối chiếu ngày 22/12/2026 với các tệp và sự kiện trong `1089194.apk`. Dữ liệu nhạc và hiệu ứng nằm trong `Assets/Resources/ArcadeArt/Audio`. Dự án dùng lại 31 trong 41 tệp của APK.

| Nhóm | Tệp | Cách dùng |
|---|---:|---|
| Shared | 13 | Nhạc nền, máy đếm nhịp và 11 hiệu ứng |
| Memory | 8 | Nốt C6 đến C7 cho Memory Keys |
| Horse | 10 | Nốt cho Hoofbeat, tên F#5 được lưu thành FSharp5 |
| Ludo | 2 | Giữ tệp cũ trong Resources. Các game hiện tại không gọi `gunshot` và `whoosh` |
| Switch | 1 | Bỏ qua `off.ogg` của game đã xóa |
| Beat Blocks | 7 | Giữ bảy bản nhạc thay thế và thông tin trong [BeatBlocks-Credits.txt](BeatBlocks-Credits.txt) |

Đã so khớp dữ liệu của 23 tệp MP3 với nội dung trong APK và so từng gói Vorbis của 10 tệp OGG. Unity nhập lại nội dung âm thanh khi build nên kết quả này chỉ xác nhận tệp nguồn.

## Nhạc và hiệu ứng

Nhạc Home giảm dần trong một giây khi vào game. Mức giảm là 10 dB theo mặc định, 20 dB cho Spring Jump, Stair Dash và Tower Stack, 50 dB cho Memory Keys và 80 dB cho Beat Blocks. Khi trở về Home, âm lượng tăng dần và bài nhạc vẫn tiếp tục. Sound điều khiển hiệu ứng, nốt đàn và máy đếm nhịp. Music điều khiển nhạc nền và bài hát.

Mỗi hiệu ứng dùng một trong 12 nguồn phát riêng. Khi cả 12 nguồn đều bận, nguồn kế tiếp trong vòng được dùng lại. Âm lượng từng hiệu ứng được cân theo bản Unity. Mã điều phối nằm trong `Arcade.Audio.cs`. Nút giao diện phát `click`. Các ô đã có hiệu ứng riêng bỏ tiếng bấm phụ.

## Sự kiện trong 35 game

| Game | Sự kiện |
|---|---|
| 2048 | Lượt di chuyển hợp lệ phát pop |
| Arrow Escape | Thoát phát pop, bị chặn phát crunch |
| Balloon Volley | Bóng nổ tăng cao độ từ 0,6 đến 1,6, các tiếng pop cách nhau tối thiểu 50 ms. Bóng lọt vạch phát slide_down ở 0,8 |
| Beat Blocks | Đếm ngược trong đoạn dạo, hiệu chỉnh bằng metronome bốn nhịp. Hạng D trở lên phát won |
| Spring Jump | Nhảy và đáp trụ phát pop |
| Bubble Shooter | Nảy tường 1,3, gắn bóng 0,75, nổ cụm 0,8 cộng 0,08 mỗi bóng và tối đa 1,6. Bóng rơi và thêm hàng dùng slide_down ở 1,2 và 0,7 |
| Pin Circle | Pop khi cắm kim thành công. Va chạm phát lost kể cả khi đã nhận vàng |
| Desert Dash | Nhảy phát slide_up |
| Dots and Boxes | Kẻ cạnh phát pop, khép ô phát fill |
| Downwell | Va chạm ghi điểm phát pop |
| FreeCell, Klondike Solitaire, Spider Solitaire | Chọn bài phát click, chuyển bài phát card. Spider phát won khi thu bảy bộ đầu, bộ cuối chờ popup thắng |
| Orchard Drop | Thả và ghép phát pop theo bậc quả |
| Five in a Row | Đặt quân phát pop |
| Headcount | Người vào hoặc ra phát pop |
| Hoofbeat | Nốt tiếp theo trong chuỗi khi chạm |
| Number Slide | Di chuyển hợp lệ phát click |
| Liquid Sort | Bắt đầu rót phát fill |
| Memory Pairs | Lật đi và lật lại phát card. Ghép đúng phát pop |
| Memory Keys | Phát mẫu và bấm lại dùng cùng nốt |
| Minesweeper | Mở ô và lan vùng phát pop, cắm hoặc bỏ cờ phát slide_up hoặc slide_down |
| Paddle Duel | Bật tường, chạm vợt và ghi điểm phát pop |
| Quick 100 | Pop mỗi năm bóng khi xuất hiện và mỗi lần chọn đúng |
| Schulte Table | Đúng phát pop, sai phát shatter |
| Element Clash | Đổi ô phát click, liên hoàn tăng cao độ pop thêm 0,15 mỗi lượt đến 5, hạ đối thủ phát shatter |
| Snake | Hiện thân, đổi hướng và tan thân phát pop, ăn phát crunch |
| Spin Stop | Vùng thường phát pop, chính giữa phát shatter |
| Stair Dash | Bước lên phát pop |
| Shelf Sort | Ghép bộ ghi điểm phát pop |
| Sudoku | Chọn ô và nhập số dùng tiếng bấm giao diện |
| Falling Blocks | Dịch và xoay phát click, rơi phát pop, xóa hàng phát shatter |
| Tic-Tac-Toe | Đặt quân phát pop, hòa phát tied |
| Tower Stack | Đặt thường phát pop, hoàn hảo phát fill, hoàn tác phát crunch |
| Marble Trail | Xuất hiện và bắn phát slide_up, liên hoàn tăng cao độ pop thêm 0,05 mỗi lượt |

Kết quả đi qua `Finish` một lần. Khi thắng, trò chơi phát `won` và ba đợt pháo hoa kèm âm thanh tổng hợp mới `Shared/firework.wav`. Khi thua, trò chơi phát `lost`. Tic-Tac-Toe, Five in a Row và Dots and Boxes dùng `tied` khi hòa. Các game có hiệu ứng kết thúc riêng vẫn hoàn thành hiệu ứng trước khi hiện bảng kết quả.

## Chạy kiểm tra

Dùng bản sao dự án có bộ nhớ người chơi riêng, vì các bài thử tạo ván và ghi điểm. Chép `Tools/RuleAudit/RuleChecks.cs` vào `Assets/Scripts` và `Tools/RuleAudit/RuleProbe.cs` vào `Assets/Editor` trên bản sao. Chạy Unity với `-batchmode -checkHints -checkAudio -projectPath "<bản sao>" -executeMethod RuleProbe.Open` và bật âm thanh. Đọc `Rules.result` trong bản sao để xem 35 kết quả game, kiểm tra vé Hint và âm thanh.

Các phép thử kiểm tra tệp, kênh phát, cao độ, nút tắt tiếng và một số sự kiện trong Play Mode. Độ trễ của loa và mức âm thực tế trên điện thoại cần được nghe thử trên thiết bị.
