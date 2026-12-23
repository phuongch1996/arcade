# Quảng cáo trong PlayPouch

Android dùng Firebase App, Analytics và Remote Config 14.3.0 cùng Google Mobile Ads Unity 11.7.0. Tên gói Android là `com.vik.arcade`. Tệp `Assets/google-services.json` thuộc dự án Firebase `playpouch-f0832`. Bộ mã này chỉ dùng AdMob. Không có AppLovin MAX hoặc MREC.

## Vị trí và thời gian mặc định

| Vị trí | Cách hiển thị |
| --- | --- |
| App Open | Từ lần mở thứ nhất và ván thứ nhất. Khi khởi động có mạng, chỉ chờ quảng cáo tối đa 2 giây ở màn tải. Nếu đã vào thư viện thì bỏ qua. Có thể hiện khi quay lại từ nền sau ít nhất 10 giây kể từ lần đóng App Open trước. |
| Banner | Neo ở đáy theo chiều rộng an toàn. Giao diện giữ tối thiểu 11% chiều cao màn hình phía dưới và tăng khoảng trống khi banner cần thêm chỗ. Ẩn trong Shop và Settings. |
| Banner thu gọn | Có thể yêu cầu khi từ game về Home hoặc vào màn chọn chế độ. Khi bắt đầu chơi, chuyển sang banner thường. AdMob có thể trả banner thường cho yêu cầu thu gọn. |
| Interstitial | Kiểm tra lúc kết thúc ván thắng hoặc thua. Lần đầu từ giây 60 của phiên, mỗi lần tiếp theo cách lúc đóng quảng cáo giữa ván hoặc cuối ván ít nhất 60 giây. Nếu chưa tải xong thì bỏ qua lần đó. |
| Ad Break | Sau 60 giây chơi, lần bấm Pause đủ điều kiện hiện đếm ngược 3 giây. Resume, đổi màn hoặc đưa app xuống nền hủy đếm ngược. Đóng quảng cáo quay lại menu tạm dừng. Dùng chung giới hạn thời gian với quảng cáo cuối ván. |
| Rewarded | Người chơi tự chọn mở một theme hoặc nhận thêm đúng số Gold gốc khi ví còn chỗ. Chỉ cấp một lần sau tín hiệu nhận thưởng. Thời gian chờ tải khi nhấn tối đa 20 giây. |

Các game có cách đánh số màn khác nhau. Quy tắc `start_level` dùng số thứ tự ván chung của cả 35 game, bắt đầu từ 1. Một ván được ghi nhận khi kết thúc. Chọn độ khó và hồi sinh trong cùng ván không làm tăng bộ đếm. Mốc `ads_inter_level_range = 3` xét các ván 3, 6, 9… nếu đủ thời gian. Sau quảng cáo toàn màn hình, game chặn yêu cầu tự động khác trong ít nhất 2 giây.

## Firebase Remote Config

[Mẫu Firebase](AdMob-RemoteConfig.json) dùng cùng 31 khóa và điều kiện iOS như Orbit Hunt. [Bản trong Unity](../Assets/Resources/AdMobRemoteConfig.json) là nguồn mặc định khi chưa có dữ liệu Firebase. Khi cập nhật ID, đồng bộ hai tệp. Android dùng `defaultValue`, iOS dùng `conditionalValues.iOS` trên cùng tham số. Khi nhập mẫu, giữ các tham số khác đang sử dụng trong dự án Firebase.

Game đọc giá trị đã lưu rồi yêu cầu cấu hình khi khởi động với thời hạn bộ nhớ đệm 1 giờ. Thiếu khóa thì dùng mặc định trong [AdSettings.cs](../Assets/Scripts/AdSettings.cs). Mất mạng không chặn chơi. Các thay đổi áp dụng cho những lần hiển thị tiếp theo.

