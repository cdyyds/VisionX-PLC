using System;
using System.Drawing;
using System.Windows.Forms;

namespace VisionX.UI.Controls
{
    /// <summary>
    /// 矩形 LED 指示灯控件（圆角矩形）。
    /// </summary>
    public sealed class LedIndicator : Control
    {
        private const int CornerRadius = 3;
        private bool _isOn;
        private Color _onColor = UiTheme.OkGreen;
        private Color _offColor = UiTheme.OffGray;

        public LedIndicator()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(18, 12);
        }

        public bool IsOn
        {
            get { return _isOn; }
            set
            {
                if (_isOn != value)
                {
                    _isOn = value;
                    Invalidate();
                }
            }
        }

        public Color OnColor
        {
            get { return _onColor; }
            set
            {
                _onColor = value;
                Invalidate();
            }
        }

        public Color OffColor
        {
            get { return _offColor; }
            set
            {
                _offColor = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color core = _isOn ? _onColor : _offColor;

            using (System.Drawing.Drawing2D.GraphicsPath path = CreateRoundedPath(rect, CornerRadius))
            {
                using (SolidBrush coreBrush = new SolidBrush(core))
                {
                    g.FillPath(coreBrush, path);
                }
                if (_isOn)
                {
                    // 顶部高光条
                    Rectangle glowRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, Math.Max(1, rect.Height / 2));
                    using (System.Drawing.Drawing2D.GraphicsPath glowPath = CreateRoundedPath(glowRect, 2))
                    using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(90, Color.White)))
                    {
                        g.FillPath(glowBrush, glowPath);
                    }
                }
                using (Pen rimPen = new Pen(Color.FromArgb(0x8C, 0x94, 0x9C)))
                {
                    g.DrawPath(rimPen, path);
                }
            }

            base.OnPaint(e);
        }

        private static System.Drawing.Drawing2D.GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            int d = radius * 2;
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
