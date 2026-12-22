# Đối chiếu gameplay APK 2.2.0

Nguồn kiểm tra là `com.brainsoft.apps.offline.mini.games.apk` bên trong XAPK người dùng gửi. SHA-256 của APK chính là `3AA5AB5B612451081E2574D279B9BC2424A60BA8A8BFFFB5F16FDBEE60E3436F`. Mã dựng thư viện nhận 23 mục. Danh sách `offline_games` trong cấu hình mặc định bật 15 mục. Pocket Arcade mở cả 23 mục khi chơi offline.

## Kết quả theo trò

| Trò trong APK | Bằng chứng trong APK | Kết quả trong Unity |
| --- | --- | --- |
| Brain Over | `JsGame`, `LevelsRepository` và các màn JavaScript trong `assets/questions/questions_brainover`. | Logic Lab có bộ câu đố tự soạn, chấm đáp án và tiến màn. Các màn của APK dùng nhiều kiểu tương tác riêng, trong khi Logic Lab dùng trắc nghiệm. |
| Find Differences | `questions_finddiff/q30/q.js` đăng ký vùng khác biệt theo cặp trên hai ảnh. | Chạm điểm khác biệt ở một trong hai bảng, đánh dấu cả hai và qua màn khi tìm đủ. Hình và bố cục bảng sinh riêng. |
| Matches | `match_common.js` và `questions_brainover/q86/q.js` có các que số và dấu toán có thể di chuyển. | Di chuyển một que giữa số hoặc dấu cộng/trừ. Chỉ ghi điểm khi phương trình đúng. Năm câu được sinh cục bộ. |
| Arena | `ArenaGameType` có bảng nhân, nhập số, đúng/sai và so sánh. `ArenaBattleViewModel` xử lý kết quả trận. | Đấu toán tám câu với đối thủ máy cục bộ theo bốn dạng câu hỏi. Thời điểm trả lời, độ chính xác của máy và thể thức tám câu là lựa chọn riêng của Pocket Arcade. |
| 2048 | `GameModeType` có bảng 3–8, hai biến thể Hard, Time và Event. | Bảng thường 3–8, vuốt, ghép mỗi ô tối đa một lần mỗi lượt, điểm cao riêng theo kích thước. Các biến thể Hard, Time, Event và booster chưa có. |
| Quick Math | `GameType.QUICK_MATH` và `question_time_quick_math=10`. | Cộng/trừ nhanh, 10 giây mỗi câu. Unity dùng phiên mười câu. |
| Power Memo | `PowerMemoGenerator` tạo ma trận `boolean[][]`, có nhiều kích thước và độ khó. | Các ô mục tiêu sáng cùng lúc. Chạm đúng tập vị trí theo thứ tự bất kỳ để qua vòng. |
| Schulte Table | `SchulteTableSize` liệt kê 3×3 đến 10×10. | Thanh chọn trên TapTap chỉ có 3×3 đến 9×9. Bản Unity dùng 7 kích thước này, tính điểm theo thứ tự bấm và thời gian. |
| Hard Math | `GameType.HARD_MATH` và `question_time_hard_math=30`. | Biểu thức nhiều bước, 30 giây mỗi câu. Unity dùng phiên mười câu. |
| True / False | `TrueFalseGame` và `question_time_true_false=10`. | Chọn đúng hoặc sai cho phương trình, 10 giây mỗi câu. |
| Math Balance | `BalanceGame` và `question_time_balance=10`. | So sánh hai vế bằng nhỏ hơn, bằng hoặc lớn hơn, 10 giây mỗi câu. |
| Training | `TrainingGame` và `Complication` ghi nhận chế độ luyện tập có cấu hình. | Phiên luyện hỗn hợp 10 câu, gồm chọn đáp án, đúng/sai, so sánh, nhập số và toán nhiều bước. Nội dung và trình tự được tạo cục bộ. |
| Multiplication Table | `MultiplicationTableActivity`, `GameType.MULTIPLICATION_TABLE` và `question_time_multiplication_table=10`. | Chọn bảng nhân, làm các hệ số 1–10 theo thứ tự xáo trộn, 10 giây mỗi câu. |
| Input Math | `GameType.INPUT_MATH` và `question_time_input_math=15`. | Nhập kết quả bằng bàn phím số, 15 giây mỗi câu. |
| Block Puzzle | `GameEngine`, `LevelGenerator` và ba mục tiêu `ReachScore`, `CollectCrystals`, `SurviveMoves`. | Đặt mảnh, xóa hàng/cột và chơi ba màn với lần lượt ba loại mục tiêu. Bố cục, mốc điểm và số lượt được thiết kế riêng. |
| Merge Blocks | `MagicGame`, `MagicView` và hàng đợi hai giá trị trong hàm khởi tạo. | Thả số vào cột, ghép số kề cùng giá trị, áp dụng trọng lực và xem hai ô kế tiếp. Giữ bảng và cách ghi điểm riêng của Unity. |
| Sudoku | `SudokuGenerator`, `SudokuSession` và năm giá trị `SudokuMode`. | Năm mức, bảng 9×9 sinh cục bộ, giữ nguyên ô gợi ý và kiểm tra còn một nghiệm sau khi xóa gợi ý. |
| Tic-Tac-Toe | `TicTacToeField`, `TicTacToeSide` và Easy/Medium/Hard trong `TicTacToeLevel`. | Ba mức máy, hai người cùng thiết bị, kiểm tra thắng/hòa sau mỗi lượt. AI và mức độ ngẫu nhiên là triển khai riêng. |
| Arrows | `assets/arrows/Level_1.json` mô tả đầu, hướng và chuỗi ô thân mũi tên. | Mũi tên nhiều ô có thể uốn. Có thể bấm đầu hoặc thân, chỉ thoát khi tia từ đầu không bị mũi tên khác chặn. Dùng 1.000 bàn Classic cố định, đã kiểm tra đường giải từng bàn. |
| Sock to Sock | `SockCell.SelectionState`, `SockToSockViewModel` xử lý cặp và cấu hình bốn mức có đồng hồ. | Chọn hai chiếc giống nhau để lấy khỏi bảng, phản hồi cặp sai. Bốn mức có mục tiêu 10/20/25/30 cặp và thời hạn 60/120/120/120 giây. |
| Contour | `ContourGameView.onTouchEvent` và các nét SVG trong `assets/contour`. | Kéo qua các điểm để đi mỗi cạnh đúng một lần. Đồ thị do Unity sinh, hình dạng và luật báo lỗi riêng. |
| Math Crossword | `assets/math_crossword/Level_1.json` có ô số, toán tử, ô trống, ô rỗng và khay số. | Phương trình ngang/dọc giao nhau, kéo dài qua ba câu đố mới, có khay hữu hạn và trừ lượt sai. |
| Math Sprint | `MathSprintSession` dùng `FallingBubble`, `MathExample`, bắt đúng/sai. `math_sprint_config` cung cấp thời gian, mục tiêu và nhịp sinh theo mức. | Điều khiển theo làn để bắt phương trình đúng. Ba độ khó dùng mục tiêu 7/10/10, thời hạn 45/60/60 giây. Sắp lịch để luôn có đủ phương trình đúng. |

