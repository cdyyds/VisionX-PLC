using System;
using System.Drawing;
using System.Windows.Forms;
using VisionX.Core;
using VisionX.UI;

namespace VisionX.UI.Controls
{
    /// <summary>
    /// 通道状态卡片：按信号类型分组显示。
    ///   状态：连接 / 联机 / 心跳（心跳与联机由上位机写入，PLC 监视）
    ///   输入：PLC → 上位机（触发 + 拍照序号/料号/SN）
    ///   输出：上位机 → PLC（拍照完成 / OK / NG / 空料 + 上位机料号）
    /// </summary>
    public sealed class ChannelStatusCard : Panel
    {
        private const int ItemStep = 74;                     // 每个信号项的横向步进

        private readonly Label _lblTitle;
        private readonly Label _lblProtocol;

        // 状态组
        private readonly LedIndicator _ledConnect;
        private readonly LedIndicator _ledOnline;
        private readonly LedIndicator _ledHeartbeat;

        // 输入组（PLC → 上位机）
        private readonly LedIndicator _ledTrigger;
        private readonly Label _lblInputValues;

        // 输出组（上位机 → PLC）
        private readonly LedIndicator _ledCaptureDone;
        private readonly LedIndicator _ledDetectionDone;
        private readonly LedIndicator _ledOk;
        private readonly LedIndicator _ledNg;
        private readonly LedIndicator _ledEmpty;
        private readonly Label _lblOutputPartNumber;

        private readonly Label _lblState;
        private readonly Label _lblResult;
        private readonly Label _lblInferenceTime;
        private readonly Label _lblStats;
        private readonly Button _btnTrigger;

        /// <summary>手动触发按钮点击（仿真模式）。</summary>
        public event EventHandler ManualTriggerRequested;

        public ChannelStatusCard()
        {
            BackColor = UiTheme.CardBack;
            BorderStyle = BorderStyle.FixedSingle;
            Size = new Size(578, 208);

            _lblTitle = new Label();
            _lblTitle.Text = "通道";
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(14, 10);
            _lblTitle.Font = new Font("微软雅黑", 11F, FontStyle.Bold);
            _lblTitle.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblTitle);

            _lblProtocol = new Label();
            _lblProtocol.Text = "";
            _lblProtocol.AutoSize = true;
            _lblProtocol.Location = new Point(400, 13);
            _lblProtocol.Font = new Font("微软雅黑", 8.25F);
            _lblProtocol.ForeColor = UiTheme.SecondaryText;
            Controls.Add(_lblProtocol);

            // ---------------- 状态信号行（y=42）：连接 / 联机 / 心跳 ----------------
            Label lblRowStatus = new Label();
            lblRowStatus.Text = "状态";
            lblRowStatus.AutoSize = true;
            lblRowStatus.Location = new Point(14, 42);
            lblRowStatus.Font = new Font("微软雅黑", 8.25F);
            lblRowStatus.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblRowStatus);

            _ledConnect = CreateSignal("连接", 130, 42);
            _ledOnline = CreateSignal("联机", 130 + ItemStep, 42);
            _ledHeartbeat = CreateSignal("心跳", 130 + ItemStep * 2, 42);

