using System;
using System.Collections.Generic;
using System.Globalization;
using MySqlConnector;

namespace RapChieuPhim
{
    /// <summary>Quản lý danh sách phim, suất chiếu (List) và lưu/đọc dữ liệu trong MySQL.</summary>
    public class CinemaManager
    {
        private List<Movie> movies = new List<Movie>();
        private List<Showtime> showtimes = new List<Showtime>();

        public List<Movie> Movies { get { return movies; } }
        public List<Showtime> Showtimes { get { return showtimes; } }

        // ---------------- Quản lý phim ----------------

        /// <summary>Thêm phim. Trả về false nếu tên phim đã tồn tại.</summary>
        public bool AddMovie(Movie m)
        {
            foreach (Movie x in movies)
            {
                if (string.Equals(x.Title, m.Title, StringComparison.OrdinalIgnoreCase)) return false;
            }
            InsertMovie(m);
            movies.Add(m);
            return true;
        }

        /// <summary>Xóa phim (các suất chiếu của phim bị xóa theo nhờ khóa ngoại ON DELETE CASCADE).</summary>
        public void RemoveMovie(int index)
        {
            Movie m = movies[index];
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlCommand cmd = new MySqlCommand("DELETE FROM movies WHERE id = @id", c))
            {
                cmd.Parameters.AddWithValue("@id", m.Id);
                cmd.ExecuteNonQuery();
            }
            for (int i = showtimes.Count - 1; i >= 0; i--)
            {
                if (showtimes[i].Movie == m) showtimes.RemoveAt(i);
            }
            movies.RemoveAt(index);
        }