| Tham số | Mặc định | Ý nghĩa |
| --- | --- | --- |
| `ads_enabled` | true | Bật hoặc tắt toàn bộ vị trí. |
| `ads_aoa_type`, `ads_banner_type`, `ads_inter_type`, `ads_reward_type` | 1 | 1 dùng AdMob. Giá trị khác tắt riêng nhóm tương ứng. |
| `ads_aoa_show`, `ads_aoa_resume_game_show` | true | Bật riêng lúc khởi động hoặc trở lại từ nền. |
| `ads_aoa_open_count`, `ads_aoa_start_level`, `ads_aoa_duration` | 1, 1, 10 | Lần mở đầu tiên, ván đầu tiên, khoảng cách tính bằng giây. |
| `ads_banner_show`, `ads_collapse_show` | true | Tắt banner thường cũng tắt banner thu gọn. |
| `ads_collapse_start_level`, `ads_collapse_duration` | 1, 0 | Ván đầu tiên và khoảng cách giữa hai yêu cầu thu gọn. |
| `ads_inter_shown_on_level_end` | true | Bật quảng cáo cuối ván. |
| `ads_inter_start_level`, `ads_inter_level_range` | 1, 1 | Ván đầu tiên và chu kỳ tính theo ván. Chu kỳ tối thiểu là 1. |
| `ads_inter_first_show`, `ads_inter_duration` | 60, 60 | Giây chờ lần đầu và giây chờ giữa hai lần. |
| `ads_inter_ad_break_time` | 60 | Số giây chơi tối thiểu. Đặt 0 để tắt Ad Break. |
| `rewarded_reset_capping_time` | false | Khi bật, đóng Rewarded sẽ tính lại thời gian chờ Interstitial. |

## ID và quyền riêng tư

- App ID Android `ca-app-pub-2266966365312947~2385778037` và iOS `ca-app-pub-2266966365312947~6133451351` nằm trong `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`. Thay đổi App ID cần biên dịch lại ứng dụng.
- Bản phát hành dùng ID thật khi có ký hiệu `POCKET_ARCADE_LIVE_ADS` trên nền tảng tương ứng. Editor, Development Build và bản thiếu ký hiệu này dùng ID đơn vị thử nghiệm của Google.
- Firebase tự áp dụng điều kiện `device.os == 'ios'`. App Open dùng `ads_aoa_id_admob`, Reward dùng `ads_reward_id_admob`, Collapse dùng `ads_collapse_id`.
- `ads_banner_admob_type` bằng 2 chọn `ads_banner_id_admob`, mặc định chọn `ads_banner_fixed_id_admob`. Cả hai dùng chung ID Banner của từng nền tảng. `ads_inter_id_admob` và `ads_inter_ad_break_id_admob` dùng chung ID Inter của từng nền tảng.
- Native và MREC tắt. Các khóa `ads_enabled` và `rewarded_reset_capping_time` là tùy chọn tương thích riêng của PlayPouch. Chúng có giá trị mặc định cục bộ và không nằm trong 31 khóa của mẫu Orbit Hunt.
- Game kiểm tra [UMP](https://developers.google.com/admob/unity/privacy) trước khi yêu cầu quảng cáo trên thiết bị. Settings hiện Privacy options khi UMP yêu cầu. Cấu hình thông báo nằm trong tài khoản AdMob.
- Android đã có cấu hình Firebase. Để iOS tải Remote Config, cần thêm `Assets/GoogleService-Info.plist` đúng ứng dụng vào dự án trước khi xuất iOS. Khi thiếu tệp này, iOS dùng cấu hình mặc định cục bộ.
- Unity Editor dùng quảng cáo mô phỏng của SDK. Bộ kiểm tra `Tools/RuleAudit` với tùy chọn `-checkThemes` kiểm tra giới hạn thời gian, đóng màn hình, hủy, thưởng và lưu trạng thái. Kiểm tra mạng thật, biểu mẫu UMP và hiển thị trên thiết bị cần chạy bản di động.
