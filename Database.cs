using System;
using MySqlConnector;

namespace RapChieuPhim
{
    /// <summary>Kết nối MySQL. Nếu MySQL của bạn có mật khẩu khác thì sửa PASSWORD ở dưới. Bảng theo schema.sql (4 bảng).</summary>
    public static class Database
    {
        private const string HOST = "localhost";
        private const uint PORT = 3306;
        private const string DB_NAME = "rapchieuphim";
        private const string USER = "root";
        private const string PASSWORD = "28112006";      // <-- đổi thành mật khẩu MySQL của bạn

        private static string ConnString(bool withDb)
        {
            MySqlConnectionStringBuilder b = new MySqlConnectionStringBuilder();
            b.Server = HOST;
            b.Port = PORT;
            b.UserID = USER;
            b.Password = PASSWORD;
            b.CharacterSet = "utf8mb4";
            if (withDb) b.Database = DB_NAME;
            return b.ConnectionString;
        }

        /// <summary>Mở kết nối tới CSDL rapchieuphim.</summary>
        public static MySqlConnection GetConnection()
        {
            MySqlConnection c = new MySqlConnection(ConnString(true));
            c.Open();
            return c;
        }

        /// <summary>Tạo CSDL và 4 bảng theo schema.sql (movies, showtimes, bookings, booking_seats).
        /// Nếu phát hiện bảng showtimes kiểu cũ (có cột show_date) thì xóa bảng cũ đi để tạo lại theo schema mới.</summary>
        public static void Init()
        {
            using (MySqlConnection c = new MySqlConnection(ConnString(false)))
            {
                c.Open();
                Run(c, "CREATE DATABASE IF NOT EXISTS " + DB_NAME + " CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci");
            }
            using (MySqlConnection c = GetConnection())
            {
                Run(c, "CREATE TABLE IF NOT EXISTS movies ("
                     + "id INT AUTO_INCREMENT PRIMARY KEY, "
                     + "title VARCHAR(200) NOT NULL UNIQUE, "
                     + "genre VARCHAR(100) NOT NULL, "
                     + "duration INT NOT NULL, "
                     + "poster VARCHAR(255) NOT NULL DEFAULT '')");

                // Gỡ bảng cũ (showtimes có show_date/show_time/booked_seats) nếu còn tồn tại
                if (HasOldShowtimes(c))
                {
                    Run(c, "DROP TABLE IF EXISTS booking_seats");
                    Run(c, "DROP TABLE IF EXISTS bookings");
                    Run(c, "DROP TABLE IF EXISTS showtimes");
                }

                Run(c, "CREATE TABLE IF NOT EXISTS showtimes ("
                     + "id INT AUTO_INCREMENT PRIMARY KEY, "
                     + "movie_id INT NOT NULL, "
                     + "room VARCHAR(50) NOT NULL, "
                     + "start_time DATETIME NOT NULL, "
                     + "UNIQUE KEY uq_room_time (room, start_time), "
                     + "FOREIGN KEY (movie_id) REFERENCES movies(id) ON DELETE CASCADE)");
                Run(c, "CREATE TABLE IF NOT EXISTS bookings ("
                     + "id INT AUTO_INCREMENT PRIMARY KEY, "
                     + "showtime_id INT NOT NULL, "
                     + "customer_name VARCHAR(100) NOT NULL, "
                     + "total_amount INT NOT NULL, "
                     + "created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP, "
                     + "FOREIGN KEY (showtime_id) REFERENCES showtimes(id) ON DELETE CASCADE)");
                Run(c, "CREATE TABLE IF NOT EXISTS booking_seats ("
                     + "id INT AUTO_INCREMENT PRIMARY KEY, "
                     + "booking_id INT NOT NULL, "
                     + "showtime_id INT NOT NULL, "
                     + "seat_name VARCHAR(5) NOT NULL, "
                     + "seat_type VARCHAR(10) NOT NULL, "
                     + "price INT NOT NULL, "
                     + "UNIQUE KEY uq_seat_per_showtime (showtime_id, seat_name), "
                     + "FOREIGN KEY (booking_id) REFERENCES bookings(id) ON DELETE CASCADE, "
                     + "FOREIGN KEY (showtime_id) REFERENCES showtimes(id) ON DELETE CASCADE)");
            }
        }

        /// <summary>Kiểm tra bảng showtimes hiện có là kiểu cũ (có cột show_date) hay không.</summary>
        private static bool HasOldShowtimes(MySqlConnection c)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM information_schema.COLUMNS "
                + "WHERE TABLE_SCHEMA = @db AND TABLE_NAME = 'showtimes' AND COLUMN_NAME = 'show_date'", c))
            {
                cmd.Parameters.AddWithValue("@db", DB_NAME);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static void Run(MySqlConnection c, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, c))
            {
                cmd.ExecuteNonQuery();
            }
        }
    }
}
