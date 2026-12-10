using System;
using System.Globalization;

namespace RapChieuPhim
{
    /// <summary>Lớp Suất chiếu: có mảng hai chiều Seat[,] biểu diễn sơ đồ ghế.</summary>
    public class Showtime
    {
        public const int ROWS = 5;      // số hàng ghế (A..E)
        public const int COLS = 8;      // số ghế mỗi hàng
        public const string DATE_FORMAT = "dd/MM/yyyy";
        public const string TIME_FORMAT = "HH:mm";

        public int Id { get; set; }                  // mã suất chiếu trong CSDL
        public Movie Movie { get; private set; }
        public string Room { get; private set; }     // phòng chiếu
        public string Date { get; private set; }     // ngày chiếu dd/MM/yyyy
        public string Time { get; private set; }     // giờ chiếu HH:mm
        private Seat[,] seats = new Seat[ROWS, COLS];

        public Showtime(Movie movie, string room, string date, string time)
        {
            Movie = movie;
            Room = room;
            Date = date;
            Time = time;
            // 3 hàng đầu (A, B, C) là ghế thường, 2 hàng cuối (D, E) là ghế VIP
            for (int i = 0; i < ROWS; i++)
            {
                for (int j = 0; j < COLS; j++)
                {
                    string name = "" + (char)('A' + i) + (j + 1);
                    if (i >= 3) seats[i, j] = new VipSeat(name);
                    else seats[i, j] = new Seat(name);
                }
            }
        }

        public Seat GetSeat(int row, int col)
        {
            return seats[row, col];
        }

        /// <summary>Thời điểm bắt đầu. Ném FormatException nếu ngày/giờ sai định dạng.</summary>
        public DateTime GetStart()
        {
            DateTime d, t;
            if (!DateTime.TryParseExact(Date, DATE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ||
                !DateTime.TryParseExact(Time, TIME_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                throw new FormatException("Ngày phải đúng dạng dd/MM/yyyy (vd 05/12/2026), giờ đúng dạng HH:mm (vd 19:30).");
            return d.Date + t.TimeOfDay;
        }

        /// <summary>Thời điểm kết thúc = bắt đầu + thời lượng phim.</summary>
        public DateTime GetEnd()
        {
            return GetStart().AddMinutes(Movie.Duration);
        }

        public int CountBooked()
        {
            int n = 0;
            for (int i = 0; i < ROWS; i++)
                for (int j = 0; j < COLS; j++)
                    if (seats[i, j].Booked) n++;
            return n;
        }

        public int CountFree()
        {
            return ROWS * COLS - CountBooked();
        }

        /// <summary>Bỏ đánh dấu tất cả ghế (dùng trước khi nạp lại từ CSDL).</summary>
        public void ClearBooked()
        {
            for (int i = 0; i < ROWS; i++)
                for (int j = 0; j < COLS; j++)
                    seats[i, j].Booked = false;
        }

        /// <summary>Đánh dấu một ghế đã đặt theo tên (vd "A1").</summary>
        public void MarkBooked(string seatName)
        {
            int row = seatName[0] - 'A';
            int col = int.Parse(seatName.Substring(1)) - 1;
            if (row >= 0 && row < ROWS && col >= 0 && col < COLS) seats[row, col].Booked = true;
        }

        /// <summary>Danh sách tên các ghế đã đặt, ngăn cách bằng dấu phẩy ("A1,E8").</summary>
        public string GetBookedSeats()
        {
            string s = "";
            for (int i = 0; i < ROWS; i++)
            {
                for (int j = 0; j < COLS; j++)
                {
                    if (seats[i, j].Booked)
                    {
                        if (s != "") s += ",";
                        s += seats[i, j].Name;
                    }
                }
            }
            return s;
        }

        /// <summary>Đánh dấu các ghế đã đặt từ chuỗi "A1,A2,B3" (dùng khi đọc từ CSDL).</summary>
        public void LoadBookedSeats(string list)
        {
            if (string.IsNullOrWhiteSpace(list)) return;
            foreach (string part in list.Split(','))
            {
                string name = part.Trim();
                int row = name[0] - 'A';
                int col = int.Parse(name.Substring(1)) - 1;
                if (row >= 0 && row < ROWS && col >= 0 && col < COLS) seats[row, col].Booked = true;
            }
        }

        public override string ToString()
        {
            return Movie.Title + " - " + Room + " - " + Date + " " + Time;
        }
    }
}
