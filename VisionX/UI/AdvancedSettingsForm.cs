using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using VisionX.Communication.Keyence;
using VisionX.Communication.Omron;
using VisionX.Core;
using VisionX.Data;

namespace VisionX.UI
{
    /// <summary>
    /// 高级设置窗口：通讯连接管理 / 相机分配 / 超时保护 / 视觉模拟 / 数据管理 / 开机自启。
    /// 通讯连接与相机在窗体内以副本编辑，保存时写回设置；下次启动通讯时生效。
    /// 界面布局见 AdvancedSettingsForm.Designer.cs。
    /// </summary>
    public sealed partial class AdvancedSettingsForm : Form
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "VisionX";

        private readonly AppSettings _settings;
        private readonly RecordStore _recordStore;
        private readonly bool _running;

        private readonly List<PlcConnectionConfig> _connections = new List<PlcConnectionConfig>();
        private readonly CameraConfig[] _cameras;
        private bool _loading;

        public AdvancedSettingsForm(AppSettings settings, RecordStore recordStore, bool running)
        {
            _settings = settings;
            _recordStore = recordStore;
            _running = running;

            InitializeComponent();

            // 页构建在构造函数中组装（放在 InitializeComponent 会导致设计器无法在基类 Form 上解析这些方法）
            _tab.TabPages.Add(BuildConnectionsPage());
            _tab.TabPages.Add(BuildAddressPage());
            _tab.TabPages.Add(BuildCamerasPage());
            _tab.TabPages.Add(BuildTimeoutPage());
            _tab.TabPages.Add(BuildSimPage());
            _tab.TabPages.Add(BuildDataPage());

            foreach (PlcConnectionConfig conn in _settings.Connections)
            {
                _connections.Add(conn.Clone());
            }
            _cameras = new CameraConfig[_settings.Cameras.Length];
            for (int i = 0; i < _cameras.Length; i++)
            {
                _cameras[i] = _settings.Cameras[i].Clone();
            }

            LoadValues();
        }

        // ---------------------------------------------------------------
        // 载入 / 保存
        // ---------------------------------------------------------------

        private void LoadValues()
        {
            _loading = true;
            RefreshConnectionList(0);
            LoadCameraCombos();
            _numHeartbeatPeriod.Value = _settings.HeartbeatPeriodMs;
            _numCaptureTimeout.Value = _settings.CaptureTimeoutMs;
            _numResultAckTimeout.Value = _settings.ResultAckTimeoutMs;
            _numReconnectBase.Value = _settings.ReconnectBaseMs;
            _numReconnectMax.Value = _settings.ReconnectMaxMs;

            _numSimMinMs.Value = _settings.SimInferenceMinMs;
            _numSimMaxMs.Value = _settings.SimInferenceMaxMs;
            _numSimNgRate.Value = _settings.SimNgRatePercent;

            _chkAutoStart.Checked = IsAutoStartEnabled();
            UpdateRecordInfo();
            RefreshAddrConnectionCombo();
            _loading = false;
        }

        /// <summary>刷新连接列表并选中指定项（触发编辑器载入）。</summary>
        private void RefreshConnectionList(int selectIndex)
        {
            _lstConnections.Items.Clear();
            foreach (PlcConnectionConfig conn in _connections)
            {
                _lstConnections.Items.Add(conn.Name + "（" + conn.Protocol + (conn.Enabled ? "" : "，停用") + "）");
            }
            if (_lstConnections.Items.Count > 0)
            {
                _lstConnections.SelectedIndex = Math.Min(Math.Max(0, selectIndex), _lstConnections.Items.Count - 1);
            }
        }

        /// <summary>相机分配下拉：按当前连接名刷新并保持已选。</summary>
        private void LoadCameraCombos()
        {
            string[] names = new string[_connections.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = _connections[i].Name;
            }
            FillCameraCombo(_cmbCcd1Connection, names);
            FillCameraCombo(_cmbCcd2Connection, names);
            _chkCcd1Enabled.Checked = _cameras.Length > 0 && _cameras[0].Enabled;
            _chkCcd2Enabled.Checked = _cameras.Length > 1 && _cameras[1].Enabled;
            SelectComboValue(_cmbCcd1Connection, _cameras.Length > 0 ? _cameras[0].ConnectionName : null);
            SelectComboValue(_cmbCcd2Connection, _cameras.Length > 1 ? _cameras[1].ConnectionName : null);
        }