        /// <summary>Đổi ảnh poster của phim.</summary>
        public void UpdatePoster(Movie m, string poster)
        {
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlCommand cmd = new MySqlCommand("UPDATE movies SET poster = @p WHERE id = @id", c))
            {
                cmd.Parameters.AddWithValue("@p", poster);
                cmd.Parameters.AddWithValue("@id", m.Id);
                cmd.ExecuteNonQuery();
            }
            m.Poster = poster;
        }

        /// <summary>Số suất chiếu của một phim.</summary>
        public int CountShowtimes(Movie m)
        {
            int n = 0;
            foreach (Showtime s in showtimes)
            {
                if (s.Movie == m) n++;
            }
            return n;
        }

        // ---------------- Quản lý suất chiếu ----------------

        /// <summary>Tạo suất chiếu mới. Ném ArgumentException nếu ngày giờ sai hoặc trùng lịch phòng.</summary>
        public Showtime AddShowtime(Movie movie, string room, string date, string time)
        {
            Showtime st = new Showtime(movie, room, date.Trim(), time.Trim());
            DateTime start, end;
            try
            {
                start = st.GetStart();
                end = st.GetEnd();
            }
            catch (FormatException ex)
            {
                throw new ArgumentException(ex.Message);
            }
            // Kiểm tra trùng giờ trong cùng một phòng
            foreach (Showtime x in showtimes)
            {
                if (x.Room != room) continue;
                if (start < x.GetEnd() && x.GetStart() < end)
                {
                    throw new ArgumentException("Phòng " + room + " đã có suất " + x.Movie.Title
                        + " lúc " + x.Time + " ngày " + x.Date + " (trùng giờ chiếu).");
                }
            }
            InsertShowtime(st);
            showtimes.Add(st);
            return st;
        }

        /// <summary>Lưu một lần đặt vé (bookings + booking_seats) trong 1 transaction.
        /// Trả về false nếu có ghế bị trùng (lỗi 1062) - khi đó đã rollback và nạp lại ghế từ CSDL.</summary>
        public bool SaveBooking(Booking b)
        {
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlTransaction tx = c.BeginTransaction())
            {
                try
                {
                    int bookingId;
                    using (MySqlCommand cmd = new MySqlCommand(
                        "INSERT INTO bookings (showtime_id, customer_name, total_amount) VALUES (@s, @n, @t)", c, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", b.Showtime.Id);
                        cmd.Parameters.AddWithValue("@n", b.CustomerName);
                        cmd.Parameters.AddWithValue("@t", b.GetTotal());
                        cmd.ExecuteNonQuery();
                        bookingId = (int)cmd.LastInsertedId;
                    }
                    foreach (Seat seat in b.Seats)
                    {
                        using (MySqlCommand cmd = new MySqlCommand(
                            "INSERT INTO booking_seats (booking_id, showtime_id, seat_name, seat_type, price) "
                            + "VALUES (@b, @s, @n, @ty, @p)", c, tx))
                        {
                            cmd.Parameters.AddWithValue("@b", bookingId);
                            cmd.Parameters.AddWithValue("@s", b.Showtime.Id);
                            cmd.Parameters.AddWithValue("@n", seat.Name);
                            cmd.Parameters.AddWithValue("@ty", seat.SeatType);
                            cmd.Parameters.AddWithValue("@p", seat.Price);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                    return true;
                }
                catch (MySqlException ex)
                {
                    tx.Rollback();
                    ReloadSeats(b.Showtime);
                    if (ex.Number == 1062) return false;   // ghế vừa bị người khác đặt
                    throw;
                }
            }
        }

        /// <summary>Nạp lại các ghế đã đặt của một suất chiếu từ bảng booking_seats.</summary>
        public void ReloadSeats(Showtime st)
        {
            st.ClearBooked();
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlCommand cmd = new MySqlCommand("SELECT seat_name FROM booking_seats WHERE showtime_id = @id", c))
            {
                cmd.Parameters.AddWithValue("@id", st.Id);
                using (MySqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) st.MarkBooked(rd.GetString("seat_name"));
                }
            }
        }

        // ---------------- Đọc / ghi MySQL ----------------

        /// <summary>Đọc phim và suất chiếu từ MySQL (tự tạo CSDL, bảng và dữ liệu mẫu nếu chưa có).</summary>
        public void LoadFromDatabase()
        {
            Database.Init();
            movies.Clear();
            showtimes.Clear();
            using (MySqlConnection c = Database.GetConnection())
            {
                using (MySqlCommand cmd = new MySqlCommand("SELECT id, title, genre, duration, poster FROM movies ORDER BY id", c))
                using (MySqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        Movie m = new Movie(rd.GetString("title"), rd.GetString("genre"), rd.GetInt32("duration"), rd.GetString("poster"));
                        m.Id = rd.GetInt32("id");
                        movies.Add(m);
                    }
                }
                using (MySqlCommand cmd = new MySqlCommand("SELECT id, movie_id, room, start_time FROM showtimes ORDER BY id", c))
                using (MySqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        Movie m = FindMovieById(rd.GetInt32("movie_id"));
                        if (m == null) continue;
                        DateTime start = rd.GetDateTime("start_time");
                        Showtime s = new Showtime(m, rd.GetString("room"),
                            start.ToString(Showtime.DATE_FORMAT, CultureInfo.InvariantCulture),
                            start.ToString(Showtime.TIME_FORMAT, CultureInfo.InvariantCulture));
                        s.Id = rd.GetInt32("id");
                        showtimes.Add(s);
                    }
                }
                // Ghế đã đặt: lấy từ booking_seats
                using (MySqlCommand cmd = new MySqlCommand("SELECT showtime_id, seat_name FROM booking_seats", c))
                using (MySqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        int sid = rd.GetInt32("showtime_id");
                        foreach (Showtime s in showtimes)
                        {
                            if (s.Id == sid) { s.MarkBooked(rd.GetString("seat_name")); break; }
                        }
                    }
                }
            }
            if (movies.Count == 0) AddSampleData();
        }

        private void InsertMovie(Movie m)
        {
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO movies (title, genre, duration, poster) VALUES (@t, @g, @d, @p)", c))
            {
                cmd.Parameters.AddWithValue("@t", m.Title);
                cmd.Parameters.AddWithValue("@g", m.Genre);
                cmd.Parameters.AddWithValue("@d", m.Duration);
                cmd.Parameters.AddWithValue("@p", m.Poster);
                cmd.ExecuteNonQuery();
                m.Id = (int)cmd.LastInsertedId;
            }
        }

        private void InsertShowtime(Showtime s)
        {
            using (MySqlConnection c = Database.GetConnection())
            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO showtimes (movie_id, room, start_time) VALUES (@m, @r, @t)", c))
            {
                cmd.Parameters.AddWithValue("@m", s.Movie.Id);
                cmd.Parameters.AddWithValue("@r", s.Room);
                cmd.Parameters.AddWithValue("@t", s.GetStart());
                cmd.ExecuteNonQuery();
                s.Id = (int)cmd.LastInsertedId;
            }
        }

        private Movie FindMovieById(int id)
        {
            foreach (Movie m in movies)
            {
                if (m.Id == id) return m;
            }
            return null;
        }

        /// <summary>Dữ liệu mẫu giống schema.sql (khi bảng movies còn trống).</summary>
        private void AddSampleData()
        {
            Movie m1 = new Movie("Dune: Hành Tinh Cát 2", "Khoa học viễn tưởng", 166, "posters/dune2.jpg");
            Movie m2 = new Movie("Godzilla x Kong: Đế Chế Mới", "Hành động, Phiêu lưu", 115, "");
            Movie m3 = new Movie("Mai", "Tâm lý, Tình cảm", 131, "");
            Movie m4 = new Movie("Kung Fu Panda 4", "Hoạt hình", 94, "posters/kungfu.jpg");
            Movie[] list = { m1, m2, m3, m4 };
            foreach (Movie m in list)
            {
                InsertMovie(m);
                movies.Add(m);
            }
            string date = DateTime.Today.AddDays(1).ToString(Showtime.DATE_FORMAT, CultureInfo.InvariantCulture);
            Showtime[] sts =
            {
                new Showtime(m1, "Phòng 1", date, "19:00"),
                new Showtime(m2, "Phòng 2", date, "18:50"),
                new Showtime(m3, "Phòng 3", date, "20:20"),
                new Showtime(m4, "Phòng 2", date, "15:00")
            };
            foreach (Showtime s in sts)
            {
                InsertShowtime(s);
                showtimes.Add(s);
            }
        }
    }
}
