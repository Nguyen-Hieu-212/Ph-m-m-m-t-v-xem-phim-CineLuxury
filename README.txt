HE THONG DAT VE XEM PHIM - C# Windows Forms + MySQL

CAC LOP: Movie, Seat, VipSeat (ke thua Seat), Showtime (mang 2 chieu Seat[,]),
Booking, CinemaManager (List<Movie>, List<Showtime>), Database (ket noi MySQL),
MainForm (giao dien 4 tab), Program.

CACH CHAY (Visual Studio 2022, can .NET 8 - workload ".NET desktop development")
1. Bat MySQL Server (cong 3306). Khong can tao database, chuong trinh tu tao
   database "rapchieuphim" va 4 bang movies, showtimes, bookings, booking_seats (theo schema.sql; bang showtimes kieu cu se tu bi xoa va tao lai) o lan chay dau.
2. Mo Database.cs, sua USER va PASSWORD cho dung voi MySQL cua ban.
3. Mo file RapChieuPhim.csproj bang Visual Studio. VS se tu tai thu vien MySqlConnector (NuGet) - can co mang.
4. Bam F5 de chay.

Anh poster mau: bo dune2.jpg va kungfu.jpg vao thu muc posters/ (ben canh file .csproj).
Anh duoc chon trong chuong trinh se tu chep vao thu muc posters ben canh file .exe.