        private static void FillCameraCombo(ComboBox combo, string[] names)
        {
            combo.Items.Clear();
            combo.Items.AddRange(names);
        }

        private static void SelectComboValue(ComboBox combo, string value)
        {
            int index = value == null ? -1 : combo.Items.IndexOf(value);
            combo.SelectedIndex = index >= 0 ? index : (combo.Items.Count > 0 ? 0 : -1);
        }

        // ---------------------------------------------------------------
        // 通讯连接编辑（选中即编辑，变更即写回副本）
        // ---------------------------------------------------------------

        private PlcConnectionConfig CurrentConnection
        {
            get
            {
                int index = _lstConnections.SelectedIndex;
                return index >= 0 && index < _connections.Count ? _connections[index] : null;
            }
        }

        private void OnConnSelected(object sender, EventArgs e)
        {
            _loading = true;
            PlcConnectionConfig conn = CurrentConnection;
            bool has = conn != null;
            _txtConnName.Text = has ? conn.Name : "";
            _cmbConnProtocol.SelectedIndex = has ? Math.Max(0, Array.IndexOf(PlcProtocols.All, conn.Protocol)) : -1;
            _chkConnEnabled.Checked = has && conn.Enabled;
            _chkConnSim.Checked = has && conn.Simulated;
            _txtConnIp.Text = has ? conn.Ip : "";
            if (has)
            {
                _numConnPort.Value = Math.Min(Math.Max(conn.Port, 1), 65535);
                _numConnPoll.Value = Math.Min(Math.Max(conn.PollMs, 20), 1000);
                _numConnLocalNode.Value = conn.FinsLocalNode;
                _numConnPlcNode.Value = conn.FinsPlcNode;
                _chkConnSnSwap.Checked = conn.SnHighByteFirst;
            }
            _lblTestConn.Text = "";
            _loading = false;
        }