            Label lblStatusNote = new Label();
            lblStatusNote.Text = "（联机/心跳由上位机写入，PLC 监视）";
            lblStatusNote.AutoSize = true;
            lblStatusNote.Location = new Point(360, 42);
            lblStatusNote.Font = new Font("微软雅黑", 8.25F);
            lblStatusNote.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblStatusNote);

            // ---------------- 输入行（y=78）：PLC → 上位机 ----------------
            Label lblRowIn = new Label();
            lblRowIn.Text = "输入";
            lblRowIn.AutoSize = true;
            lblRowIn.Location = new Point(14, 78);
            lblRowIn.Font = new Font("微软雅黑", 8.25F);
            lblRowIn.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblRowIn);

            _ledTrigger = CreateSignal("触发", 130, 78);

            _lblInputValues = new Label();
            _lblInputValues.Text = "拍照序号 0    料号 0    SN 0";
            _lblInputValues.AutoSize = true;
            _lblInputValues.Location = new Point(130 + ItemStep, 79);
            _lblInputValues.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            _lblInputValues.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblInputValues);

            // ---------------- 输出行（y=114）：上位机 → PLC ----------------
            Label lblRowOut = new Label();
            lblRowOut.Text = "输出";
            lblRowOut.AutoSize = true;
            lblRowOut.Location = new Point(14, 114);
            lblRowOut.Font = new Font("微软雅黑", 8.25F);
            lblRowOut.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblRowOut);

            _ledCaptureDone = CreateSignal("拍照完成", 130, 114);
            _ledDetectionDone = CreateSignal("检测完成", 130 + ItemStep, 114);
            _ledOk = CreateSignal("OK", 130 + ItemStep * 2, 114);
            _ledNg = CreateSignal("NG", 130 + ItemStep * 3, 114);
            _ledEmpty = CreateSignal("空料", 130 + ItemStep * 4, 114);

            _lblOutputPartNumber = new Label();
            _lblOutputPartNumber.Text = "料号 0";
            _lblOutputPartNumber.AutoSize = true;
            _lblOutputPartNumber.Location = new Point(130 + ItemStep * 5, 115);
            _lblOutputPartNumber.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            _lblOutputPartNumber.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblOutputPartNumber);

            // ---------------- 状态机 / 最近结果 ----------------
            Label lblStateCaption = new Label();
            lblStateCaption.Text = "状态";
            lblStateCaption.AutoSize = true;
            lblStateCaption.Location = new Point(14, 150);
            lblStateCaption.Font = new Font("微软雅黑", 8.25F);
            lblStateCaption.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblStateCaption);

            _lblState = new Label();
            _lblState.Text = "--";
            _lblState.AutoSize = true;
            _lblState.Location = new Point(46, 150);
            _lblState.Font = new Font("微软雅黑", 9.5F, FontStyle.Bold);
            _lblState.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblState);

            Label lblResultCaption = new Label();
            lblResultCaption.Text = "最近结果";
            lblResultCaption.AutoSize = true;
            lblResultCaption.Location = new Point(200, 150);
            lblResultCaption.Font = new Font("微软雅黑", 8.25F);
            lblResultCaption.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblResultCaption);

            _lblResult = new Label();
            _lblResult.Text = "--";
            _lblResult.AutoSize = true;
            _lblResult.Location = new Point(256, 150);
            _lblResult.Font = new Font("微软雅黑", 9.5F, FontStyle.Bold);
            _lblResult.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblResult);

            _lblInferenceTime = new Label();
            _lblInferenceTime.Text = "检测耗时 --";
            _lblInferenceTime.AutoSize = true;
            _lblInferenceTime.Location = new Point(340, 150);
            _lblInferenceTime.Font = new Font("微软雅黑", 8.25F);
            _lblInferenceTime.ForeColor = UiTheme.SecondaryText;
            Controls.Add(_lblInferenceTime);

            // ---------------- 统计 + 手动触发 ----------------
            Label lblRow3 = new Label();
            lblRow3.Text = "检测统计";
            lblRow3.AutoSize = true;
            lblRow3.Location = new Point(14, 182);
            lblRow3.Font = new Font("微软雅黑", 8.25F);
            lblRow3.ForeColor = UiTheme.SecondaryText;
            Controls.Add(lblRow3);

            _lblStats = new Label();
            _lblStats.Text = "总计 0    OK 0    NG 0    良率 --";
            _lblStats.AutoSize = true;
            _lblStats.Location = new Point(76, 180);
            _lblStats.Font = new Font("微软雅黑", 9.5F, FontStyle.Bold);
            _lblStats.ForeColor = UiTheme.PrimaryText;
            Controls.Add(_lblStats);

            _btnTrigger = new Button();
            _btnTrigger.Text = "手动触发";
            _btnTrigger.Size = new Size(88, 28);
            _btnTrigger.Location = new Point(474, 144);
            _btnTrigger.Visible = false;
            UiTheme.StyleButton(_btnTrigger);
            _btnTrigger.Click += OnManualTriggerClick;
            Controls.Add(_btnTrigger);
        }

        /// <summary>创建一个信号项（LED + 标签），返回 LED。</summary>
        private LedIndicator CreateSignal(string text, int x, int y)
        {
            LedIndicator led = new LedIndicator();
            led.Location = new Point(x, y + 2);
            led.Size = new Size(18, 12);
            led.OnColor = UiTheme.OkGreen;
            Controls.Add(led);

            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x + 22, y);
            label.Font = new Font("微软雅黑", 8.25F);
            label.ForeColor = UiTheme.SecondaryText;
            Controls.Add(label);
            return led;
        }

        /// <summary>配置通道信息与是否显示手动触发按钮（仿真模式）。</summary>
        public void Configure(string channelName, string protocolName, bool showTriggerButton)
        {
            _lblTitle.Text = channelName;
            _lblProtocol.Text = protocolName;
            _btnTrigger.Visible = showTriggerButton;
        }

        public void SetConnected(bool connected)
        {
            _ledConnect.IsOn = connected;
            if (!connected)
            {
                _lblState.Text = "断线";
                _lblState.ForeColor = UiTheme.NgRed;
                _ledOnline.IsOn = false;
                _ledHeartbeat.IsOn = false;
                _ledTrigger.IsOn = false;
                _ledCaptureDone.IsOn = false;
                _ledDetectionDone.IsOn = false;
                _ledOk.IsOn = false;
                _ledNg.IsOn = false;
                _ledEmpty.IsOn = false;
            }
        }

        /// <summary>刷新输入组（PLC → 上位机）：触发位 + 拍照序号/料号/SN。</summary>
        public void SetInputs(PlcInputs inputs)
        {
            if (inputs == null)
            {
                return;
            }
            _ledTrigger.IsOn = inputs.Trigger;
            _lblInputValues.Text = "拍照序号 " + inputs.PhotoIndex
                + "    料号 " + inputs.PartNumber
                + "    SN " + inputs.SerialNumber;
        }

        /// <summary>刷新状态/输出组：联机、心跳、拍照完成、OK/NG、空料、上位机料号。</summary>
        public void SetOutputs(HostOutputs outputs)
        {
            if (outputs == null)
            {
                return;
            }
            _ledOnline.IsOn = outputs.Online;
            _ledHeartbeat.IsOn = outputs.Heartbeat;
            _ledCaptureDone.IsOn = outputs.CaptureDone;
            _ledDetectionDone.IsOn = outputs.DetectionDone;
            _ledOk.IsOn = outputs.Ok;
            _ledNg.IsOn = outputs.Ng;
            _ledEmpty.IsOn = outputs.Empty;
            _lblOutputPartNumber.Text = "料号 " + outputs.PartNumber;
        }

        public void SetState(string stateText, bool healthy)
        {
            _lblState.Text = stateText;
            _lblState.ForeColor = healthy ? UiTheme.Accent : UiTheme.NgRed;
        }

        public void SetResult(int resultCode)
        {
            _lblResult.Text = ResultCodes.IsOk(resultCode) ? "OK" : "NG " + resultCode;
            _lblResult.ForeColor = ResultCodes.IsOk(resultCode) ? UiTheme.OkGreen : UiTheme.NgRed;
        }

        /// <summary>刷新最近一次检测耗时（ms），展示视觉检测时长。</summary>
        public void SetInferenceTime(int inferenceMs)
        {
            _lblInferenceTime.Text = "检测耗时 " + inferenceMs + "ms";
        }

        public void SetStats(int total, int ok, int ng)
        {
            string rate = total > 0 ? ((double)ok * 100 / total).ToString("F1") + "%" : "--";
            _lblStats.Text = "总计 " + total + "    OK " + ok + "    NG " + ng + "    良率 " + rate;
        }

        private void OnManualTriggerClick(object sender, EventArgs e)
        {
            EventHandler handler = ManualTriggerRequested;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }
}
