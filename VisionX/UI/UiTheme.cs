using System.Drawing;
using System.Windows.Forms;

namespace VisionX.UI
{
    /// <summary>
    /// 界面主题：简约工业清爽风格（浅色系）。
    /// </summary>
    internal static class UiTheme
    {
        public static readonly Color Background = Color.FromArgb(0xF3, 0xF5, 0xF7);
        public static readonly Color CardBack = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(0xD9, 0xDE, 0xE4);
        public static readonly Color HeaderBack = Color.FromArgb(0xEA, 0xEE, 0xF2);
        public static readonly Color PrimaryText = Color.FromArgb(0x2B, 0x34, 0x40);
        public static readonly Color SecondaryText = Color.FromArgb(0x7A, 0x86, 0x94);
        public static readonly Color Accent = Color.FromArgb(0x1F, 0x6F, 0xB2);
        public static readonly Color AccentDark = Color.FromArgb(0x18, 0x59, 0x91);
        public static readonly Color OkGreen = Color.FromArgb(0x27, 0x99, 0x4B);
        public static readonly Color NgRed = Color.FromArgb(0xD1, 0x40, 0x40);
        public static readonly Color WarnOrange = Color.FromArgb(0xE0, 0x91, 0x12);
        public static readonly Color OffGray = Color.FromArgb(0xC3, 0xC9, 0xD0);
        public static readonly Color GridAltRow = Color.FromArgb(0xF7, 0xF9, 0xFB);

        /// <summary>标准按钮（主操作：启动）。</summary>
        public static void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = AccentDark;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Accent;
            button.ForeColor = Color.White;
            button.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Height = 32;
        }

        /// <summary>标准按钮（普通操作）。</summary>
        public static void StyleButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = CardBorder;
            button.FlatAppearance.BorderSize = 1;
            button.BackColor = Color.White;
            button.ForeColor = PrimaryText;
            button.Font = new Font("微软雅黑", 9F);
            button.Cursor = Cursors.Hand;
            button.Height = 32;
        }

        /// <summary>危险操作按钮（清空数据等）。</summary>
        public static void StyleDangerButton(Button button)
        {
            StyleButton(button);
            button.FlatAppearance.BorderColor = NgRed;
            button.ForeColor = NgRed;
        }

        public static void StyleDataGrid(DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = CardBorder;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBack;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = PrimaryText;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderBack;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            grid.RowHeadersVisible = false;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = PrimaryText;
            grid.DefaultCellStyle.Font = new Font("微软雅黑", 9F);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0xDD, 0xE8, 0xF4);
            grid.DefaultCellStyle.SelectionForeColor = PrimaryText;
            grid.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            grid.AlternatingRowsDefaultCellStyle.BackColor = GridAltRow;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        public static void StyleGroup(GroupBox group)
        {
            group.BackColor = CardBack;
            group.ForeColor = PrimaryText;
            group.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            group.Padding = new Padding(8, 4, 8, 8);
        }

        public static Label MakeLabel(string text, int x, int y, bool secondary)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            label.ForeColor = secondary ? SecondaryText : PrimaryText;
            label.Font = new Font("微软雅黑", secondary ? 8.25F : 9F);
            return label;
        }
    }
}
