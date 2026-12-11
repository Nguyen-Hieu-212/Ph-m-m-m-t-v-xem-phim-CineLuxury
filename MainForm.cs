using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace RapChieuPhim
{
    /// <summary>Giao diện chính: 4 tab (Quản lý phim, Quản lý suất chiếu, Đặt vé, Xem thông tin).</summary>
    public class MainForm : Form
    {
        private CinemaManager manager = new CinemaManager();
        private bool loading = false;      // true khi đang nạp lại combobox

        // Tab 1: quản lý phim
        private TextBox txtTitle = new TextBox();
        private TextBox txtGenre = new TextBox();
        private TextBox txtDuration = new TextBox();
        private Label lblPoster = new Label();
        private FlowLayoutPanel pnlCards = new FlowLayoutPanel();
        private int selectedMovie = -1;          // phim đang được chọn
        private string chosenPoster = "";        // ảnh vừa chọn khi thêm phim
        private string pickedName = "";          // tên file ảnh vừa chọn

        // Tab 2: quản lý suất chiếu
        private ComboBox cbMovie = new ComboBox();
        private ComboBox cbRoom = new ComboBox();
        private TextBox txtDate = new TextBox();
        private TextBox txtTime = new TextBox();
        private DataGridView gridShow = new DataGridView();

        // Tab 3: đặt vé
        private ComboBox cbShowBook = new ComboBox();
        private Panel pnlSeats = new Panel();
        private TextBox txtCustomer = new TextBox();
        private Label lblSelected = new Label();
        private Label lblTotal = new Label();
        private List<Seat> selectedSeats = new List<Seat>();

        // Tab 4: xem thông tin
        private ComboBox cbShowInfo = new ComboBox();
        private TextBox txtInfo = new TextBox();

        public MainForm()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Hệ thống đặt vé xem phim";
            ClientSize = new Size(940, 640);
            StartPosition = FormStartPosition.CenterScreen;

            try
            {
                manager.LoadFromDatabase();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.TabPages.Add(BuildMovieTab());
            tabs.TabPages.Add(BuildShowtimeTab());
            tabs.TabPages.Add(BuildBookingTab());
            tabs.TabPages.Add(BuildInfoTab());
            Controls.Add(tabs);

            RefreshAll();

            // Vẽ lại sơ đồ ghế sau khi form đã phóng theo DPI để các nút ghế có kích thước đúng
            Shown += (s, e) => BuildSeatGrid();
        }

        // ---------- tiện ích tạo control ----------
        /// <summary>Tạo thanh điều khiển tự xếp hàng (không bị chồng chữ dù phông chữ/DPI lớn).</summary>
        private FlowLayoutPanel MakeBar(DockStyle dock)
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = dock;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            f.WrapContents = true;
            f.Padding = new Padding(5);
            return f;
        }

        /// <summary>Nhãn tự co theo độ dài chữ, canh giữa theo chiều dọc với ô nhập bên cạnh.</summary>
        private Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Margin = new Padding(6, 7, 2, 0);
            return l;
        }

        /// <summary>Đặt kích thước và khoảng cách cho ô nhập / combobox trong thanh điều khiển.</summary>
        private Control Field(Control c, int width)
        {
            c.Width = width;
            c.Margin = new Padding(2, 3, 8, 3);
            return c;
        }

        /// <summary>Nút tự giãn theo chữ (chữ không bị cắt).</summary>
        private Button MakeButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(80, 27);
            b.Padding = new Padding(6, 0, 6, 0);
            b.Margin = new Padding(3, 3, 6, 3);
            b.Click += onClick;
            return b;
        }

        private void ShowDbError(Exception ex)
        {
            MessageBox.Show("Lỗi cơ sở dữ liệu MySQL:\n" + ex.Message
                + "\n\nHãy kiểm tra MySQL đã chạy chưa và USER/PASSWORD trong file Database.cs.",
                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void Info(string msg)
        {
            MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // =============== TAB 1: QUẢN LÝ PHIM ===============
        private TabPage BuildMovieTab()
        {
            TabPage page = new TabPage("Quản lý phim");

            FlowLayoutPanel top = MakeBar(DockStyle.Top);

            top.Controls.Add(MakeLabel("Tên phim:"));
            top.Controls.Add(Field(txtTitle, 200));
            top.Controls.Add(MakeLabel("Thể loại:"));
            top.Controls.Add(Field(txtGenre, 150));
            top.Controls.Add(MakeLabel("Thời lượng (phút):"));
            top.Controls.Add(Field(txtDuration, 60));
            top.SetFlowBreak(txtDuration, true);

            top.Controls.Add(MakeButton("Chọn ảnh poster...", (s, e) => ChoosePoster()));
            lblPoster.Text = "(chưa chọn ảnh)";
            lblPoster.AutoSize = true;
            lblPoster.Margin = new Padding(3, 8, 20, 0);
            top.Controls.Add(lblPoster);
            top.Controls.Add(MakeButton("Thêm phim", (s, e) => AddMovie()));
            top.Controls.Add(MakeButton("Đổi ảnh phim đã chọn", (s, e) => ChangePoster()));
            top.Controls.Add(MakeButton("Xóa phim đã chọn", (s, e) => DeleteMovie()));

            pnlCards.Dock = DockStyle.Fill;
            pnlCards.AutoScroll = true;
            pnlCards.WrapContents = true;
            pnlCards.Padding = new Padding(5);

            page.Controls.Add(pnlCards);
            page.Controls.Add(top);
            return page;
        }

        /// <summary>Cho người dùng chọn ảnh, chép vào thư mục posters. Trả về đường dẫn ảnh, hoặc null nếu hủy/lỗi.</summary>
        private string PickPosterFile()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif";
            if (dlg.ShowDialog() != DialogResult.OK) return null;
            try
            {
                // Chép ảnh vào thư mục posters cạnh file .exe để không bị mất khi di chuyển ảnh gốc
                string dir = Path.Combine(Application.StartupPath, "posters");
                Directory.CreateDirectory(dir);
                string name = DateTime.Now.Ticks + "_" + Path.GetFileName(dlg.FileName);
                File.Copy(dlg.FileName, Path.Combine(dir, name));
                pickedName = Path.GetFileName(dlg.FileName);
                return "posters/" + name;
            }
            catch (IOException ex)
            {
                MessageBox.Show("Không chép được ảnh: " + ex.Message);
                return null;
            }
        }

        /// <summary>Chọn ảnh cho phim sắp thêm (dùng khi bấm "Thêm phim").</summary>
        private void ChoosePoster()
        {
            string path = PickPosterFile();
            if (path == null) return;
            chosenPoster = path;
            lblPoster.Text = pickedName.Length > 22 ? pickedName.Substring(0, 22) + "..." : pickedName;
        }

        /// <summary>Đổi ảnh cho phim đang được chọn trong danh sách.</summary>
        private void ChangePoster()
        {
            if (selectedMovie < 0 || selectedMovie >= manager.Movies.Count)
            {
                Info("Vui lòng bấm chọn một phim (khung phim) cần đổi ảnh.");
                return;
            }
            string path = PickPosterFile();
            if (path == null) return;
            try
            {
                manager.UpdatePoster(manager.Movies[selectedMovie], path);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
                return;
            }
            BuildMovieCards();
        }

        /// <summary>Dựng lại các khung phim: ảnh ở trên, thông tin ngay bên dưới trong cùng một khung.</summary>
        private void BuildMovieCards()
        {
            pnlCards.SuspendLayout();
            foreach (Control old in pnlCards.Controls) old.Dispose();
            pnlCards.Controls.Clear();
            if (selectedMovie >= manager.Movies.Count) selectedMovie = -1;

            for (int i = 0; i < manager.Movies.Count; i++)
            {
                int index = i;
                Movie m = manager.Movies[i];

                Panel card = new Panel();
                card.Size = new Size(190, 330);
                card.Margin = new Padding(6);
                card.BackColor = (i == selectedMovie) ? Color.FromArgb(0, 120, 215) : Color.Silver;
                card.Padding = new Padding(3);
                card.Cursor = Cursors.Hand;

                Panel inner = new Panel();
                inner.Dock = DockStyle.Fill;
                inner.BackColor = Color.White;

                PictureBox pic = new PictureBox();
                pic.Dock = DockStyle.Top;
                pic.Height = 220;
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                ShowPoster(pic, m);

                Label info = new Label();
                info.Dock = DockStyle.Fill;
                info.TextAlign = ContentAlignment.MiddleCenter;
                info.Text = m.Title + "\n" + m.Genre + "\n" + m.Duration + " phút\nSố suất chiếu: " + manager.CountShowtimes(m);
                info.Font = new Font(Font, FontStyle.Regular);

                inner.Controls.Add(info);
                inner.Controls.Add(pic);
                card.Controls.Add(inner);

                EventHandler chon = (s, e) => { selectedMovie = index; BuildMovieCards(); };
                card.Click += chon;
                inner.Click += chon;
                pic.Click += chon;
                info.Click += chon;
                pnlCards.Controls.Add(card);
            }
            pnlCards.ResumeLayout();
        }

        /// <summary>Hiện ảnh poster; nếu chưa có ảnh thì hiện ô xám ghi "Chưa có ảnh".</summary>
        private void ShowPoster(PictureBox pic, Movie m)
        {
            string file = string.IsNullOrEmpty(m.Poster) ? "" : Path.Combine(Application.StartupPath, m.Poster);
            if (file != "" && File.Exists(file))
            {
                try
                {
                    // đọc qua bộ nhớ để không khóa file ảnh
                    using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read))
                    using (Image img = Image.FromStream(fs))
                    {
                        pic.Image = new Bitmap(img);
                    }
                    return;
                }
                catch (Exception)
                {
                    // file không phải ảnh -> hiện ô xám
                }
            }
            Bitmap empty = new Bitmap(160, 220);
            using (Graphics g = Graphics.FromImage(empty))
            {
                g.Clear(Color.Gainsboro);
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("Chưa có ảnh", SystemFonts.DefaultFont, Brushes.Black, new RectangleF(0, 0, 160, 220), sf);
            }
            pic.Image = empty;
        }

        private void AddMovie()
        {
            string title = txtTitle.Text.Trim();
            string genre = txtGenre.Text.Trim();
            if (title == "" || genre == "")
            {
                Info("Vui lòng nhập tên phim và thể loại.");
                return;
            }
            int duration;
            if (!int.TryParse(txtDuration.Text.Trim(), out duration) || duration <= 0)
            {
                Info("Thời lượng phải là số nguyên dương.");
                return;
            }
            try
            {
                if (!manager.AddMovie(new Movie(title, genre, duration, chosenPoster)))
                {
                    Info("Phim này đã có trong danh sách.");
                    return;
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
                return;
            }
            txtTitle.Clear();
            txtGenre.Clear();
            txtDuration.Clear();
            chosenPoster = "";
            lblPoster.Text = "(chưa chọn ảnh)";
            selectedMovie = -1;
            RefreshAll();
        }

        private void DeleteMovie()
        {
            int row = selectedMovie;
            if (row < 0 || row >= manager.Movies.Count)
            {
                Info("Vui lòng bấm chọn một phim (khung phim) cần xóa.");
                return;
            }
            Movie m = manager.Movies[row];
            int n = manager.CountShowtimes(m);
            string msg = "Xóa phim \"" + m.Title + "\"?";
            if (n > 0) msg += "\nPhim này có " + n + " suất chiếu, các suất chiếu đó cũng sẽ bị xóa.";
            if (MessageBox.Show(msg, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                manager.RemoveMovie(row);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
                return;
            }
            selectedMovie = -1;
            RefreshAll();
        }

        // =============== TAB 2: QUẢN LÝ SUẤT CHIẾU ===============
        private TabPage BuildShowtimeTab()
        {
            TabPage page = new TabPage("Quản lý suất chiếu");

            FlowLayoutPanel top = MakeBar(DockStyle.Top);

            top.Controls.Add(MakeLabel("Phim:"));
            cbMovie.DropDownStyle = ComboBoxStyle.DropDownList;
            top.Controls.Add(Field(cbMovie, 200));
            top.Controls.Add(MakeLabel("Phòng:"));
            cbRoom.DropDownStyle = ComboBoxStyle.DropDownList;
            cbRoom.Items.AddRange(new object[] { "Phòng 1", "Phòng 2", "Phòng 3" });
            cbRoom.SelectedIndex = 0;
            top.Controls.Add(Field(cbRoom, 90));
            top.Controls.Add(MakeLabel("Ngày (dd/MM/yyyy):"));
            top.Controls.Add(Field(txtDate, 90));
            top.Controls.Add(MakeLabel("Giờ (HH:mm):"));
            top.Controls.Add(Field(txtTime, 60));
            top.Controls.Add(MakeButton("Tạo suất chiếu", (s, e) => AddShowtime()));

            gridShow.Dock = DockStyle.Fill;
            gridShow.ReadOnly = true;
            gridShow.AllowUserToAddRows = false;
            gridShow.AllowUserToDeleteRows = false;
            gridShow.RowHeadersVisible = false;
            gridShow.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridShow.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridShow.Columns.Add("stt", "STT");
            gridShow.Columns.Add("phim", "Phim");
            gridShow.Columns.Add("phong", "Phòng");
            gridShow.Columns.Add("ngay", "Ngày chiếu");
            gridShow.Columns.Add("gio", "Giờ chiếu");
            gridShow.Columns.Add("trong", "Ghế trống");
            gridShow.Columns.Add("dat", "Ghế đã đặt");
            gridShow.Columns[0].FillWeight = 30;

            page.Controls.Add(gridShow);
            page.Controls.Add(top);
            return page;
        }

        private void AddShowtime()
        {
            int i = cbMovie.SelectedIndex;
            if (i < 0)
            {
                Info("Chưa có phim nào. Hãy thêm phim trước.");
                return;
            }
            try
            {
                Showtime st = manager.AddShowtime(manager.Movies[i], (string)cbRoom.SelectedItem, txtDate.Text, txtTime.Text);
                Info("Đã tạo suất chiếu: " + st);
                txtDate.Clear();
                txtTime.Clear();
                RefreshAll();
            }
            catch (ArgumentException ex)
            {
                Info(ex.Message);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        // =============== TAB 3: ĐẶT VÉ ===============
        private TabPage BuildBookingTab()
        {
            TabPage page = new TabPage("Đặt vé");

            FlowLayoutPanel top = MakeBar(DockStyle.Top);
            top.Controls.Add(MakeLabel("Chọn suất chiếu:"));
            cbShowBook.DropDownStyle = ComboBoxStyle.DropDownList;
            cbShowBook.SelectedIndexChanged += (s, e) => { if (!loading) BuildSeatGrid(); };
            top.Controls.Add(Field(cbShowBook, 400));

            FlowLayoutPanel bottom = MakeBar(DockStyle.Bottom);
            bottom.Controls.Add(MakeLabel("Tên khách hàng:"));
            bottom.Controls.Add(Field(txtCustomer, 220));
            bottom.SetFlowBreak(txtCustomer, true);
            lblSelected.AutoSize = true;
            lblSelected.MaximumSize = new Size(880, 0);
            lblSelected.Margin = new Padding(6, 6, 6, 6);
            bottom.Controls.Add(lblSelected);
            bottom.SetFlowBreak(lblSelected, true);
            lblTotal.AutoSize = true;
            lblTotal.Margin = new Padding(6, 9, 20, 6);
            bottom.Controls.Add(lblTotal);
            bottom.Controls.Add(MakeButton("Đặt vé", (s, e) => BookTickets()));

            Label screen = new Label();
            screen.Text = "MÀN HÌNH";
            screen.TextAlign = ContentAlignment.MiddleCenter;
            screen.BackColor = Color.LightGray;
            screen.Dock = DockStyle.Top;
            screen.AutoSize = false;
            screen.Height = 32;

            Label legend = new Label();
            legend.Text = "Chú thích:  trắng = ghế thường (70.000đ)   |   vàng = ghế VIP (100.000đ)   |   đỏ = đã đặt   |   xanh = đang chọn";
            legend.Dock = DockStyle.Bottom;
            legend.AutoSize = false;
            legend.Height = 45;

            pnlSeats.Dock = DockStyle.Fill;

            page.Controls.Add(pnlSeats);
            page.Controls.Add(legend);
            page.Controls.Add(screen);
            page.Controls.Add(bottom);
            page.Controls.Add(top);
            return page;
        }

        private Showtime GetSelectedShowtime(ComboBox cb)
        {
            int i = cb.SelectedIndex;
            if (i < 0 || i >= manager.Showtimes.Count) return null;
            return manager.Showtimes[i];
        }

        /// <summary>Vẽ sơ đồ ghế của suất chiếu đang chọn (ghế đã đặt tô đỏ).</summary>
        private void BuildSeatGrid()
        {
            pnlSeats.Controls.Clear();
            selectedSeats.Clear();
            Showtime st = GetSelectedShowtime(cbShowBook);
            if (st != null)
            {
                float k = DeviceDpi / 96f;   // hệ số phóng theo DPI màn hình
                int w = (int)(64 * k), h = (int)(42 * k), gap = (int)(6 * k);
                int startX = (int)(20 * k), startY = (int)(15 * k);
                for (int i = 0; i < Showtime.ROWS; i++)
                {
                    for (int j = 0; j < Showtime.COLS; j++)
                    {
                        Seat seat = st.GetSeat(i, j);
                        Button btn = new Button();
                        btn.Text = seat.Name;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.SetBounds(startX + j * (w + gap), startY + i * (h + gap), w, h);
                        btn.Click += (s, e) => ClickSeat(seat, (Button)s);
                        PaintSeat(btn, seat);
                        pnlSeats.Controls.Add(btn);
                    }
                }
            }
            UpdateTotal();
        }

        private void PaintSeat(Button btn, Seat seat)
        {
            if (seat.Booked)
            {
                btn.BackColor = Color.FromArgb(230, 60, 60);
                btn.ForeColor = Color.White;
            }
            else if (selectedSeats.Contains(seat))
            {
                btn.BackColor = Color.FromArgb(80, 200, 80);
                btn.ForeColor = Color.Black;
            }
            else if (seat is VipSeat)
            {
                btn.BackColor = Color.FromArgb(255, 240, 150);
                btn.ForeColor = Color.Black;
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Color.Black;
            }
        }

        private void ClickSeat(Seat seat, Button btn)
        {
            if (seat.Booked)
            {
                Info("Ghế " + seat.Name + " đã được đặt, vui lòng chọn ghế khác.");
                return;
            }
            if (selectedSeats.Contains(seat)) selectedSeats.Remove(seat);
            else selectedSeats.Add(seat);
            PaintSeat(btn, seat);
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            string names = "";
            int total = 0;
            foreach (Seat s in selectedSeats)
            {
                if (names != "") names += ", ";
                names += s.Name;
                total += s.Price;
            }
            lblSelected.Text = "Ghế đã chọn: " + (names == "" ? "(chưa chọn)" : names);
            lblTotal.Text = "Tổng tiền: " + Booking.Money(total) + " đ";
        }

        private void BookTickets()
        {
            Showtime st = GetSelectedShowtime(cbShowBook);
            if (st == null)
            {
                Info("Chưa có suất chiếu nào để đặt vé.");
                return;
            }
            if (selectedSeats.Count == 0)
            {
                Info("Vui lòng chọn ít nhất 1 ghế.");
                return;
            }
            string name = txtCustomer.Text.Trim();
            if (name == "")
            {
                Info("Vui lòng nhập tên khách hàng.");
                return;
            }
            Booking booking = new Booking(name, st);
            foreach (Seat s in selectedSeats) booking.AddSeat(s);
            if (!booking.Confirm())
            {
                Info("Có ghế vừa được đặt, vui lòng chọn lại.");
                BuildSeatGrid();
                return;
            }
            bool saved;
            try
            {
                saved = manager.SaveBooking(booking);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
                manager.ReloadSeats(st);
                BuildSeatGrid();
                return;
            }
            if (!saved)
            {
                Info("Có ghế vừa được đặt, vui lòng chọn lại.");
                BuildSeatGrid();
                return;
            }

            // In vé ra màn hình
            ShowTicket(booking.PrintTicket());

            txtCustomer.Clear();
            RefreshAll();
        }

        private void ShowTicket(string text)
        {
            Form f = new Form();
            f.Text = "Vé xem phim";
            f.StartPosition = FormStartPosition.CenterParent;
            f.AutoScaleDimensions = new SizeF(96F, 96F);
            f.AutoScaleMode = AutoScaleMode.Dpi;
            f.ClientSize = new Size(460, 340);
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.Dock = DockStyle.Fill;
            box.Font = new Font(FontFamily.GenericMonospace, 10);
            box.ScrollBars = ScrollBars.Vertical;
            box.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            f.Controls.Add(box);
            f.ShowDialog(this);
            f.Dispose();
        }

        // =============== TAB 4: XEM THÔNG TIN ===============
        private TabPage BuildInfoTab()
        {
            TabPage page = new TabPage("Xem thông tin suất chiếu");

            FlowLayoutPanel top = MakeBar(DockStyle.Top);
            top.Controls.Add(MakeLabel("Chọn suất chiếu:"));
            cbShowInfo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbShowInfo.SelectedIndexChanged += (s, e) => { if (!loading) ShowInfo(); };
            top.Controls.Add(Field(cbShowInfo, 400));

            txtInfo.Multiline = true;
            txtInfo.ReadOnly = true;
            txtInfo.Dock = DockStyle.Fill;
            txtInfo.Font = new Font(FontFamily.GenericMonospace, 11);
            txtInfo.ScrollBars = ScrollBars.Vertical;

            page.Controls.Add(txtInfo);
            page.Controls.Add(top);
            return page;
        }

        private void ShowInfo()
        {
            Showtime st = GetSelectedShowtime(cbShowInfo);
            if (st == null)
            {
                txtInfo.Text = "Chưa có suất chiếu nào.";
                return;
            }
            Movie m = st.Movie;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Phim        : " + m.Title);
            sb.AppendLine("Thể loại    : " + m.Genre);
            sb.AppendLine("Thời lượng  : " + m.Duration + " phút");
            sb.AppendLine("Phòng chiếu : " + st.Room);
            sb.AppendLine("Ngày chiếu  : " + st.Date);
            sb.AppendLine("Giờ chiếu   : " + st.Time);
            sb.AppendLine();
            sb.AppendLine("Tổng số ghế : " + (Showtime.ROWS * Showtime.COLS));
            sb.AppendLine("Ghế trống   : " + st.CountFree());
            string booked = st.GetBookedSeats();
            sb.AppendLine("Ghế đã đặt  : " + st.CountBooked() + (booked == "" ? "" : " (" + booked + ")"));
            sb.AppendLine();
            sb.AppendLine("Sơ đồ ghế ([ ] = trống, [X] = đã đặt):");
            for (int i = 0; i < Showtime.ROWS; i++)
            {
                sb.Append((char)('A' + i) + "  ");
                for (int j = 0; j < Showtime.COLS; j++)
                {
                    sb.Append(st.GetSeat(i, j).Booked ? "[X] " : "[ ] ");
                }
                sb.AppendLine();
            }
            txtInfo.Text = sb.ToString();
        }

        // =============== LÀM MỚI DỮ LIỆU ===============
        private void RefreshAll()
        {
            loading = true;

            BuildMovieCards();

            int old = cbMovie.SelectedIndex;
            cbMovie.Items.Clear();
            foreach (Movie m in manager.Movies) cbMovie.Items.Add(m.Title);
            if (old >= 0 && old < cbMovie.Items.Count) cbMovie.SelectedIndex = old;
            else if (cbMovie.Items.Count > 0) cbMovie.SelectedIndex = 0;

            gridShow.Rows.Clear();
            int n = 1;
            foreach (Showtime s in manager.Showtimes)
            {
                gridShow.Rows.Add(n++, s.Movie.Title, s.Room, s.Date, s.Time, s.CountFree(), s.CountBooked());
            }

            FillShowCombo(cbShowBook);
            FillShowCombo(cbShowInfo);

            loading = false;
            BuildSeatGrid();
            ShowInfo();
        }

        private void FillShowCombo(ComboBox cb)
        {
            int old = cb.SelectedIndex;
            cb.Items.Clear();
            foreach (Showtime s in manager.Showtimes) cb.Items.Add(s.ToString());
            if (old >= 0 && old < cb.Items.Count) cb.SelectedIndex = old;
            else if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }
    }
}
