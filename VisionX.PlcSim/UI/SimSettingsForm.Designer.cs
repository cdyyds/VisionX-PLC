using System.Drawing;
using System.Windows.Forms;

namespace VisionX.PlcSim.UI
{
    partial class SimSettingsForm
    {
        // ---------------- 控件字段（设计器维护） ----------------
        private NumericUpDown _numPort;
        private NumericUpDown _numTick;
        private NumericUpDown _numHostTimeout;
        private NumericUpDown _numAutoInterval;
        private Button _btnOk;
        private Button _btnCancel;

        /// <summary>初始化全部界面元素（窗体设计器维护区，勿手工修改结构）。</summary>
        private void InitializeComponent()
        {
            Text = "高级设置";
            Font = new Font("微软雅黑", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 248);
            BackColor = PlcSimTheme.CardBack;

            Label lblPort = new Label();
            lblPort.Text = "FINS/TCP 端口";
            lblPort.AutoSize = true;
            lblPort.Location = new Point(16, 21);
            lblPort.ForeColor = Color.FromArgb(0x2B, 0x34, 0x40);
            lblPort.Font = new Font("微软雅黑", 9F);
            Controls.Add(lblPort);

            _numPort = new NumericUpDown();
            _numPort.Minimum = 1024;
            _numPort.Maximum = 65535;
            _numPort.Width = 100;
            _numPort.Location = new Point(150, 18);
            Controls.Add(_numPort);

            Label lblTick = new Label();
            lblTick.Text = "引擎周期 (ms)";
            lblTick.AutoSize = true;
            lblTick.Location = new Point(16, 59);
            lblTick.ForeColor = Color.FromArgb(0x2B, 0x34, 0x40);
            lblTick.Font = new Font("微软雅黑", 9F);
            Controls.Add(lblTick);

            _numTick = new NumericUpDown();
            _numTick.Minimum = 10;
            _numTick.Maximum = 200;
            _numTick.Width = 100;
            _numTick.Location = new Point(150, 56);
            Controls.Add(_numTick);

            Label lblHostTimeout = new Label();
            lblHostTimeout.Text = "上位机心跳超时 (ms)";
            lblHostTimeout.AutoSize = true;
            lblHostTimeout.Location = new Point(16, 97);
            lblHostTimeout.ForeColor = Color.FromArgb(0x2B, 0x34, 0x40);
            lblHostTimeout.Font = new Font("微软雅黑", 9F);
            Controls.Add(lblHostTimeout);

            _numHostTimeout = new NumericUpDown();
            _numHostTimeout.Minimum = 500;
            _numHostTimeout.Maximum = 10000;
            _numHostTimeout.Width = 100;
            _numHostTimeout.Location = new Point(150, 94);
            Controls.Add(_numHostTimeout);

            Label lblAutoInterval = new Label();
            lblAutoInterval.Text = "自动触发间隔 (ms)";
            lblAutoInterval.AutoSize = true;
            lblAutoInterval.Location = new Point(16, 135);
            lblAutoInterval.ForeColor = Color.FromArgb(0x2B, 0x34, 0x40);
            lblAutoInterval.Font = new Font("微软雅黑", 9F);
            Controls.Add(lblAutoInterval);

            _numAutoInterval = new NumericUpDown();
            _numAutoInterval.Minimum = 200;
            _numAutoInterval.Maximum = 60000;
            _numAutoInterval.Width = 100;
            _numAutoInterval.Location = new Point(150, 132);
            Controls.Add(_numAutoInterval);

            Label lblNote = new Label();
            lblNote.Text = "端口与引擎周期在下次启动服务器后生效";
            lblNote.AutoSize = true;
            lblNote.Location = new Point(16, 172);
            lblNote.ForeColor = Color.FromArgb(0x7A, 0x86, 0x94);
            lblNote.Font = new Font("微软雅黑", 8.25F);
            Controls.Add(lblNote);

            _btnOk = new Button();
            _btnOk.Text = "保存";
            _btnOk.Width = 88;
            _btnOk.Location = new Point(150, 198);
            PlcSimTheme.StylePrimaryButton(_btnOk);
            _btnOk.Click += OnOkClick;
            Controls.Add(_btnOk);

            _btnCancel = new Button();
            _btnCancel.Text = "取消";
            _btnCancel.Width = 88;
            _btnCancel.Location = new Point(250, 198);
            PlcSimTheme.StyleButton(_btnCancel);
            _btnCancel.Click += OnCancelClick;
            Controls.Add(_btnCancel);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
        }
    }
}
