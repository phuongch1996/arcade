# Pocket Arcade

Hộp **37 mini-game offline** trong Unity **6000.3.30f1**. Mở thư mục dự án trong Unity Hub, mở scene `Assets/Scenes/PocketArcade.unity` và nhấn **Play**. Scene đã có trong Build Settings.

Danh mục dựa trên 38 mini-game được đóng gói trong `1089194.apk` (`games.qkabi.offlinegames`). Pocket Arcade dùng gameplay, bố cục và nội dung được triển khai trong Unity. Các trò có thể chơi bằng chuột hoặc thao tác chạm. Một số trò còn hỗ trợ bàn phím. Điểm cao lưu cục bộ bằng PlayerPrefs.

## Gold và Ticket

Mở **Shop** hoặc chạm số dư ở Home để nhận quà hằng ngày, đổi Gold và Ticket, nâng sức chứa hoặc mua màu giao diện. Ví bắt đầu với sức chứa 500 Gold và 5 Ticket, lưu cục bộ cùng thời điểm nhận quà. **Offline bonus** có thời gian chờ và hạn mức riêng cho mỗi loại.

Gold được cộng ở màn kết quả theo luật thưởng từng trò. Ticket dùng cho **Undo**, **Hint** và **Revive** ở các trò có hỗ trợ. Sau ba lượt thưởng Ticket trong ngày, các thao tác hỗ trợ đủ điều kiện dùng vé vô hạn đến ngày UTC kế tiếp. Các trò Solitaire vẫn trừ vé thật khi dùng Undo hoặc Hint.

## Hình ảnh và âm thanh

Hình và âm thanh đang dùng nằm trong `Assets/Resources/ArcadeArt`. Các hình và skin bổ sung nằm trong `Assets/Art/Pack1089194`. Nút bánh răng ở góc trên bên phải Home mở **Settings**, nơi có thể bật hoặc tắt riêng hiệu ứng âm thanh, nhạc và rung. Bản iOS có thêm **Restore Purchases** để đồng bộ giao dịch với App Store. Beat Blocks dùng bảy đoạn nhạc của Soundwave Sphere theo CC BY 4.0 và 21 cấu hình nhịp. Xem [ghi công và nguồn](Docs/BeatBlocks-Credits.txt).

## Bộ màn và chế độ

Bộ dữ liệu tại `Assets/Resources/ArcadeLevels/LevelSets.json` khai báo 99 cấu hình cho 37 trò. Có 30 trò cho chọn độ khó, chế độ hoặc thông số, và 7 trò vào thẳng. Mỗi bài Beat Blocks có ba độ khó. Các trò sinh bàn hoặc bài xáo sử dụng cách triển khai của Pocket Arcade.

Trong ván, **Modes** quay lại màn chọn nếu trò có lựa chọn. **Restart** dùng lại seed và cấu hình của lượt. **Play again** tạo seed mới với cấu hình đó. Beat Blocks cho chọn độ khó, độ trễ, bài hát và hình nốt trong cùng một bảng.