Các luật được đối chiếu từ dữ liệu đóng gói và mã DEX/JavaScript. Chưa đối chiếu APK đang chạy hoặc cấu hình Firebase đang phát hành. Những trò dùng cấp độ và dữ liệu riêng trong APK có nội dung Unity tự tạo. Phần tích hợp mạng, sự kiện, bảng xếp hạng và quảng cáo nằm ngoài bản offline này.

## Kiểm tra logic

- Biên dịch runtime bằng thư viện Unity 6.3 và uGUI.
- Thử trượt và ghép trên cả sáu kích thước 2048, ghép số và khay xem trước của Merge Blocks.
- Kiểm tra thứ tự gỡ của 200 bàn Arrow Escape, một nghiệm của 18 bàn Sudoku, một nước giải hợp lệ của 30 câu que diêm và phép tính ngang/dọc của 90 bảng Math Crossword.
- Kiểm tra cặp tất đúng/sai trên hai kích thước bảng và số lượng phương trình đúng trong 300 lịch sinh Math Sprint.
- Unity Play Mode 6000.3.30f1 đạt 23/23 kiểm tra mở trò và chạy một thao tác hoặc chuyển trạng thái đầu tiên. Phần này kiểm tra điểm vào trò và phản hồi đầu tiên, chưa đi hết mọi phiên hoặc mọi mức chơi.
