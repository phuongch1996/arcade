# Pocket Arcade

Hộp **35 mini-game offline** trong Unity **6000.3.30f1**. Mở thư mục dự án trong Unity Hub, mở scene `Assets/Scenes/PocketArcade.unity` và nhấn **Play**. Scene đã có trong Build Settings.

Danh mục dựa trên 38 mini-game được đóng gói trong `1089194.apk` (`games.qkabi.offlinegames`). Pocket Arcade dùng gameplay, bố cục và nội dung được triển khai trong Unity. Các trò có thể chơi bằng chuột hoặc thao tác chạm. Một số trò còn hỗ trợ bàn phím. Điểm cao lưu cục bộ bằng PlayerPrefs.

Khi mở PlayPouch, màn hình tải chọn ngẫu nhiên một trong bốn nền Classic, Midnight, Lagoon và Forest. Nền này không thay đổi theme đã chọn trong Shop. Mỗi lần khởi động, ba trò khác nhau được chọn ngẫu nhiên và xuất hiện lần lượt như chia bài.

## Thông báo PlayPouch

Game xin quyền gửi thông báo cục bộ khi vào Home trên Android và iOS. Danh sách 90 tiêu đề và nội dung tiếng Anh nằm trong `Assets/Resources/PlayPouchReminders.json`. Mỗi ngày có hai lượt theo giờ máy. Lượt sau số 90 dùng lại số 1. Game không gửi bù giờ đã qua trong ngày đầu tiên.

Thời gian chơi được cộng theo giờ, bỏ qua Home, Shop, màn chọn chế độ, quảng cáo, tạm dừng và kết quả. Mỗi ngày dùng hai khung được chơi lâu nhất của ngày hôm trước, chọn giờ chơi nhiều nhất trong từng khung. Bốn khung là sáng 05:00–10:59, trưa 11:00–13:59, chiều 14:00–17:59 và tối 18:00–04:59.

Nếu chỉ chơi một khung, sáng ghép với chiều và trưa ghép với tối. Giờ bổ sung lần lượt là 09:00, 12:00, 15:00 hoặc 20:00 tùy khung còn thiếu. Nếu không chơi hôm trước, hai giờ mặc định là 09:00 và 20:00.

Ứng dụng lập lịch trước 60 ngày trên Android và 31 ngày trên iOS, cập nhật khi đang dùng và khi vào hoặc rời ứng dụng. Nếu ứng dụng không được mở trong thời gian dài hơn, lịch tiếp tục khi mở lại. Thứ tự tính theo các lượt đã đến giờ, không phụ thuộc vào việc người chơi có bấm thông báo hay không.

## Gold và Ticket

Mở **Shop** hoặc chạm số dư ở Home để nhận quà hằng ngày, đổi Gold và Ticket, nâng sức chứa hoặc mua màu giao diện. Đổi **200 Gold lấy 1 Ticket** hoặc **1 Ticket lấy 25 Gold**. Ví bắt đầu với sức chứa 500 Gold và 5 Ticket, lưu cục bộ cùng thời điểm nhận quà. **Offline bonus** có thời gian chờ và hạn mức riêng cho mỗi loại.

Tra [bảng Gold theo từng game](Docs/Gold-Audit.html) hoặc [dữ liệu CSV](Docs/Gold-Levels.csv). Bảng Arrow Escape cho phép thay đổi số lượt đi và thời gian. So với công thức gốc, Arrow Escape trả 25%, Liquid Sort trả 10%, Beat Blocks trả 20% và Falling Blocks Normal trả 15%. Tỷ lệ của Liquid Sort và Beat Blocks áp dụng cho cả ba độ khó. Trò chơi làm tròn xuống số Gold mỗi ván trước khi tính x2. Kết quả x2 trong bảng giả định ví vẫn còn chỗ sau phần thưởng gốc.

Gold được cộng khi kết thúc ván. Pin Circle trả trước theo mốc và cộng phần lẻ khi kết thúc. Sau khi hồi sinh, mỗi lần tính lại chỉ trả phần Gold tăng thêm. Bản lưu mới của Bubble Shooter, Orchard Drop, Falling Blocks, Shelf Sort và Marble Trail ghi lại số Gold đã trả và lượt hồi sinh. Bản lưu cũ thiếu hai trường này sẽ dùng giá trị 0 và chưa hồi sinh.

Theo quy tắc của APK, ví kiểm tra số dư trước khi nhận thưởng. Ví 499/500 nhận 10 Gold sẽ lên 509/500. Khi số dư đã đạt hoặc vượt sức chứa, ví dừng nhận Gold cho đến khi người chơi tiêu bớt hoặc mở rộng ví.

**Daily chest** yêu cầu xem quảng cáo thưởng. Rương chung cho hai tab Gold và Tickets, nhận tối đa một lần mỗi ngày theo giờ địa phương. Khi quảng cáo xác nhận phần thưởng, ví nhận 100 Gold và 5 Ticket ở các ngăn còn chỗ. Nếu bỏ qua hoặc quảng cáo không tải được, lượt nhận vẫn còn.