| Mục trong APK | Trò trong Pocket Arcade | Cách chơi |
| --- | --- | --- |
| 2048 | 2048 | Vuốt hoặc dùng phím mũi tên để ghép số trên bảng 4 × 4. |
| Arrow | Arrow Escape | 1.000 màn Classic từ Arrow. Easy 334, Medium 333, Hard 333. [Bảng đối chiếu](Docs/ArrowEscape.csv). |
| Balloon | Balloon Volley | Canh lúc dây bóng đi qua tâm rồi bắn một mũi tên. Cần ít nhất 140 trên 200 bóng khi mũi tên kết thúc. |
| Beatrix | Beat Blocks | Chạm 12 ô trên khối khi nốt sáng đủ lớn. Trên máy tính dùng Q, W, U, I cho mặt trên, A, S, Z, X cho mặt trái và J, K, N, M cho mặt phải. |
| Bounce | Spring Jump | Giữ để nạp lực, thả để nhảy tới một trong các cột phía trước. |
| Bubble Shooter | Bubble Shooter | Giữ để ngắm, thả để bắn. Sau 15/12/9 giây hoặc 5/4/3 lần trượt, bóng hạ một hàng. Chạm vạch đứt là thua. |
| Coreball | Pin Circle | Bắn ghim vào bánh xe, tránh ghim đang quay. |
| Dino | Desert Dash | Nhảy qua chướng ngại và tích lũy quãng đường. |
| Dots and Boxes | Dots and Boxes | Vẽ cạnh cuối của ô để lấy điểm và đi tiếp. |
| Fall Down | Downwell | Di chuyển sang khe hở để hạ xuống. |
| FreeCell Solitaire | FreeCell | Dùng bốn ô tạm để chuyển bài lên bốn chồng đích. |
| Fruit Merge | Orchard Drop | Thả trái cây xuống giỏ để hai trái cùng loại hợp nhất khi va chạm. |
| Gomoku | Five in a Row | Xếp năm quân liên tiếp, chơi với máy hoặc hai người. |
| Headcount | Headcount | Đếm người vào và ra, bỏ qua người ngoài hành tinh. |
| Horse | Hoofbeat | Vuốt theo hướng đang hiện trước khi hết nhịp. |
| Klondike Solitaire | Klondike Solitaire | Xếp xen màu. Ba độ khó rút một, hai hoặc ba lá mỗi lượt. |
| Klotski | Number Slide | Vuốt ô số trên bảng 3 × 3 đến 9 × 9. Chơi tính thời gian hoặc số nước. |
| Liquid Sort | Liquid Sort | Dồn các lớp cùng màu vào chung ống. Ba mức dùng 6, 10 hoặc 15 ống. |
| Ludo | Ludo | Đổ xúc xắc, chạy vòng, bắt quân và về đích. |
| Memory Card | Memory Pairs | Lật hai quân bài để tìm cặp giống nhau trên bảng 6 × 6, 8 × 8 hoặc 10 × 10. |
| Memory Key | Memory Keys | Ghi nhớ rồi lặp lại đúng thứ tự phím sáng. |
| Minesweeper | Minesweeper | Mở ô an toàn trên bảng 13 cột. Chọn ba độ khó hoặc chỉnh hàng, số mìn và thời gian. |
| Pong | Paddle Duel | Đấu với máy hoặc hai người. Bên ghi trước 5 điểm thắng. |
| Quick 100 | Quick 100 | Chạm số tăng dần. Có lượt 20, 100, 200 và thử thách tùy chỉnh từ 10 đến 400 bóng. |
| Schulte Table | Schulte Table | Tìm số tăng dần trên bảng 3 × 3 đến 9 × 9. |
| Sliding Puzzle | Sliding Tiles | Trượt ô cạnh khoảng trống để sắp số đúng thứ tự. |
| Snake | Snake | Vuốt trên sân để điều khiển rắn ăn và lớn dần, tránh thành và thân. |
| Spider Solitaire | Spider Solitaire | Hoàn thành tám dây bài K đến A. Chọn 1, 2 hoặc 4 chất. |
| Spin Around | Spin Stop | Bấm khi kim quay tới vùng tính điểm. |
| Step Up | Stair Dash | Chọn đúng bậc trái hoặc phải trước khi hết giờ. |
| Storage Frenzy | Shelf Sort | Chuyển món giữa các kệ và gom ba món cùng loại. |
| Sudoku | Sudoku | Điền bảng 9 × 9 ở một trong ba mức. Mỗi bảng sinh có một nghiệm. |
| Switch | Lights and Loot | Bật đèn rồi tắt để nhận thưởng khi kho báu xuất hiện. |
| Tetris | Falling Blocks | Xoay và thả khối trên bảng 10 × 20. Chế độ Endless cho chỉnh tốc độ 1–10. |
| Tic-Tac-Toe | Tic-Tac-Toe | Chơi với máy ở ba độ khó hoặc hai người chung thiết bị. |
| Tower Stack | Tower Stack | Canh lúc thả sàn và giữ phần giao với sàn dưới. |
| Zuma | Marble Trail | Chạm vào viên trên đường để bắn, ghép nhóm ít nhất ba viên cùng màu. |

TCG là mục sưu tầm thẻ của APK, nằm ngoài danh mục 37 trò của dự án.
