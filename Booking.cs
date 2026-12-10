using System.Collections.Generic;
using System.Text;

namespace RapChieuPhim
{
    /// <summary>Lớp Đặt vé: một lần đặt vé của khách cho một suất chiếu.</summary>
    public class Booking
    {
        private string customerName;
        private Showtime showtime;
        private List<Seat> seats = new List<Seat>();

        public string CustomerName { get { return customerName; } }
        public Showtime Showtime { get { return showtime; } }
        public List<Seat> Seats { get { return seats; } }

        public Booking(string customerName, Showtime showtime)
        {
            this.customerName = customerName;
            this.showtime = showtime;
        }

        /// <summary>Định dạng tiền kiểu Việt Nam: 170000 -> 170.000</summary>
        public static string Money(int v)
        {
            return v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
        }

        public void AddSeat(Seat seat)
        {
            seats.Add(seat);
        }

        /// <summary>Tính tổng tiền các ghế đã chọn.</summary>
        public int GetTotal()
        {
            int total = 0;
            foreach (Seat s in seats) total += s.Price;
            return total;
        }

        /// <summary>Xác nhận đặt vé: nếu có ghế đã bị đặt thì thất bại, ngược lại đánh dấu tất cả ghế là đã đặt.</summary>
        public bool Confirm()
        {
            if (seats.Count == 0) return false;
            foreach (Seat s in seats)
            {
                if (s.Booked) return false;
            }
            foreach (Seat s in seats) s.Booked = true;
            return true;
        }

        /// <summary>Nội dung "vé" để in ra màn hình.</summary>
        public string PrintTicket()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== VÉ XEM PHIM ==========");
            sb.AppendLine("Khách hàng : " + customerName);
            sb.AppendLine("Phim       : " + showtime.Movie.Title);
            sb.AppendLine("Phòng      : " + showtime.Room);
            sb.AppendLine("Ngày chiếu : " + showtime.Date);
            sb.AppendLine("Giờ chiếu  : " + showtime.Time);
            sb.AppendLine("---------------------------------");
            foreach (Seat s in seats)
            {
                sb.AppendLine(string.Format("Ghế {0,-4} {1,-7} {2,10} đ", s.Name, s.SeatType, Money(s.Price)));
            }
            sb.AppendLine("---------------------------------");
            sb.AppendLine("TỔNG TIỀN: " + Money(GetTotal()) + " đ");
            sb.AppendLine("=================================");
            return sb.ToString();
        }
    }
}
