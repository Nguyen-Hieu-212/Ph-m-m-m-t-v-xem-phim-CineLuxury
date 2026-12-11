using System;
using System.Drawing;
using System.Windows.Forms;

namespace CineLuxe.UI
{
    /// <summary>Hộp thoại nhỏ dùng chung (nhập chữ, chọn trong danh sách, hộp OK/Hủy chứa nội dung tùy ý).</summary>
    public static class Dialogs
    {
        private static Form NewForm(string title)
        {
            Form f = new Form();
            f.Text = title; f.StartPosition = FormStartPosition.CenterParent;
            f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
            f.ShowInTaskbar = false; f.AutoScaleMode = AutoScaleMode.None; f.BackColor = Color.White;
            f.Font = Theme.Fnt(FontStyle.Regular, 14);
            f.KeyPreview = true;
            f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { f.DialogResult = DialogResult.Cancel; f.Close(); } };
            return f;
        }

        /// <summary>Đặt root vào form với chiều rộng cố định và chỉnh kích thước form khớp nội dung.</summary>
        private static void Place(Form f, Stack root, int width)
        {
            root.Dock = DockStyle.None; root.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            root.MinimumSize = new Size(width, 0); root.MaximumSize = new Size(width, 0);
            root.Location = new Point(18, 18);
            f.Controls.Add(root);
            Size ps = root.GetPreferredSize(new Size(width, 0));
            f.ClientSize = new Size(width + 36, Math.Max(ps.Height, 40) + 36);
            // sau khi bố cục xong, chỉnh lại theo kích thước thật của nội dung
            f.Shown += (s, e) => { f.ClientSize = new Size(width + 36, root.Height + 36); };
        }

        /// <summary>Hiện hộp thoại chứa content với nút OK / Hủy. Trả về true nếu bấm OK.</summary>
        public static bool OkCancel(IWin32Window owner, string title, Control content, string okText)
        {
            using (Form f = NewForm(title))
            {
                int w = Math.Max(360, content.GetPreferredSize(Size.Empty).Width);
                Stack st = new Stack();
                content.Margin = Padding.Empty;
                st.Add(content);
                RoundButton ok = Theme.Primary(okText), cancel = Theme.Outline("Hủy");
                ok.Click += (s, e) => { f.DialogResult = DialogResult.OK; f.Close(); };
                cancel.Click += (s, e) => { f.DialogResult = DialogResult.Cancel; f.Close(); };
                st.Add(Lay.Border(null, null, Lay.Row(8, ok, cancel)), 16);
                Place(f, st, w);
                return f.ShowDialog(owner) == DialogResult.OK;
            }
        }

        /// <summary>Hộp thoại chỉ có nút Đóng, chứa nội dung tùy ý.</summary>
        public static void Message(IWin32Window owner, string title, Control content)
        {
            using (Form f = NewForm(title))
            {
                int w = Math.Max(360, content.GetPreferredSize(Size.Empty).Width);
                Stack st = new Stack();
                content.Margin = Padding.Empty;
                st.Add(content);
                RoundButton close = Theme.Primary("Đóng");
                close.Click += (s, e) => f.Close();
                st.Add(Lay.Border(null, null, close), 16);
                Place(f, st, w);
                f.ShowDialog(owner);
            }
        }

        /// <summary>Hỏi một đoạn chữ. Trả về null nếu bấm Hủy.</summary>
        public static string Prompt(IWin32Window owner, string title, string message, string initial)
        {
            Stack st = new Stack();
            st.MinimumSize = new Size(400, 0);
            st.Add(Theme.Lbl(message, FontStyle.Regular, 14, Theme.TEXT, 400));
            Input box = Theme.Field();
            box.Text = initial ?? "";
            st.Add(box, 8);
            if (!OkCancel(owner, title, st, "OK")) return null;
            return box.Text;
        }

        /// <summary>Chọn một mục trong danh sách. Trả về null nếu bấm Hủy.</summary>
        public static string Choose(IWin32Window owner, string title, string message, string[] options)
        {
            Stack st = new Stack();
            st.MinimumSize = new Size(360, 0);
            st.Add(Theme.Lbl(message, FontStyle.Regular, 14, Theme.TEXT, 360));
            ComboBox cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList; cb.Font = Theme.Fnt(FontStyle.Regular, 14);
            cb.Items.AddRange(options); cb.SelectedIndex = 0;
            st.Add(cb, 8);
            if (!OkCancel(owner, title, st, "OK")) return null;
            return (string)cb.SelectedItem;
        }
    }
}