Ticket dùng cho **Undo**, **Hint** và **Revive** ở các trò có hỗ trợ. Sau ba lượt thưởng Ticket trong ngày, các thao tác hỗ trợ đủ điều kiện dùng vé vô hạn đến ngày UTC kế tiếp. Mỗi lượt **Hint** hợp lệ luôn tốn **1 Ticket** ở Arrow Escape, Sudoku, Quick 100, FreeCell, Klondike Solitaire và Spider Solitaire, kể cả khi có vé vô hạn. Hết vé thì mở mục Tickets trong Shop. Undo của các trò Solitaire vẫn dùng vé thật.

Khi thắng, popup có ba đợt pháo hoa kèm tiếng nổ. Khi thua hoặc hòa, trò chơi phát âm thanh riêng cho từng kết quả. Tắt Sound trong Settings để tắt các hiệu ứng âm thanh này.

## Theme và quảng cáo thử nghiệm

- **Shop → Themes** giữ Classic miễn phí. Midnight, Lagoon và Forest có giá 1.000 Gold mỗi theme. Đổi lại theme đã sở hữu không tốn Gold. Nếu ví chưa đủ sức chứa, vào **Gold → Expand wallet** để tăng giới hạn.
- **FreeCell, Klondike và Spider** có ba mẫu bài mở thêm trong mỗi game. **Number Slide** có ba mẫu hình. **Beat Blocks** có ba kiểu Note và bốn kiểu Cards mở thêm. Mẫu mặc định, bài hát và chế độ chơi luôn miễn phí.
- Mỗi mẫu có nhãn **1 AD** cần một lượt quảng cáo được xác nhận thưởng. Bấm **Watch ad** để yêu cầu quảng cáo cho đúng mẫu đó. Đóng sớm, mất kết nối hoặc tải lỗi sẽ giữ nguyên lựa chọn cũ. Mẫu đã mở được lưu cục bộ theo từng trò và dùng được khi offline.
- Game dùng [ID quảng cáo mẫu của Google](https://developers.google.com/admob/unity/test-ads) cho App Open, banner, Interstitial, Ad Break và Rewarded. Trên di động, game kiểm tra UMP trước khi yêu cầu quảng cáo. Android dùng Firebase Remote Config 14.3.0 với tên gói `com.vik.arcade`.
- Xem [vị trí và giới hạn quảng cáo](Docs/AdMob.md) cùng [mẫu Remote Config](Docs/AdMob-RemoteConfig.json). Unity Editor hiển thị quảng cáo mô phỏng.
- Gold gốc được cộng ngay khi kết thúc ván. Khi có nút **▶ AD 2× Gold**, mỗi lần xác nhận thưởng hợp lệ của AdMob cộng thêm đúng phần Gold gốc, tối đa một lần cho mỗi bảng kết quả. Người chơi có thể bỏ qua quảng cáo và giữ phần Gold gốc, hoặc chọn **Retry ad** nếu tải lỗi.
- Để kiểm tra các tình huống thưởng giả lập và giá mua trong bản sao Play Mode, thêm `-checkThemes` vào lệnh chạy `RuleProbe.Open` trong [hướng dẫn kiểm tra](Docs/APK-Audio.md).

## Hình ảnh và âm thanh

Hình và âm thanh đang dùng nằm trong `Assets/Resources/ArcadeArt`. Các hình và skin bổ sung nằm trong `Assets/Art/Pack1089194`. Nút bánh răng ở góc trên bên phải Home mở **Settings**, nơi có thể bật hoặc tắt riêng hiệu ứng âm thanh, nhạc và rung. Bản iOS có thêm **Restore Purchases** để đồng bộ giao dịch với App Store. Beat Blocks dùng bảy đoạn nhạc của Soundwave Sphere theo CC BY 4.0 và 21 cấu hình nhịp. Xem [ghi công và nguồn](Docs/BeatBlocks-Credits.txt).

## Bộ màn và chế độ

Bộ dữ liệu tại `Assets/Resources/ArcadeLevels/LevelSets.json` khai báo 97 cấu hình cho 35 trò. Có 29 trò có nhiều cấu hình và 6 trò có một cấu hình. Mỗi bài Beat Blocks có ba độ khó. Các trò sinh bàn hoặc bài xáo sử dụng cách triển khai của Pocket Arcade.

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
| Tetris | Falling Blocks | Xoay và thả khối trên bảng 10 × 20. Chế độ Endless cho chỉnh tốc độ 1–10. |
| Tic-Tac-Toe | Tic-Tac-Toe | Chơi với máy ở ba độ khó hoặc hai người chung thiết bị. |
| Tower Stack | Tower Stack | Canh lúc thả sàn và giữ phần giao với sàn dưới. |
| Zuma | Marble Trail | Chạm vào viên trên đường để bắn, ghép nhóm ít nhất ba viên cùng màu. |

TCG là mục sưu tầm thẻ của APK, nằm ngoài danh mục 35 trò của dự án.
