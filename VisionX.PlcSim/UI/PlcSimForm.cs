using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using VisionX.PlcSim.Sim;

namespace VisionX.PlcSim.UI
{
    /// <summary>
    /// PLC 虚拟服务器主界面：HSL FINS/TCP 服务器控制 + 信号监控 + 行为控制。
    /// 信号分组：输入（PLC→上位机）/ 状态与输出（上位机→PLC）。
    /// 界面布局见 PlcSimForm.Designer.cs。
    /// </summary>
    public sealed partial class PlcSimForm : Form
    {
        private readonly OmronPlcSimulator _sim = new OmronPlcSimulator();
        private readonly Timer _uiTimer = new Timer();
        private int _logLineCount;

        public PlcSimForm()
        {
            InitializeComponent();
            RepositionTopButtons();

            _uiTimer.Interval = 100;
            _uiTimer.Tick += UiTimerTick;
            _uiTimer.Start();

            _sim.Log += OnSimLog;

            RefreshState();
            AppendLog("就绪。点击“启动服务器”开始监听 FINS/TCP 端口。");
        }

        /// <summary>根据窗体实际宽度重新定位顶栏右侧两个按钮（设计器不支持 ClientSize 表达式）。</summary>
        private void RepositionTopButtons()
        {
            int w = ClientSize.Width;
            _btnSettings.Location = new Point(w - 12 - 92 - 110 - 10, 13);
            _btnStartStop.Location = new Point(w - 12 - 110, 13);
        }

        // ---------------------------------------------------------------
        // 事件处理
        // ---------------------------------------------------------------

        private void OnStartStopClick(object sender, EventArgs e)
        {
            if (_sim.IsRunning)
            {
                _sim.Stop();
            }
            else
            {
                try
                {
                    _sim.Start();
                }
                catch (Exception ex)
                {
                    AppendLog("启动失败：" + ex.Message);
                }
            }
            RefreshState();
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            SimSettingsForm form = new SimSettingsForm(_sim);
            form.ShowDialog(this);
            RefreshState();
        }

        private void OnTriggerClick(object sender, EventArgs e)
        {
            _sim.RequestTrigger();
        }

        private void OnAutoCycleChanged(object sender, EventArgs e)
        {
            _sim.AutoCycle = _chkAuto.Checked;
            _sim.AutoCycleIntervalMs = (int)(_numInterval.Value * 1000M);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            _sim.Stop();
        }

        private void UiTimerTick(object sender, EventArgs e)
        {
            RefreshState();
        }

        // ---------------------------------------------------------------
        // 状态刷新
        // ---------------------------------------------------------------

        private void RefreshState()
        {
            SimSnapshot snapshot = _sim.GetSnapshot();

            _ledServer.IsOn = snapshot.ServerRunning;
            _lblServerState.Text = snapshot.ServerRunning ? "服务器运行中" : "服务器已停止";
            _lblEndpoint.Text = "FINS/TCP 0.0.0.0:" + _sim.Port;
            _lblClients.Text = "客户端：" + snapshot.ClientCount;
            _btnStartStop.Text = snapshot.ServerRunning ? "停止服务器" : "启动服务器";
            _btnTrigger.Enabled = snapshot.ServerRunning;

            _ledTrigger.IsOn = snapshot.Trigger;
            _ledHostOnline.IsOn = snapshot.HostOnline;
            _ledHostHeartbeat.IsOn = snapshot.HostHeartbeatBit;
            _ledHostCaptureDone.IsOn = snapshot.HostCaptureDone;
            _ledHostOk.IsOn = snapshot.HostOk;
            _ledHostNg.IsOn = snapshot.HostNg;
            _ledHostEmpty.IsOn = snapshot.HostEmpty;
            _ledHeartMonitor.OnColor = snapshot.HostHeartbeatAlive ? PlcSimTheme.OkGreen : PlcSimTheme.NgRed;

            _lblPhotoIndex.Text = snapshot.PhotoIndex.ToString();
            _lblPartNumber.Text = snapshot.PartNumber.ToString();
            _lblSerialNumber.Text = snapshot.SerialNumber;
            _lblHostPartNumber.Text = snapshot.HostPartNumber.ToString();

            if (snapshot.CompletedCount > 0)
            {
                _lblLastResult.Text = (snapshot.LastOk ? "OK" : "NG")
                    + (snapshot.LastEmpty ? "，空料" : "")
                    + "，上位机料号 " + snapshot.LastHostPartNumber;
                _lblLastResult.ForeColor = snapshot.LastOk ? PlcSimTheme.OkGreen : PlcSimTheme.NgRed;
            }
            else
            {
                _lblLastResult.Text = "—";
                _lblLastResult.ForeColor = PlcSimTheme.PrimaryText;
            }

            _lblStatTrigger.Text = "触发 " + snapshot.TriggerCount;
            _lblStatCompleted.Text = "完成 " + snapshot.CompletedCount;
            _lblStatOk.Text = "OK " + snapshot.OkCount;
            _lblStatNg.Text = "NG " + snapshot.NgCount;
        }

        // ---------------------------------------------------------------
        // 日志
        // ---------------------------------------------------------------

        private void OnSimLog(string message)
        {
            if (IsHandleCreated)
            {
                try
                {
                    BeginInvoke((MethodInvoker)delegate { AppendLog(message); });
                }
                catch
                {
                }
            }
        }

        private void AppendLog(string message)
        {
            string line = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + Environment.NewLine;
            _txtLog.AppendText(line);
            _logLineCount++;
            if (_logLineCount > 600)
            {
                string[] lines = _txtLog.Lines;
                if (lines.Length > 500)
                {
                    StringBuilder builder = new StringBuilder();
                    for (int i = lines.Length - 400; i < lines.Length; i++)
                    {
                        builder.AppendLine(lines[i]);
                    }
                    _txtLog.Text = builder.ToString();
                    _logLineCount = 400;
                }
            }
            _txtLog.SelectionStart = _txtLog.Text.Length;
            _txtLog.ScrollToCaret();
        }
    }
}
