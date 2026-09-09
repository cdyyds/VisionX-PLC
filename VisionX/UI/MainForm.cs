using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VisionX.Communication;
using VisionX.Communication.Keyence;
using VisionX.Communication.Omron;
using VisionX.Communication.Simulation;
using VisionX.Core;
using VisionX.Data;
using VisionX.UI.Controls;
using VisionX.Vision;

namespace VisionX.UI
{
    /// <summary>
    /// 主界面：双通道状态卡片 + 最近结果 + 检测记录 + 运行日志 + PLC 地址映射。
    /// 界面布局见 MainForm.Designer.cs。
    /// </summary>
    public sealed partial class MainForm : Form
    {
        private readonly string _baseDir;
        private readonly string _settingsFile;
        private AppSettings _settings;
        private RecordStore _recordStore;
        private readonly List<HandshakeController> _controllers = new List<HandshakeController>();
        private readonly Dictionary<HandshakeController, ChannelStatusCard> _cards = new Dictionary<HandshakeController, ChannelStatusCard>();
        private readonly Dictionary<HandshakeController, ToolStripStatusLabel> _statusLabels = new Dictionary<HandshakeController, ToolStripStatusLabel>();
        private readonly Dictionary<HandshakeController, string> _cameraNames = new Dictionary<HandshakeController, string>();
        private readonly Random _random = new Random();

        private bool _running;

        public MainForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _settingsFile = Path.Combine(_baseDir, "Settings.xml");
            _settings = AppSettings.Load(_settingsFile);
            _recordStore = new RecordStore(Path.Combine(_baseDir, "Records"));
            Logger.Init(_baseDir);

            InitializeComponent();
            RepositionTopButtons();
            FillAddressMapRows();

            Logger.EntryAdded += OnLogEntry;
            _uiTimer.Start();

            LoadLogHistory();
            Logger.Info("系统", "界面初始化完成（工作目录 " + _baseDir + "）");
            ConfigureCardsIdle();
            UpdateRunState(false, "");
        }

        /// <summary>根据窗体实际宽度重新定位顶栏右侧三个按钮（设计器不支持 ClientSize 表达式）。</summary>
        private void RepositionTopButtons()
        {
            int w = ClientSize.Width;
            _btnStart.Location = new Point(w - 320, 12);
            _btnStop.Location = new Point(w - 214, 12);
            _btnSettings.Location = new Point(w - 108, 12);
        }

        // ---------------------------------------------------------------
        // PLC 地址使用表（与 SignalContracts 契约一致）
        // 状态信号：上位机写入，PLC 监视（心跳 1s 翻转，联机 启动=1/停止=0）
        // ---------------------------------------------------------------

