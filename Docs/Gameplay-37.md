# Kiểm tra gameplay của 37 trò trong Pocket Arcade

Đối chiếu ngày 16/12/2026 với bản 1089194, gói games.qkabi.offlinegames trên TapTap. Tài liệu APK-Gameplay-Audit.md cũ nói về một XAPK khác có 23 trò.

## Cách đọc

Cột giữa mô tả tình huống đã chạy trong Unity Play Mode ở bản sao dự án. Cột cuối ghi phần còn khác hoặc chưa đủ bằng chứng để xác nhận tương đương. Các phép thử gọi trực tiếp hàm game, một số đặt trước trạng thái để tái hiện tình huống. Chúng không mô phỏng toàn bộ cử chỉ trên điện thoại.

Đối chiếu dựa vào các hướng dẫn và màn chơi đã chụp từ TapTap trong Temp/CurrentEmulator, các tham số và quy tắc tính điểm trong APK người dùng cung cấp. Trong lượt này chỉ chơi thử trực tiếp trò nguyên tố trên TapTap. Một lượt ghép ba viên thường cho 3 điểm và làm máu đối thủ giảm từ 100 còn 97. Thời gian giảm khi kéo và còn bị trừ khi thả nếu lượt đầu có dưới ba combo.

| Trò | Tình huống đạt trong Unity | Khác biệt hoặc giới hạn |
|---|---|---|
| 2048 | Bốn ô 2 trượt trái thành hai ô 4, cộng 8 điểm | Chưa so phân bố ô mới qua nhiều ván. |
| Arrow Escape | Gỡ hết các mũi tên theo đường thoáng trên một bàn | 1.000 màn thường. Xếp theo số mũi tên, số lớp chặn, quan hệ chặn, đoạn gấp và tỉ lệ đường mở. Mỗi độ khó lưu riêng. Load tiếp tục màn dở, Start chơi lại màn hiện tại. |
| Balloon Volley | Bắn một lần, cấu hình 200 bóng và mốc 140 | Chưa đo xác suất trên 190. Chưa có căn cứ kết luận độ khó tương đương. |
| Beat Blocks | Bài đầu có nhiều nốt hơn ở Hard so với Easy | Khối 12 ô. Dùng 7 đoạn nhạc của Soundwave Sphere theo CC BY 4.0 và dữ liệu nhịp riêng. Xem Docs/BeatBlocks-Credits.txt. |
| Spring Jump | Nhấn giữ và thả kích hoạt nhảy | Các cột hiện thành dãy và cuộn khi đáp. Chạm mép bất kỳ cột nào đều hợp lệ. Đáp lại cột cũ không cộng điểm. Hồi sinh giữ nguyên dãy cột. |
| Bubble Shooter | Bắn lên tạo bóng bay đúng hướng | Easy, Medium và Hard tự đẩy hàng sau 15, 12 và 9 giây. Đẩy hàng do trượt cũng đặt lại đồng hồ. Mép dưới bóng đã gắn chạm vạch đứt là thua trước khi xét nổ cụm. |
| Pin Circle | Hai ghim cùng góc gây thua sau ghim đầu | Chưa so thời gian ghim bay và góc va chạm. |
| Desert Dash | Nhảy tạo vận tốc đứng | Chưa so va chạm lúc cúi hoặc lịch xuất hiện vật cản. |
| Dots and Boxes | Khép cạnh thứ tư được điểm và giữ lượt | Chưa đo chiến thuật máy. |
| Downwell | Giữ nửa trái hoặc phải để di chuyển. Cộng một điểm mỗi giây và một điểm cho mỗi bệ mới. | Khối rơi, xoay và nảy trên bệ rời. Bệ đã chạm chuyển màu xanh. Normal tăng tốc dần, Endless giữ tốc độ cuộn. Ra khỏi màn chơi ở bất kỳ cạnh nào đều thua. |
| FreeCell | Chạm để chuyển bài, kéo trả vào ô tạm, chuyển dây 5♦–4♠–3♦, thử nước sai, thu bài, lưu và tải ván | Đối chiếu ngày 18/12/2026. Cùng thế bài và chuỗi thao tác từ 493 xuống 471 điểm, bốn chồng đích lần lượt là 2♠, 9♥, 3♣ và A♦. Kiểm tra trong Unity dùng hàm xử lý cử chỉ. |
| Orchard Drop | Thử ghép cả 11 cấp, ghép dây chuyền, tải ván, tràn giỏ và hồi sinh. Hai quả chanh cho 21 điểm như trên TapTap. | Ngày 18/12/2026, vị trí rơi sau một giây khớp ở 30, 60 và 120 FPS trong Unity. Va chạm dùng mô phỏng riêng nên vị trí lăn cuối cùng có thể khác TapTap. |
| Five in a Row | Chạm trên bàn 13×13, đổi lượt, hoàn tác, thắng theo bốn hướng, chặn nước thứ năm và xử lý hòa. | Ngày 18/12/2026 đã chơi hai người và đấu máy Medium trên TapTap. Máy trong Unity dùng thuật toán riêng nên có thể chọn nước khác. |
| Headcount | Nhập 3, 6, 11 người ở Easy được 20 điểm và 2 vàng. Ở Hard, 6 người và 1 người ngoài hành tinh nhận đáp án 6 và cộng 7 điểm. Đã thử xóa số, tạm dừng, hồi sinh và vùng đáy 11%. | Chơi trực tiếp trên TapTap ngày 18/12/2026 ở Easy và Hard. Tái hiện các tình huống trên Unity Play Mode bằng dữ liệu kiểm thử. Thứ tự và màu nhân vật thay đổi theo ván. |
| Hoofbeat | Bấm ô hồng, chấm hồng chỉ lượt sau và có thể trùng ô. Sai hoặc hết giờ thì thua. | Đồng hồ chạy từ lần đúng đầu tiên. Mỗi bước đổi dáng ngựa, dịch đường và phát một nốt trong chuỗi 187 nốt. |
| Klondike | Chạm tự chuyển hoặc kéo cả dây xen màu. Cột trống nhận mọi hạng. Lật lá mới lộ, gom chồng rút, lưu ván. | Bắt đầu 500 điểm, trừ 1 cho mỗi nước, rút, gom hoặc hoàn tác. Thưởng thời gian theo độ khó. |
| Number Slide | Chạm ô sát chỗ trống đổi vị trí, cộng một nước | Thiếu chế độ ghép tranh. |
| Liquid Sort | Một lần rót hợp lệ bảo toàn tổng lượng nước | Bàn sinh riêng, chưa so độ khó từng bàn. |
| Ludo | Kiểm tra điều kiện xuất quân cho cả sáu mặt | Chưa kiểm hết bắt quân, ô an toàn và về đích. |
| Memory Pairs | Lật đúng một cặp tăng điểm và khóa cặp | Chưa đo thời gian lật sai và cách lưu kỷ lục. |
| Memory Keys | Bắt đầu chuỗi, nhập đúng phím đầu | Bài thử bỏ qua thời gian chờ hoạt ảnh. |
| Minesweeper | Mở góc lần đầu an toàn, đủ số mìn | Đã thêm kéo xuống để gắn cờ. Chưa thử cử chỉ trên máy thật. |
| Paddle Duel | Vợt không vượt biên và mốc thắng là 5 | Chưa đo phản xạ máy, góc bóng và đa chạm. |
| Quick 100 | Khởi tạo đủ 10, 20, 100, 200 và 400 bóng, bỏ qua số sai, kết thúc ván 400 | Đã bỏ thay số tại chỗ. Vị trí vẫn phân vùng chống chồng, chưa có nháy gợi ý khi chờ lâu. |
| Schulte Table | Nhấn từ 1 tới số cuối hoàn thành bàn | Cần so cách ghi kỷ lục thời gian. |
| Element Clash, trước đây là Sliding Tiles | Lượt trống trừ 3 giây, bộ ba thường gây 3 sát thương, sáu viên có một viên mạnh và khắc hệ gây 16 | Đã tách khỏi Number Slide. Chưa so hoạt ảnh rơi, lưu ván và mọi chuỗi liên hoàn. |
| Snake | Ăn mồi tăng độ dài và tăng một điểm | Chưa so tốc độ thao tác liên tiếp và hồi sinh. |
| Spider Solitaire | Chia mười lá, còn 40 lá chưa chia | Chưa thử hết tám bộ K đến A. |
| Spin Stop | Dừng ở tâm cộng 5 điểm | Đã chuyển sang chạm sân chơi. Chưa so góc biên. |
| Stair Dash | Chọn đúng bên tăng một bậc | Đã cho chạm hai nửa sân. Chưa so hàng đợi thao tác nhanh. |
| Shelf Sort | Giải hai lớp Easy liên tiếp, bốn bộ được 30 điểm | Đã thêm combo và đếm ngược. Unity còn dùng hai lớp hữu hạn và chọn bằng chạm, APK kéo món và sinh thêm hàng. |
| Sudoku | Bàn có một nghiệm, nhập hết ô còn thiếu thì thắng | Chưa có ghi chú từng ô và đủ các tùy chọn hỗ trợ. |
| Lights and Loot | Bật rồi tắt đèn đổi trạng thái | Unity có sáu đèn. Chưa khớp cách dùng một công tắc và xác suất thưởng. |
| Falling Blocks | Thả thẳng khóa bốn ô, không cộng điểm khi chưa đầy hàng | Đã sửa chạm xoay, kéo, thả và điểm dòng. Chưa so phân bố khối kế tiếp. |
| Tic-Tac-Toe | Đánh ô đầu có ghi quân | Chưa so thuật toán từng mức máy hoặc ván hòa. |
| Tower Stack | Hai lần đặt chuẩn liên tiếp cho tổng 6 điểm | Đã sửa combo. Unity còn xếp một trục, APK đổi trục trong không gian 3D. |
| Marble Trail | Chèn viên cùng màu tạo nhóm từ ba viên và ghi điểm | Đã nhân điểm với combo. Unity còn chọn trực tiếp viên đích thay vì ngắm theo quỹ đạo, chưa mô phỏng đầy đủ tách và lùi chuỗi. |

## Chạy lại

Dùng một bản sao Unity dành cho kiểm thử với định danh ứng dụng riêng vì các lượt chơi có thể ghi PlayerPrefs. Chép Tools/RuleAudit/RuleChecks.cs vào Assets/Scripts và Tools/RuleAudit/RuleProbe.cs vào Assets/Editor trong bản sao. Mở Unity với -batchmode -projectPath đường_dẫn_bản_sao -executeMethod RuleProbe.Open và để trình thử tự thoát. Kết quả nằm ở Rules.result. Bài kiểm tra bố cục chạy tách riêng. Kết quả kiểm tra luật chơi lưu ở Logs/logic-37.txt.

Điểm cao của Element Clash, Spring Jump, Downwell, Shelf Sort, Falling Blocks, Tower Stack và Marble Trail dùng khóa mới để tách hai thang điểm. Dữ liệu cũ vẫn được giữ. Vàng nhận khi chơi cũng thay đổi ở các trò có công thức thưởng đã sửa. Bản thử Play Mode không cập nhật ứng dụng Android đã cài.
