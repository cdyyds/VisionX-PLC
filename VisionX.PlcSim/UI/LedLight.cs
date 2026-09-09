using System;
using System.Drawing;
using System.Windows.Forms;

namespace VisionX.PlcSim.UI
{
    /// <summary>
    /// 圆形 LED 指示灯控件（与 VisionX 主程序同款式）。
    /// </summary>
    public sealed class LedLight : Control
    {
        private bool _isOn;
        private Color _onColor = PlcSimTheme.OkGreen;
        private Color _offColor = PlcSimTheme.OffGray;

        public LedLight()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(14, 14);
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

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Color core = _isOn ? _onColor : _offColor;

            using (SolidBrush rimBrush = new SolidBrush(Color.FromArgb(0x8C, 0x94, 0x9C)))
            {
                g.FillEllipse(rimBrush, rect);
            }

            Rectangle inner = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
            using (SolidBrush coreBrush = new SolidBrush(core))
            {
                g.FillEllipse(coreBrush, inner);
            }

            if (_isOn)
            {
                Rectangle glow = new Rectangle(inner.X + 2, inner.Y + 2, Math.Max(1, inner.Width / 3), Math.Max(1, inner.Height / 3));
                using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(140, Color.White)))
                {
                    g.FillEllipse(glowBrush, glow);
                }
            }

            base.OnPaint(e);
        }
    }
}