        private void OnConnEditorChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }
            PlcConnectionConfig conn = CurrentConnection;
            if (conn == null)
            {
                return;
            }
            _loading = true;
            string oldName = conn.Name;
            conn.Name = _txtConnName.Text.Trim();
            conn.Protocol = _cmbConnProtocol.SelectedItem != null
                ? _cmbConnProtocol.SelectedItem.ToString()
                : PlcProtocols.KeyenceUpperLink;
            conn.Enabled = _chkConnEnabled.Checked;
            conn.Simulated = _chkConnSim.Checked;
            conn.Ip = _txtConnIp.Text.Trim();
            conn.Port = (int)_numConnPort.Value;
            conn.PollMs = (int)_numConnPoll.Value;
            conn.FinsLocalNode = (byte)_numConnLocalNode.Value;
            conn.FinsPlcNode = (byte)_numConnPlcNode.Value;
            conn.SnHighByteFirst = _chkConnSnSwap.Checked;

            int index = _lstConnections.SelectedIndex;
            _lstConnections.Items[index] = conn.Name + "（" + conn.Protocol + (conn.Enabled ? "" : "，停用") + "）";
            if (oldName != conn.Name)
            {
                foreach (CameraConfig camera in _cameras)
                {
                    if (camera.ConnectionName == oldName)
                    {
                        camera.ConnectionName = conn.Name;
                    }
                }
                LoadCameraCombos();
            }
            _loading = false;
        }

        private void OnConnAddClick(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = new PlcConnectionConfig();
            int suffix = _connections.Count + 1;
            conn.Name = "连接" + suffix;
            _connections.Add(conn);
            RefreshConnectionList(_connections.Count - 1);
            LoadCameraCombos();
            RefreshAddrConnectionCombo();
        }

        private void OnConnDeleteClick(object sender, EventArgs e)
        {
            int index = _lstConnections.SelectedIndex;
            if (index < 0 || index >= _connections.Count)
            {
                return;
            }
            if (_connections.Count <= 1)
            {
                MessageBox.Show("至少保留一条连接。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string name = _connections[index].Name;
            _connections.RemoveAt(index);
            foreach (CameraConfig camera in _cameras)
            {
                if (camera.ConnectionName == name)
                {
                    camera.ConnectionName = _connections[0].Name;
                }
            }
            RefreshConnectionList(Math.Max(0, index - 1));
            LoadCameraCombos();
            RefreshAddrConnectionCombo();
        }

        private bool SaveValues()
        {
            // 从地址编辑页 DataGridView 回写当前连接的地址映射
            SyncAddressGridToConfig();

            foreach (PlcConnectionConfig conn in _connections)
            {
                if (string.IsNullOrEmpty(conn.Name))
                {
                    MessageBox.Show("连接名称不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                if (conn.Enabled && !conn.Simulated && !IsValidIp(conn.Ip))
                {
                    MessageBox.Show("连接“" + conn.Name + "”的 PLC IP 地址格式不正确。", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            _settings.Connections = _connections.ToArray();
            if (_cameras.Length > 0)
            {
                _cameras[0].Enabled = _chkCcd1Enabled.Checked;
                _cameras[0].ConnectionName = _cmbCcd1Connection.SelectedItem != null
                    ? _cmbCcd1Connection.SelectedItem.ToString() : _connections[0].Name;
            }
            if (_cameras.Length > 1)
            {
                _cameras[1].Enabled = _chkCcd2Enabled.Checked;
                _cameras[1].ConnectionName = _cmbCcd2Connection.SelectedItem != null
                    ? _cmbCcd2Connection.SelectedItem.ToString() : _connections[0].Name;
            }
            _settings.Cameras = _cameras;

            _settings.HeartbeatPeriodMs = (int)_numHeartbeatPeriod.Value;
            _settings.CaptureTimeoutMs = (int)_numCaptureTimeout.Value;
            _settings.ResultAckTimeoutMs = (int)_numResultAckTimeout.Value;
            _settings.ReconnectBaseMs = (int)_numReconnectBase.Value;
            _settings.ReconnectMaxMs = (int)_numReconnectMax.Value;

            _settings.SimInferenceMinMs = (int)_numSimMinMs.Value;
            _settings.SimInferenceMaxMs = (int)_numSimMaxMs.Value;
            _settings.SimNgRatePercent = (int)_numSimNgRate.Value;

            SetAutoStart(_chkAutoStart.Checked);
            return true;
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (!SaveValues())
            {
                return;
            }
            if (_running)
            {
                MessageBox.Show("设置已保存。当前通讯正在运行，新参数将在下次启动通讯时生效。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            DialogResult = DialogResult.OK;
        }

        // ---------------------------------------------------------------
        // PLC 地址编辑页
        // ---------------------------------------------------------------

        /// <summary>PLC 地址编辑页：选择连接 → 编辑该连接的地址映射。</summary>
        private TabPage BuildAddressPage()
        {
            TabPage page = new TabPage("PLC 地址");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            Label lblConn = new Label();
            lblConn.Text = "选择连接";
            lblConn.SetBounds(10, 10, 70, 16);
            page.Controls.Add(lblConn);

            _cmbAddrConn = new ComboBox();
            _cmbAddrConn.SetBounds(86, 6, 200, 22);
            _cmbAddrConn.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAddrConn.SelectedIndexChanged += OnAddrConnSelected;
            page.Controls.Add(_cmbAddrConn);

            Label lblArea = new Label();
            lblArea.Text = "区域";
            lblArea.SetBounds(300, 10, 40, 16);
            page.Controls.Add(lblArea);

            _cmbAddrArea = new ComboBox();
            _cmbAddrArea.SetBounds(346, 6, 70, 22);
            _cmbAddrArea.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAddrArea.SelectedIndexChanged += OnAddrAreaChanged;
            page.Controls.Add(_cmbAddrArea);

            _gridAddr = new DataGridView();
            _gridAddr.SetBounds(10, 36, 566, 340);
            UiTheme.StyleDataGrid(_gridAddr);
            _gridAddr.AllowUserToAddRows = false;
            _gridAddr.AutoGenerateColumns = false;
            _gridAddr.Columns.Add("ColAddrSignal", "信号");
            _gridAddr.Columns.Add("ColAddrDir", "方向");
            _gridAddr.Columns.Add("ColAddrAddress", "地址");
            _gridAddr.Columns.Add("ColAddrBit", "位");
            _gridAddr.Columns.Add("ColAddrWords", "字数");
            _gridAddr.Columns.Add("ColAddrNote", "说明");
            _gridAddr.Columns["ColAddrSignal"].FillWeight = 20;
            _gridAddr.Columns["ColAddrDir"].FillWeight = 12;
            _gridAddr.Columns["ColAddrAddress"].FillWeight = 12;
            _gridAddr.Columns["ColAddrBit"].FillWeight = 8;
            _gridAddr.Columns["ColAddrWords"].FillWeight = 8;
            _gridAddr.Columns["ColAddrNote"].FillWeight = 40;
            page.Controls.Add(_gridAddr);

            _btnAddrAdd = new Button();
            _btnAddrAdd.Text = "添加";
            _btnAddrAdd.SetBounds(10, 384, 75, 28);
            UiTheme.StyleButton(_btnAddrAdd);
            _btnAddrAdd.Click += OnAddrAddClick;
            page.Controls.Add(_btnAddrAdd);

            _btnAddrDelete = new Button();
            _btnAddrDelete.Text = "删除";
            _btnAddrDelete.SetBounds(93, 384, 75, 28);
            UiTheme.StyleDangerButton(_btnAddrDelete);
            _btnAddrDelete.Click += OnAddrDeleteClick;
            page.Controls.Add(_btnAddrDelete);

            _btnAddrReset = new Button();
            _btnAddrReset.Text = "重置默认";
            _btnAddrReset.SetBounds(176, 384, 85, 28);
            UiTheme.StyleButton(_btnAddrReset);
            _btnAddrReset.Click += OnAddrResetClick;
            page.Controls.Add(_btnAddrReset);

            Label lblNote = new Label();
            lblNote.Text = "说明：地址区域基恩士可选 DM/EM，欧姆龙可选 D/E。\r\n位信号使用字内位（如地址100、位0 = DM100.0/D100.00），整字信号位填 -1。\r\nSN 字符串需 8 字，编辑后保存即生效。";
            lblNote.SetBounds(280, 384, 290, 44);
            lblNote.ForeColor = UiTheme.SecondaryText;
            lblNote.Font = new Font("微软雅黑", 8F);
            page.Controls.Add(lblNote);
            return page;
        }

        private PlcConnectionConfig CurrentAddrConnection
        {
            get
            {
                int index = _cmbAddrConn.SelectedIndex;
                return index >= 0 && index < _connections.Count ? _connections[index] : null;
            }
        }

        private void RefreshAddrConnectionCombo()
        {
            int prev = _cmbAddrConn.SelectedIndex;
            _cmbAddrConn.Items.Clear();
            foreach (PlcConnectionConfig conn in _connections)
            {
                _cmbAddrConn.Items.Add(conn.Name + "（" + conn.Protocol + "）");
            }
            if (_cmbAddrConn.Items.Count > 0)
            {
                _cmbAddrConn.SelectedIndex = Math.Max(0, prev);
            }
        }

        private void OnAddrConnSelected(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null)
            {
                return;
            }
            // 刷新区域下拉
            _cmbAddrArea.Items.Clear();
            if (conn.Protocol == PlcProtocols.OmronFins)
            {
                _cmbAddrArea.Items.AddRange(new object[] { "D", "E" });
            }
            else
            {
                _cmbAddrArea.Items.AddRange(new object[] { "DM", "EM" });
            }
            _cmbAddrArea.SelectedItem = conn.MemoryArea;
            LoadAddressGrid(conn);
        }

        private void OnAddrAreaChanged(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null || _cmbAddrArea.SelectedItem == null)
            {
                return;
            }
            conn.MemoryArea = _cmbAddrArea.SelectedItem.ToString();
        }

        private void LoadAddressGrid(PlcConnectionConfig conn)
        {
            _gridAddr.Rows.Clear();
            if (conn.AddressMap == null)
            {
                return;
            }
            foreach (PlcAddressEntry entry in conn.AddressMap)
            {
                if (entry == null)
                {
                    continue;
                }
                _gridAddr.Rows.Add(entry.Signal, entry.Direction, entry.Address, entry.BitIndex, entry.WordCount, entry.Note);
            }
        }

        private void OnAddrAddClick(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null)
            {
                return;
            }
            PlcAddressEntry entry = new PlcAddressEntry();
            entry.Signal = "NewSignal";
            entry.Direction = "Input";
            entry.Address = 200;
            entry.BitIndex = -1;
            entry.WordCount = 1;
            entry.Note = "";
            Array.Resize(ref conn.AddressMap, conn.AddressMap.Length + 1);
            conn.AddressMap[conn.AddressMap.Length - 1] = entry;
            _gridAddr.Rows.Add(entry.Signal, entry.Direction, entry.Address, entry.BitIndex, entry.WordCount, entry.Note);
        }

        private void OnAddrDeleteClick(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null || conn.AddressMap == null)
            {
                return;
            }
            int row = _gridAddr.CurrentRow != null ? _gridAddr.CurrentRow.Index : -1;
            if (row < 0 || row >= conn.AddressMap.Length)
            {
                return;
            }
            PlcAddressEntry[] newArray = new PlcAddressEntry[conn.AddressMap.Length - 1];
            int j = 0;
            for (int i = 0; i < conn.AddressMap.Length; i++)
            {
                if (i != row)
                {
                    newArray[j++] = conn.AddressMap[i];
                }
            }
            conn.AddressMap = newArray;
            _gridAddr.Rows.RemoveAt(row);
        }

        private void OnAddrResetClick(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null)
            {
                return;
            }
            DialogResult result = MessageBox.Show("确认重置当前连接的地址映射为默认值？", "重置地址",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }
            conn.AddressMap = PlcAddressMapDefaults.CreateDefault();
            LoadAddressGrid(conn);
        }

        /// <summary>从 DataGridView 回写地址映射到连接配置（保存时调用）。</summary>
        private void SyncAddressGridToConfig()
        {
            PlcConnectionConfig conn = CurrentAddrConnection;
            if (conn == null || _gridAddr.Rows.Count == 0)
            {
                return;
            }
            PlcAddressEntry[] entries = new PlcAddressEntry[_gridAddr.Rows.Count];
            for (int i = 0; i < _gridAddr.Rows.Count; i++)
            {
                DataGridViewRow row = _gridAddr.Rows[i];
                entries[i] = new PlcAddressEntry();
                entries[i].Signal = Convert.ToString(row.Cells[0].Value ?? "");
                entries[i].Direction = Convert.ToString(row.Cells[1].Value ?? "Input");
                entries[i].Address = Convert.ToInt32(row.Cells[2].Value ?? 0);
                entries[i].BitIndex = Convert.ToInt32(row.Cells[3].Value ?? -1);
                entries[i].WordCount = Convert.ToInt32(row.Cells[4].Value ?? 1);
                entries[i].Note = Convert.ToString(row.Cells[5].Value ?? "");
            }
            conn.AddressMap = entries;
        }

        // ---------------------------------------------------------------
        // 数据管理
        // ---------------------------------------------------------------

        private void UpdateRecordInfo()
        {
            if (_lblRecordInfo == null)
            {
                return;
            }
            try
            {
                long size = _recordStore.GetTotalSizeBytes();
                _lblRecordInfo.Text = "记录目录：" + _recordStore.BaseDirectory
                    + "    累计 " + _recordStore.TotalCount + " 条（当前会话），磁盘占用 "
                    + (size / 1024.0).ToString("F1") + " KB";
            }
            catch
            {
                _lblRecordInfo.Text = "记录目录：" + _recordStore.BaseDirectory;
            }
        }

        private void OnClearRecordsClick(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("确认清空全部检测记录 CSV 文件？此操作不可恢复。",
                "清空检测记录", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                int deleted = _recordStore.ClearAll();
                Logger.Info("系统", "已清空检测记录（删除 " + deleted + " 个文件）");
                UpdateRecordInfo();
            }
        }

        private void OnClearLogsClick(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("确认清空全部运行日志文件？",
                "清空运行日志", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                Logger.ClearFiles();
                UpdateRecordInfo();
            }
        }

        private void OnOpenDataDirClick(object sender, EventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_recordStore.BaseDirectory);
                Process.Start("explorer.exe", "\"" + _recordStore.BaseDirectory + "\"");
            }
            catch
            {
            }
        }

        // ---------------------------------------------------------------
        // 测试连接（使用编辑器当前值，后台线程执行，3 秒超时）
        // ---------------------------------------------------------------

        private const int TestTimeoutMs = 3000;

        private void OnTestConnClick(object sender, EventArgs e)
        {
            PlcConnectionConfig conn = CurrentConnection;
            if (conn == null)
            {
                return;
            }
            string protocol = conn.Protocol;
            string ip = _txtConnIp.Text.Trim();
            int port = (int)_numConnPort.Value;
            byte localNode = (byte)_numConnLocalNode.Value;
            RunTest(_btnTestConn, _lblTestConn, delegate
            {
                return protocol == PlcProtocols.OmronFins
                    ? TestOmronConnection(ip, port, localNode)
                    : TestKeyenceConnection(ip, port);
            });
        }

        /// <summary>后台执行测试并在完成后回 UI 线程显示结果。</summary>
        private void RunTest(Button button, Label label, Func<string> test)
        {
            button.Enabled = false;
            label.Text = "测试中…";
            label.ForeColor = UiTheme.SecondaryText;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string success = null;
                string failure = null;
                try
                {
                    success = test();
                }
                catch (Exception ex)
                {
                    failure = ex.Message;
                }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (success != null)
                        {
                            label.Text = "连接成功：" + success;
                            label.ForeColor = UiTheme.OkGreen;
                        }
                        else
                        {
                            label.Text = "连接失败：" + failure;
                            label.ForeColor = UiTheme.NgRed;
                        }
                        button.Enabled = true;
                    });
                }
                catch
                {
                }
            });
        }

        /// <summary>基恩士测试：TCP 连接 + KV 上位链路 CR/CC 握手 + B0 位读取。</summary>
        private static string TestKeyenceConnection(string ip, int port)
        {
            using (TcpClient client = new TcpClient())
            {
                ConnectWithTimeout(client, ip, port);
                using (NetworkStream stream = client.GetStream())
                {
                    string ack = UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildConnect());
                    if (ack != "CC")
                    {
                        UpperLinkProtocol.ThrowIfError(ack);
                        throw new IOException("上位链路握手失败（期望 CC，收到 \"" + ack + "\"）");
                    }
                    bool[] bits = UpperLinkProtocol.ParseBits(
                        UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildReadBits(0, 6)), 6);
                    UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildDisconnect());
                    return "上位链路握手成功（B000~B005 读取正常）";
                }
            }
        }

        /// <summary>欧姆龙测试：TCP 连接 + FINS/TCP 节点号通知握手。</summary>
        private static string TestOmronConnection(string ip, int port, byte localNode)
        {
            using (TcpClient client = new TcpClient())
            {
                ConnectWithTimeout(client, ip, port);
                using (NetworkStream stream = client.GetStream())
                {
                    byte[] request = FinsProtocol.BuildNodeAddressRequest(localNode);
                    stream.Write(request, 0, request.Length);
                    byte[] response = FinsProtocol.ReadFrame(stream);
                    byte clientNode;
                    byte serverNode;
                    if (!FinsProtocol.TryParseNodeAddressResponse(response, out clientNode, out serverNode))
                    {
                        throw new IOException("FINS/TCP 握手响应错误（非节点号通知应答）");
                    }
                    return "FINS/TCP 握手成功（PLC 节点 " + serverNode + "，本地节点 " + clientNode + "）";
                }
            }
        }

        private static void ConnectWithTimeout(TcpClient client, string ip, int port)
        {
            IAsyncResult async = client.BeginConnect(ip, port, null, null);
            if (!async.AsyncWaitHandle.WaitOne(TestTimeoutMs))
            {
                throw new IOException("连接超时（" + TestTimeoutMs / 1000 + " 秒）");
            }
            client.EndConnect(async);
            client.ReceiveTimeout = TestTimeoutMs;
            client.SendTimeout = TestTimeoutMs;
        }

        // ---------------------------------------------------------------
        // 开机自启（HKCU Run）
        // ---------------------------------------------------------------

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    object value = key.GetValue(RunValueName);
                    return value != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        return;
                    }
                    if (enabled)
                    {
                        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        key.SetValue(RunValueName, "\"" + exePath + "\"");
                    }
                    else if (key.GetValue(RunValueName) != null)
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch
            {
            }
        }

        // ---------------------------------------------------------------
        // 工具
        // ---------------------------------------------------------------

        private static bool IsValidIp(string text)
        {
            System.Net.IPAddress address;
            return System.Net.IPAddress.TryParse(text, out address);
        }
    }
}
