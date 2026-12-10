namespace RapChieuPhim
{
    /// <summary>Lớp Phim.</summary>
    public class Movie
    {
        public int Id { get; set; }                // mã phim trong CSDL
        public string Title { get; private set; }  // tên phim
        public string Genre { get; private set; }  // thể loại
        public int Duration { get; private set; }  // thời lượng (phút)
        public string Poster { get; set; }         // đường dẫn ảnh poster ("" nếu chưa có)

        public Movie(string title, string genre, int duration, string poster)
        {
            Title = title;
            Genre = genre;
            Duration = duration;
            Poster = poster;
        }

        public override string ToString()
        {
            return Title + " (" + Genre + ", " + Duration + " phút)";
        }
    }
}