        private void FillAddressMapRows()
        {
            _gridAddressMap.Rows.Clear();
            if (_settings == null || _settings.Connections == null)
            {
                return;
            }
            for (int i = 0; i < _settings.Connections.Length; i++)
            {
                PlcConnectionConfig conn = _settings.Connections[i];
                if (conn == null || conn.AddressMap == null)
                {
                    continue;
                }
                string area = conn.MemoryArea;
                string channel = conn.Protocol == PlcProtocols.OmronFins ? "欧姆龙 FINS" : "基恩士 KV";
                foreach (PlcAddressEntry entry in conn.AddressMap)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string dir = entry.Direction == "Output" ? "输出（上位机→PLC）" : "输入（PLC→上位机）";
                    string addr;
                    if (entry.BitIndex >= 0)
                    {
                        addr = area + entry.Address + "." + entry.BitIndex.ToString("D2");
                    }
                    else if (entry.WordCount > 1)
                    {
                        addr = area + entry.Address + "~" + area + (entry.Address + entry.WordCount - 1);
                    }
                    else
                    {
                        addr = area + entry.Address;
                    }
                    AddMapRow(channel, dir, addr, entry.Signal, entry.Note);
                }
            }
        }

        private void AddMapRow(string channel, string group, string address, string signal, string note)
        {
            _gridAddressMap.Rows.Add(channel, group, address, signal, note);
        }

        // ---------------------------------------------------------------
        // 通讯启动 / 停止
        // ---------------------------------------------------------------

        private void OnStartClick(object sender, EventArgs e)
        {
            if (_running)
            {
                return;
            }
            BuildChannels();
            if (_controllers.Count == 0)
            {
                MessageBox.Show("没有可用的相机-连接组合，请先在高级设置中启用相机并选择通讯连接。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            foreach (HandshakeController controller in _controllers)
            {
                controller.Start();
            }
            _running = true;
            UpdateRunState(_running, "通讯运行中");
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
            Logger.Info("系统", "通讯启动（共 " + _controllers.Count + " 个相机通道）");
        }

        private void OnStopClick(object sender, EventArgs e)
        {
            StopAll();
            UpdateRunState(false, "通讯停止");
            Logger.Info("系统", "通讯已停止");
        }

        private void StopAll()
        {
            foreach (HandshakeController controller in _controllers)
            {
                try
                {
                    controller.Dispose();
                }
                catch
                {
                }
            }
            _controllers.Clear();
            _cards.Clear();
            ConfigureCardsIdle();
            _running = false;
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
        }

        /// <summary>按当前设置构建“相机 → 连接”通道与控制器（真实协议 / 仿真可选）。</summary>
        private void BuildChannels()
        {
            _controllers.Clear();
            _cards.Clear();
            ChannelStatusCard[] cards = new ChannelStatusCard[] { _cardCcd1, _cardCcd2 };

            for (int i = 0; i < _settings.Cameras.Length && i < cards.Length; i++)
            {
                CameraConfig camera = _settings.Cameras[i];
                ChannelStatusCard card = cards[i];
                PlcConnectionConfig conn = camera != null && camera.Enabled
                    ? _settings.FindConnection(camera.ConnectionName)
                    : null;
                if (conn == null || !conn.Enabled)
                {
                    string reason = camera == null || !camera.Enabled ? "已禁用" : "连接不可用";
                    card.Configure(camera != null ? camera.Name : "CCD" + (i + 1), reason, false);
                    card.SetState(reason, false);
                    continue;
                }

                IPlcChannel channel;
                if (conn.Simulated)
                {
                    channel = new SimulatedPlcChannel(camera.Name + "（" + conn.Name + "）", ShortProtocolName(conn.Protocol));
                }
                else if (conn.Protocol == PlcProtocols.OmronFins)
                {
                    channel = new OmronFinsChannel(conn, _settings);
                }
                else
                {
                    channel = new KeyenceUpperLinkChannel(conn, _settings);
                }
                IVisionEngine vision = new SimulatedVisionEngine(_settings);
                HandshakeController controller = new HandshakeController(channel, vision, _settings);
                AttachController(controller, card, conn.Simulated);
                card.Configure(camera.Name, conn.Name + " · " + channel.ProtocolName + (conn.Simulated ? "（仿真）" : ""), conn.Simulated);
                _statusLabels[controller] = i == 0 ? _statusCcd1 : _statusCcd2;
                _cameraNames[controller] = camera.Name;
                _controllers.Add(controller);
            }
        }

        private static string ShortProtocolName(string protocol)
        {
            return protocol == PlcProtocols.OmronFins ? "FINS/TCP" : "KV上位链路";
        }

        /// <summary>停止/设置变更后按当前配置刷新卡片标题与状态栏。</summary>
        private void ConfigureCardsIdle()
        {
            ChannelStatusCard[] cards = new ChannelStatusCard[] { _cardCcd1, _cardCcd2 };
            ToolStripStatusLabel[] labels = new ToolStripStatusLabel[] { _statusCcd1, _statusCcd2 };
            for (int i = 0; i < cards.Length; i++)
            {
                CameraConfig camera = i < _settings.Cameras.Length ? _settings.Cameras[i] : null;
                string camName = camera != null ? camera.Name : "CCD" + (i + 1);
                PlcConnectionConfig conn = camera != null && camera.Enabled
                    ? _settings.FindConnection(camera.ConnectionName)
                    : null;
                bool usable = conn != null && conn.Enabled;
                string protoText = usable
                    ? conn.Name + " · " + ShortProtocolName(conn.Protocol) + (conn.Simulated ? "（仿真）" : "")
                    : (camera == null || !camera.Enabled ? "已禁用" : "连接不可用");
                cards[i].SetConnected(false);
                cards[i].Configure(camName, protoText, usable && conn.Simulated);
                cards[i].SetState(usable ? "未启动" : protoText, false);
                labels[i].Text = camName + "：" + (usable ? "未启动" : protoText);
                labels[i].ForeColor = UiTheme.SecondaryText;
            }
        }

        private void AttachController(HandshakeController controller, ChannelStatusCard card, bool simulated)
        {
            controller.TriggerCompleted += OnTriggerCompleted;
            controller.StateChanged += delegate(string state)
            {
                BeginInvokeSafe(delegate
                {
                    card.SetState(state, state != "断线");
                });
            };
            _cards[controller] = card;
        }

        // ---------------------------------------------------------------
        // 事件处理（封送到 UI 线程）
        // ---------------------------------------------------------------

        private void OnTriggerCompleted(TriggerRecord record)
        {
            BeginInvokeSafe(delegate
            {
                ChannelStatusCard card = FindCard(record.ChannelName);
                if (card != null)
                {
                    card.SetResult(record.ResultCode);
                }
                ShowLatestResult(record);
                InsertRecordRow(record);
                _recordStore.Append(record);
            });
        }

        private void OnManualTriggerCcd1(object sender, EventArgs e)
        {
            SimulateTriggerForCard(_cardCcd1);
        }

        private void OnManualTriggerCcd2(object sender, EventArgs e)
        {
            SimulateTriggerForCard(_cardCcd2);
        }

        /// <summary>找到卡片对应的仿真通道并产生一次手动触发。</summary>
        private void SimulateTriggerForCard(ChannelStatusCard card)
        {
            foreach (KeyValuePair<HandshakeController, ChannelStatusCard> pair in _cards)
            {
                if (pair.Value != card)
                {
                    continue;
                }
                SimulatedPlcChannel sim = pair.Key.Channel as SimulatedPlcChannel;
                if (sim != null)
                {
                    sim.SimulateTrigger();
                }
                return;
            }
        }

        private void OnUiTimerTick(object sender, EventArgs e)
        {
            foreach (KeyValuePair<HandshakeController, ChannelStatusCard> pair in _cards)
            {
                HandshakeController controller = pair.Key;
                ChannelStatusCard card = pair.Value;
                card.SetConnected(controller.Channel.IsConnected);
                card.SetInputs(controller.LastInputs);
                card.SetOutputs(controller.LastOutputs);
                card.SetInferenceTime(controller.LastInferenceMs);
                card.SetStats(controller.TotalCount, controller.OkCount, controller.NgCount);

                ToolStripStatusLabel label;
                string camName;
                if (_statusLabels.TryGetValue(controller, out label)
                    && _cameraNames.TryGetValue(controller, out camName))
                {
                    bool connected = controller.Channel.IsConnected;
                    label.Text = camName + "：" + (connected ? "已连接" : "未连接");
                    label.ForeColor = connected ? UiTheme.OkGreen : UiTheme.NgRed;
                }
            }
        }

        private void OnLogEntry(LogEntry entry)
        {
            BeginInvokeSafe(delegate
            {
                AppendLogLine(entry);
            });
        }

        private void AppendLogLine(LogEntry entry)
        {
            if (_listLogs.Items.Count >= 800)
            {
                _listLogs.Items.RemoveAt(0);
            }
            _listLogs.Items.Add(entry);
            if (_tabMain.SelectedIndex == 1)
            {
                _listLogs.TopIndex = _listLogs.Items.Count - 1;
            }
        }

        private void LoadLogHistory()
        {
            LogEntry[] entries = Logger.GetRecent(200);
            for (int i = entries.Length - 1; i >= 0; i--)
            {
                _listLogs.Items.Add(entries[i]);
            }
            if (_listLogs.Items.Count > 0)
            {
                _listLogs.TopIndex = _listLogs.Items.Count - 1;
            }
        }

        private void OnLogDrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= _listLogs.Items.Count)
            {
                return;
            }
            LogEntry entry = _listLogs.Items[e.Index] as LogEntry;
            if (entry == null)
            {
                return;
            }
            Color color = UiTheme.PrimaryText;
            if (entry.Level == "错误")
            {
                color = UiTheme.NgRed;
            }
            else if (entry.Level == "警告")
            {
                color = UiTheme.WarnOrange;
            }
            else if (entry.Level == "调试")
            {
                color = UiTheme.SecondaryText;
            }
            using (SolidBrush brush = new SolidBrush(e.ForeColor == Color.White ? color : e.ForeColor))
            {
                if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                {
                    brush.Color = UiTheme.PrimaryText;
                }
                e.Graphics.DrawString(entry.DisplayText, e.Font, brush, e.Bounds.Left, e.Bounds.Top);
            }
            e.DrawFocusRectangle();
        }

        private void InsertRecordRow(TriggerRecord record)
        {
            if (_gridRecords.Rows.Count >= 500)
            {
                _gridRecords.Rows.RemoveAt(_gridRecords.Rows.Count - 1);
            }
            int index = _gridRecords.Rows.Add(
                record.TriggerTime.ToString("HH:mm:ss.fff"),
                record.ChannelName,
                record.PhotoIndex,
                record.ResultCode,
                ResultCodes.GetDescription(record.ResultCode),
                record.InferenceMs,
                record.Completed ? "是" : "否");
            DataGridViewRow row = _gridRecords.Rows[index];
            row.Cells["ColCode"].Style.ForeColor = ResultCodes.IsOk(record.ResultCode) ? UiTheme.OkGreen : UiTheme.NgRed;
            row.Cells["ColDesc"].Style.ForeColor = ResultCodes.IsOk(record.ResultCode) ? UiTheme.OkGreen : UiTheme.NgRed;
        }

        private void ShowLatestResult(TriggerRecord record)
        {
            bool isOk = ResultCodes.IsOk(record.ResultCode);
            _lblResultBig.Text = isOk ? "OK" : "NG " + record.ResultCode;
            _lblResultBig.ForeColor = isOk ? UiTheme.OkGreen : UiTheme.NgRed;
            _lblResultDesc.Text = ResultCodes.GetDescription(record.ResultCode);
            _lblResultDesc.ForeColor = isOk ? UiTheme.OkGreen : UiTheme.NgRed;
            _lblResultMeta.Text = record.ChannelName
                + "    拍照序号 " + record.PhotoIndex
                + "    料号 " + record.PartNumber
                + "    SN " + record.SerialNumber
                + "    耗时 " + record.InferenceMs + "ms"
                + "    " + record.ResultTime.ToString("HH:mm:ss.fff")
                + (record.Note.Length > 0 ? "    " + record.Note : "");
        }

        private void UpdateRunState(bool running, string text)
        {
            _ledRunState.IsOn = running;
            _lblRunState.Text = text;
            _lblRunState.ForeColor = running ? UiTheme.OkGreen : UiTheme.SecondaryText;
        }

        private ChannelStatusCard FindCard(string channelName)
        {
            foreach (KeyValuePair<HandshakeController, ChannelStatusCard> pair in _cards)
            {
                if (pair.Key.Channel.Name == channelName)
                {
                    return pair.Value;
                }
            }
            return null;
        }

        private void BeginInvokeSafe(Action action)
        {
            try
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(action);
                }
            }
            catch
            {
            }
        }

        // ---------------------------------------------------------------
        // 高级设置
        // ---------------------------------------------------------------

        private void OnSettingsClick(object sender, EventArgs e)
        {
            AdvancedSettingsForm form = new AdvancedSettingsForm(_settings, _recordStore, _running);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                _settings.Save(_settingsFile);
                Logger.Info("系统", "设置已保存" + (_running ? "（重启通讯后生效）" : ""));
                if (!_running)
                {
                    ConfigureCardsIdle();
                }
            }
        }

        // ---------------------------------------------------------------
        // 窗体关闭
        // ---------------------------------------------------------------

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Logger.EntryAdded -= OnLogEntry;
            _uiTimer.Stop();
            foreach (HandshakeController controller in _controllers)
            {
                try
                {
                    controller.Dispose();
                }
                catch
                {
                }
            }
            _controllers.Clear();
            base.OnFormClosing(e);
        }
    }
}
