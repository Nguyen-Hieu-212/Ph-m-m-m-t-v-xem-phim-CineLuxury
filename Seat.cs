namespace RapChieuPhim
{
    /// <summary>Ghế thường.</summary>
    public class Seat
    {
        public string Name { get; private set; }   // tên ghế, ví dụ A1
        public bool Booked { get; set; }           // đã đặt hay chưa

        public Seat(string name)
        {
            Name = name;
        }

        public virtual int Price { get { return 70000; } }
        public virtual string SeatType { get { return "Thường"; } }
    }

    /// <summary>Ghế VIP kế thừa Seat, ghi đè giá và loại ghế (đa hình).</summary>
    public class VipSeat : Seat
    {
        public VipSeat(string name) : base(name) { }

        public override int Price { get { return 100000; } }
        public override string SeatType { get { return "VIP"; } }
    }
}
