# Kiểm tra gameplay của 35 trò trong Pocket Arcade

Đối chiếu ngày 16/12/2026 với bản 1089194, gói games.qkabi.offlinegames trên TapTap. Tài liệu APK-Gameplay-Audit.md cũ nói về một XAPK khác có 23 trò.

Các trò từ Spin Stop đến Marble Trail trong danh mục hiện tại đã được đối chiếu với TapTap ngày 21/12/2026.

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
| Downwell | Kéo ngang để di chuyển theo ngón tay. Dừng kéo hoặc nhấc tay để dừng di chuyển ngang. Cộng một điểm mỗi giây và một điểm cho mỗi bệ mới. | Khối rơi, xoay và nảy trên bệ rời. Bệ đã chạm chuyển màu xanh. Normal tăng tốc dần, Endless giữ tốc độ cuộn. Khối dừng ở hai mép bên, chỉ thua khi ra khỏi mép trên hoặc dưới. |
| FreeCell | Chạm để chuyển bài, kéo trả vào ô tạm, chuyển dây 5♦–4♠–3♦, thử nước sai, thu bài, lưu và tải ván | Đối chiếu ngày 18/12/2026. Cùng thế bài và chuỗi thao tác từ 493 xuống 471 điểm, bốn chồng đích lần lượt là 2♠, 9♥, 3♣ và A♦. Kiểm tra trong Unity dùng hàm xử lý cử chỉ. |
| Orchard Drop | Thử ghép cả 11 cấp, ghép dây chuyền, tải ván, tràn giỏ và hồi sinh. Hai quả chanh cho 21 điểm như trên TapTap. | Ngày 18/12/2026, vị trí rơi sau một giây khớp ở 30, 60 và 120 FPS trong Unity. Va chạm dùng mô phỏng riêng nên vị trí lăn cuối cùng có thể khác TapTap. |
| Five in a Row | Chạm trên bàn 13×13, đổi lượt, hoàn tác, thắng theo bốn hướng, chặn nước thứ năm và xử lý hòa. | Ngày 18/12/2026 đã chơi hai người và đấu máy Medium trên TapTap. Máy trong Unity dùng thuật toán riêng nên có thể chọn nước khác. |
| Headcount | Nhập 3, 6, 11 người ở Easy được 20 điểm và 2 vàng. Ở Hard, 6 người và 1 người ngoài hành tinh nhận đáp án 6 và cộng 7 điểm. Đã thử xóa số, tạm dừng, hồi sinh và vùng đáy 11%. | Chơi trực tiếp trên TapTap ngày 18/12/2026 ở Easy và Hard. Tái hiện các tình huống trên Unity Play Mode bằng dữ liệu kiểm thử. Thứ tự và màu nhân vật thay đổi theo ván. |
| Hoofbeat | Bấm ô hồng, chấm hồng chỉ lượt sau và có thể trùng ô. Sai hoặc hết giờ thì thua. | Đồng hồ chạy từ lần đúng đầu tiên. Mỗi bước đổi dáng ngựa, dịch đường và phát một nốt trong chuỗi 187 nốt. |
| Klondike | Chạm tự chuyển hoặc kéo cả dây xen màu. Cột trống nhận mọi hạng. Lật lá mới lộ, gom chồng rút, lưu ván. | Bắt đầu 500 điểm, trừ 1 cho mỗi nước, rút, gom hoặc hoàn tác. Thưởng thời gian theo độ khó. |
| Number Slide | Chạm ô sát chỗ trống đổi vị trí, cộng một nước | Thiếu chế độ ghép tranh. |
| Liquid Sort | Một lần rót hợp lệ bảo toàn tổng lượng nước | Đã thử TapTap 6×3, 10×4, 15×5. Mỗi bàn có hai ống trống. Unity sinh bàn riêng, lưu theo độ khó và tính kỷ lục ít lượt rót nhất. |
| Memory Pairs | Lật đúng một cặp tăng điểm và khóa cặp | Đã chơi TapTap 6×6, 8×8 và 10×10. Kỷ lục chung, 100 điểm mỗi cặp và mất 1 điểm mỗi lượt nếu đang có điểm. Mức trừ theo thời gian cuối ván là ước tính từ hai ván Easy. |
| Memory Keys | Tự phát bốn nốt, lặp chuỗi cũ và thêm một nốt, tính điểm từng phím đúng | Đã thử TapTap và Unity ở 4, 6 và 8 phím. Chưa đối chiếu hồi sinh bằng vé trên TapTap. |
| Minesweeper | 13×13 (16 mìn), 13×19 (37), 13×26 (67), Challenge 1–26 hàng | Đã chơi trên TapTap và thử vuốt cờ, ô đầu an toàn, thời gian, thắng và thua trong Unity. Chưa thử APK mới trên điện thoại. |
| Paddle Duel | Chọn bên, giao bóng khi chạm, kéo vợt, nảy tường và vợt, bên đầu tiên đạt 5 điểm thắng | Đã chơi TapTap và kiểm tra 3 mức máy, hai bên trên Unity. Chưa thử đa chạm trên điện thoại. |
| Quick 100 | Bóng xếp chồng từ số lớn xuống, bấm từ 1 trở lên, nhấn Hint để làm số tiếp theo nhấp nhô với giá 1 vé, kỷ lục thời gian | Đã chơi TapTap và thử Unity ở 10, 20, 100, 200, 400 bóng, cả chạm nhanh và hết giờ. Chưa kiểm tra hồi sinh bằng vé trên TapTap. |
| Schulte Table | Đúng +10, sai −10, tối thiểu 0. Nhân điểm với thời gian chuẩn chia cho thời gian chơi, giới hạn hệ số 0,5–5. | Đã chơi 3×3 đến 9×9 trên TapTap và thử Unity. Lưu riêng thời gian nhanh nhất và điểm cao nhất theo kích thước. |
| Element Clash | Bàn 6×5, kéo chéo đổi trực tiếp. Giữ viên tốn thời gian. Sau khi đổi ô, số giây trừ thêm là 3 trừ số nhóm ban đầu, tối thiểu 0. Đồng hồ hồi 0,4 giây mỗi viên nhân số combo. | Đã chơi trên TapTap và phát lại cùng dãy viên trong Unity. Bốn nhóm tăng từ 69 lên 129 điểm, đối thủ mới 200 máu. Ghép ba đồng hồ lên 132 điểm, còn 197 máu. Kiểm tra thêm rơi liên hoàn, lưu và hết giờ. |
| Snake | Bàn 17×27, tự chạy từ 5 đốt. Ba mức khoảng 317 / 233 / 167 ms mỗi ô, đo theo bước di chuyển trên giả lập TapTap. Vuốt rẽ đi ngay một ô, ăn mồi thêm 1 điểm và 1 đốt. | Đã chơi cả ba mức trên TapTap. Unity đã thử vuốt nhanh, đâm thân, chạm tường, thu thân, tạm dừng, hồi sinh và trả thưởng một lần. Giữ điều khiển bằng vuốt. TapTap hết vé nên chỉ thử hồi sinh trong Unity. |
| Spider Solitaire | 104 lá, 10 cột, 1/2/4 chất. Chạm tự xếp hoặc kéo dây cùng chất. Khởi đầu 500 điểm, chuyển bài −1, chia hàng không trừ điểm. Thu mỗi bộ K–A cộng 100 và xóa lịch sử hoàn tác. | Đã chơi cả ba mức trên TapTap, tải lại ván và ghép một bộ từ 477 lên 577. Unity đã thử tám bộ liên tiếp trên bàn kiểm thử, hết nước, lưu ván, gợi ý và hoàn tác. Hai nút hỗ trợ dùng vé theo hệ thống của dự án. |
| Spin Stop | Chạm tâm 5 lần được 25 điểm. Chạm phần xanh thêm 1. Trượt ra ngoài thì giữ kim trước khi kết thúc. | Góc ±17° và ±4° ước lượng từ vòng trên TapTap. Có chế độ thường và vô tận. |
| Stair Dash | Xếp hàng 5 lần chạm đúng bên, nhảy đủ 5 bậc. Chạm sai thì rơi trước khi hiện kết quả. | Bắt đầu đếm sau bước đầu. Nhịp nhảy được chỉnh theo quan sát. |
| Shelf Sort | Mỗi hàng có 3 kệ, mỗi kệ 3 chỗ. Thử cả 3 kích thước, kéo món, đẩy lớp sau lên và ghi 3 rồi 6 điểm. Tiếp tục được ván đang chơi. | Tự sinh thêm lớp. Thời gian combo 3 giây và cách phân phối vật phẩm là lựa chọn của bản Unity. |
| Sudoku | Ba bàn thử có 36, 46, 56 ô trống và một nghiệm. Thử ghi chú, tẩy, lưu ván, nhập đủ số, tính thời gian và tùy chọn khi tạm dừng. | Ưu tiên tính duy nhất khi bỏ số. Gợi ý dùng vé. |
| Falling Blocks | Tự rơi từ trên bàn 10×20, có 3 khối tiếp theo, bóng đáp và lưu ván. Vuốt thả vào chỗ trống, xóa một hàng được 10 điểm. | Dùng túi 7 khối. Giữ thao tác vuốt, bỏ phím hướng. |
| Tic-Tac-Toe | Máy mức Khó đi giữa sau khi người chơi đánh góc. Có ván hòa, ván thắng hàng ngang và thời gian kẻ đường thắng trước khi hiện kết quả. | Máy đánh bằng minimax và chọn ngẫu nhiên tùy mức. Chưa xác định tỉ lệ chọn ngẫu nhiên của TapTap. |
| Tower Stack | Hai lần đặt chuẩn đạt 6 điểm. Kiểm tra hai mảnh cắt 15×229 và 214×22, camera theo tâm tầng, rơi trượt trước khi tổng kết. | Ngày 22/12/2026 đã đối chiếu trên TapTap. Mặt tháp ở khoảng 65% chiều cao, có bóng đổ và hiệu ứng khi đặt chuẩn. Giữ nền đen với ánh sáng sau tháp và khoảng trống 11%. Đã thử hồi sinh, hoàn tác hai tầng và xếp 63 tầng trong Unity. |
| Marble Trail | Chạm đổi bi, bắn 5 viên liên tiếp, kiểm tra 3 đường đi, trúng đích, tách chuỗi và lùi để nối nhóm thứ hai. Hai nhóm 3 bi được 9 điểm. Có lưu ván. | Đường cong vẽ riêng, mở sẵn cả 3 bản đồ. Tốc độ bay và lùi chuỗi được chỉnh theo quan sát. |

## Chạy lại

Dùng một bản sao Unity dành cho kiểm thử với định danh ứng dụng riêng vì các lượt chơi có thể ghi PlayerPrefs. Chép Tools/RuleAudit/RuleChecks.cs vào Assets/Scripts và Tools/RuleAudit/RuleProbe.cs vào Assets/Editor trong bản sao. Mở Unity với -batchmode -projectPath đường_dẫn_bản_sao -executeMethod RuleProbe.Open và để trình thử tự thoát. Kết quả nằm ở Rules.result. Bài kiểm tra bố cục chạy tách riêng. Kết quả kiểm tra luật chơi lưu ở Rules.result.

Điểm cao của Element Clash, Spring Jump, Downwell, Shelf Sort, Falling Blocks, Tower Stack và Marble Trail dùng khóa mới để tách hai thang điểm. Dữ liệu cũ vẫn được giữ. Vàng nhận khi chơi cũng thay đổi ở các trò có công thức thưởng đã sửa. Bản thử Play Mode không cập nhật ứng dụng Android đã cài.
