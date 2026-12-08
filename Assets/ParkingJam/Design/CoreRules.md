Chặng 0 — Luật nền của prototype

Tọa độ level
- Bàn có width cột và height hàng.
- Tọa độ bắt đầu từ 0 ở góc trên bên trái: column tăng sang phải, row tăng xuống dưới.
- Mỗi xe có id, hàng, cột đầu, độ dài, hướng ngang/dọc, màu và cờ isTarget.

Luật di chuyển
- Xe chỉ trượt theo trục thân xe; xe ngang đi trái/phải, xe dọc đi lên/xuống.
- Xe không xoay, không đi xuyên xe khác, không ra ngoài bàn.
- Người chơi kéo xe theo một hướng. Khi nhả tay, xe hít vào ô gần nhất hợp lệ.
- Một lần kéo hợp lệ tính một nước, dù xe đi một hay nhiều ô.

Điều kiện thắng
- Ở L1–L10, xe đỏ dài hai ô. Trường `exitSide` chọn cạnh có cổng (`left`, `right`, `top`, `bottom`). Trường `exitRow` là chỉ số làn tính từ 0.
- Với cổng trái hoặc phải, xe đỏ nằm ngang trên hàng chỉ định. Với cổng trên hoặc dưới, xe đỏ nằm dọc trong cột chỉ định. Thắng khi đầu xe chạm ô biên ở phía cổng.
- Với level nhiều cổng trong tương lai, mọi xe được đánh dấu là mục tiêu phải thoát qua cổng cùng màu. Xe không phải mục tiêu có thể ở lại.
- Game không có đồng hồ hoặc trạng thái thua. Nếu sau này có giới hạn nước, giới hạn chỉ ảnh hưởng phần thưởng/sao; người chơi vẫn có thể hoàn thành level.

Chơi lại và tiến trình
- Chơi lại khôi phục bố cục gốc và đưa bộ đếm nước về 0.
- L1-L3 luôn trao 3 sao khi hoàn thành. Từ L4, mỗi level có ngưỡng 3 sao và 2 sao riêng; dưới ngưỡng 2 sao vẫn nhận 1 sao.
- Hoàn thành mỗi màn từ L1 đến L9 mở màn tiếp theo. Người chơi có thể chơi lại để cải thiện số sao.
- Mỗi màn chỉ trao xu ở lần hoàn thành đầu tiên. L3 mở cửa hàng và gợi ý. Lần đầu vào L3 tặng 1 lượt và hướng dẫn dùng. Hoàn thành L10 lần đầu trao thêm 1 lượt gợi ý.
- Số sao tốt nhất, xu và lượt gợi ý được lưu trên thiết bị.

Phạm vi chặng 3
- Dựng đầy đủ L1-L10 từ dữ liệu JSON, gồm trụ bê tông cố định ở các level được chỉ định.
- Có clip giới thiệu trước L1 và hướng dẫn bàn tay trên bàn chơi ở L3, nút gợi ý từ L3, mở khóa level, sao tốt nhất và phần thưởng xu/gợi ý cơ bản.
- Solver BFS dùng để xác nhận level và số nước tối ưu; API gợi ý chỉ được phép dùng từ L3.
- Cổng màu và các cơ chế từ L11 thuộc các chương tiếp theo trong tài liệu thiết kế.
- Dữ liệu level được tách khỏi luật và phần trình bày để có thể chỉnh bố cục mà không sửa code gameplay.
