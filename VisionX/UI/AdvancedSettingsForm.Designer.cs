using System.Drawing;
using System.Windows.Forms;

namespace VisionX.UI
{
    partial class AdvancedSettingsForm
    {
        // ---------------- 控件字段（设计器维护） ----------------
        private TabControl _tab;

        // 通讯连接页
        private ListBox _lstConnections;
        private Button _btnConnAdd;
        private Button _btnConnDelete;
        private TextBox _txtConnName;
        private ComboBox _cmbConnProtocol;
        private CheckBox _chkConnEnabled;
        private CheckBox _chkConnSim;
        private TextBox _txtConnIp;
        private NumericUpDown _numConnPort;
        private NumericUpDown _numConnPoll;
        private NumericUpDown _numConnLocalNode;
        private NumericUpDown _numConnPlcNode;
        private CheckBox _chkConnSnSwap;
        private Button _btnTestConn;
        private Label _lblTestConn;

        // PLC 地址页
        private ComboBox _cmbAddrConn;
        private ComboBox _cmbAddrArea;
        private DataGridView _gridAddr;
        private Button _btnAddrAdd;
        private Button _btnAddrDelete;
        private Button _btnAddrReset;

        // 相机分配页
        private CheckBox _chkCcd1Enabled;
        private ComboBox _cmbCcd1Connection;
        private CheckBox _chkCcd2Enabled;
        private ComboBox _cmbCcd2Connection;

        // 超时与重连页
        private NumericUpDown _numHeartbeatPeriod;
        private NumericUpDown _numCaptureTimeout;
        private NumericUpDown _numResultAckTimeout;
        private NumericUpDown _numReconnectBase;
        private NumericUpDown _numReconnectMax;

        // 视觉模拟页
        private NumericUpDown _numSimMinMs;
        private NumericUpDown _numSimMaxMs;
        private NumericUpDown _numSimNgRate;

        // 数据与系统页
        private Label _lblRecordInfo;
        private Button _btnClearRecords;
        private Button _btnClearLogs;
        private Button _btnOpenDataDir;
        private CheckBox _chkAutoStart;

        private Button _btnSave;
        private Button _btnCancel;

        /// <summary>初始化全部界面元素（窗体设计器维护区，勿手工修改结构）。</summary>
        private void InitializeComponent()
        {
            Text = "高级设置";
            Font = new Font("微软雅黑", 9F);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(620, 560);
            BackColor = UiTheme.Background;

            _tab = new TabControl();
            _tab.Location = new Point(12, 12);
            _tab.Size = new Size(596, 474);
            Controls.Add(_tab);

            _btnSave = new Button();
            _btnSave.Text = "保存";
            _btnSave.Size = new Size(96, 32);
            _btnSave.Location = new Point(392, 502);
            UiTheme.StylePrimaryButton(_btnSave);
            _btnSave.Click += OnSaveClick;
            Controls.Add(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = "取消";
            _btnCancel.Size = new Size(96, 32);
            _btnCancel.Location = new Point(500, 502);
            UiTheme.StyleButton(_btnCancel);
            _btnCancel.Click += OnCancelClick;
            Controls.Add(_btnCancel);
        }

        /// <summary>通讯连接管理页：连接列表 + 参数编辑 + 测试连接。</summary>
        private TabPage BuildConnectionsPage()
        {
            TabPage page = new TabPage("通讯连接");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            _lstConnections = new ListBox();
            _lstConnections.SetBounds(10, 10, 180, 300);
            _lstConnections.Font = new Font("微软雅黑", 9F);
            _lstConnections.SelectedIndexChanged += OnConnSelected;
            page.Controls.Add(_lstConnections);

            _btnConnAdd = new Button();
            _btnConnAdd.Text = "添加";
            _btnConnAdd.SetBounds(10, 318, 85, 28);
            UiTheme.StyleButton(_btnConnAdd);
            _btnConnAdd.Click += OnConnAddClick;
            page.Controls.Add(_btnConnAdd);

            _btnConnDelete = new Button();
            _btnConnDelete.Text = "删除";
            _btnConnDelete.SetBounds(105, 318, 85, 28);
            UiTheme.StyleDangerButton(_btnConnDelete);
            _btnConnDelete.Click += OnConnDeleteClick;
            page.Controls.Add(_btnConnDelete);

            GroupBox group = new GroupBox();
            group.Text = "连接参数";
            group.SetBounds(200, 6, 366, 380);
            UiTheme.StyleGroup(group);
            page.Controls.Add(group);

            Label lblName = new Label();
            lblName.Text = "连接名称";
            lblName.SetBounds(16, 30, 80, 16);
            group.Controls.Add(lblName);

            _txtConnName = new TextBox();
            _txtConnName.SetBounds(102, 26, 150, 22);
            _txtConnName.TextChanged += OnConnEditorChanged;
            group.Controls.Add(_txtConnName);

            Label lblProtocol = new Label();
            lblProtocol.Text = "协议";
            lblProtocol.SetBounds(16, 62, 80, 16);
            group.Controls.Add(lblProtocol);

            _cmbConnProtocol = new ComboBox();
            _cmbConnProtocol.SetBounds(102, 58, 180, 22);
            _cmbConnProtocol.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbConnProtocol.Items.AddRange(VisionX.Core.PlcProtocols.All);
            _cmbConnProtocol.SelectedIndexChanged += OnConnEditorChanged;
            group.Controls.Add(_cmbConnProtocol);

            _chkConnEnabled = new CheckBox();
            _chkConnEnabled.Text = "启用本连接";
            _chkConnEnabled.SetBounds(102, 92, 110, 22);
            _chkConnEnabled.CheckedChanged += OnConnEditorChanged;
            group.Controls.Add(_chkConnEnabled);

            _chkConnSim = new CheckBox();
            _chkConnSim.Text = "仿真模式（无 PLC 联调）";
            _chkConnSim.SetBounds(216, 92, 140, 22);
            _chkConnSim.CheckedChanged += OnConnEditorChanged;
            group.Controls.Add(_chkConnSim);

            Label lblIp = new Label();
            lblIp.Text = "PLC IP 地址";
            lblIp.SetBounds(16, 126, 80, 16);
            group.Controls.Add(lblIp);

            _txtConnIp = new TextBox();
            _txtConnIp.SetBounds(102, 122, 120, 22);
            _txtConnIp.TextChanged += OnConnEditorChanged;
            group.Controls.Add(_txtConnIp);

            Label lblPort = new Label();
            lblPort.Text = "端口";
            lblPort.SetBounds(234, 126, 36, 16);
            group.Controls.Add(lblPort);

            _numConnPort = new NumericUpDown();
            _numConnPort.SetBounds(276, 122, 70, 22);
            _numConnPort.Minimum = 1;
            _numConnPort.Maximum = 65535;
            _numConnPort.ValueChanged += OnConnEditorChanged;
            group.Controls.Add(_numConnPort);

            Label lblPoll = new Label();
            lblPoll.Text = "轮询周期 (ms)";
            lblPoll.SetBounds(16, 158, 90, 16);
            group.Controls.Add(lblPoll);

            _numConnPoll = new NumericUpDown();
            _numConnPoll.SetBounds(112, 154, 70, 22);
            _numConnPoll.Minimum = 20;
            _numConnPoll.Maximum = 1000;
            _numConnPoll.ValueChanged += OnConnEditorChanged;
            group.Controls.Add(_numConnPoll);

            Label lblLocalNode = new Label();
            lblLocalNode.Text = "本地节点号(0=自动)";
            lblLocalNode.SetBounds(16, 190, 130, 16);
            group.Controls.Add(lblLocalNode);

            _numConnLocalNode = new NumericUpDown();
            _numConnLocalNode.SetBounds(150, 186, 70, 22);
            _numConnLocalNode.Minimum = 0;
            _numConnLocalNode.Maximum = 254;
            _numConnLocalNode.ValueChanged += OnConnEditorChanged;
            group.Controls.Add(_numConnLocalNode);

            Label lblPlcNode = new Label();
            lblPlcNode.Text = "PLC 节点号";
            lblPlcNode.SetBounds(16, 222, 90, 16);
            group.Controls.Add(lblPlcNode);

            _numConnPlcNode = new NumericUpDown();
            _numConnPlcNode.SetBounds(112, 218, 70, 22);
            _numConnPlcNode.Minimum = 0;
            _numConnPlcNode.Maximum = 254;
            _numConnPlcNode.ValueChanged += OnConnEditorChanged;
            group.Controls.Add(_numConnPlcNode);

            _chkConnSnSwap = new CheckBox();
            _chkConnSnSwap.Text = "SN 首字符高字节";
            _chkConnSnSwap.SetBounds(200, 218, 150, 22);
            _chkConnSnSwap.CheckedChanged += OnConnEditorChanged;
            group.Controls.Add(_chkConnSnSwap);

            _btnTestConn = new Button();
            _btnTestConn.Text = "测试连接";
            _btnTestConn.SetBounds(16, 254, 110, 28);
            UiTheme.StyleButton(_btnTestConn);
            _btnTestConn.Click += OnTestConnClick;
            group.Controls.Add(_btnTestConn);

            _lblTestConn = new Label();
            _lblTestConn.SetBounds(16, 288, 334, 34);
            _lblTestConn.Text = "";
            _lblTestConn.ForeColor = UiTheme.SecondaryText;
            _lblTestConn.Font = new Font("微软雅黑", 8F);
            group.Controls.Add(_lblTestConn);

            Label lblNote = new Label();
            lblNote.Text = "说明：节点号仅欧姆龙 FINS 使用（本地节点 0=自动分配，PLC 节点=IP 末段，握手后自动校正）。\r\nSN 读出两两颠倒（如 1234→2143）时切换“SN 首字符高字节”（基恩士勾选、欧姆龙不勾）。\r\n相机在“相机分配”页选择使用哪一条连接。";
            lblNote.SetBounds(16, 322, 334, 52);
            lblNote.ForeColor = UiTheme.SecondaryText;
            lblNote.Font = new Font("微软雅黑", 8F);
            group.Controls.Add(lblNote);
            return page;
        }

        /// <summary>相机分配页：每台相机选择一条通讯连接。</summary>
        private TabPage BuildCamerasPage()
        {
            TabPage page = new TabPage("相机分配");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            GroupBox groupCcd1 = new GroupBox();
            groupCcd1.Text = "CCD1";
            groupCcd1.SetBounds(6, 6, 566, 90);
            UiTheme.StyleGroup(groupCcd1);
            page.Controls.Add(groupCcd1);

            _chkCcd1Enabled = new CheckBox();
            _chkCcd1Enabled.Text = "启用";
            _chkCcd1Enabled.SetBounds(20, 34, 70, 22);
            groupCcd1.Controls.Add(_chkCcd1Enabled);

            Label lblCcd1Conn = new Label();
            lblCcd1Conn.Text = "通讯连接";
            lblCcd1Conn.SetBounds(110, 38, 70, 16);
            groupCcd1.Controls.Add(lblCcd1Conn);

            _cmbCcd1Connection = new ComboBox();
            _cmbCcd1Connection.SetBounds(186, 32, 240, 22);
            _cmbCcd1Connection.DropDownStyle = ComboBoxStyle.DropDownList;
            groupCcd1.Controls.Add(_cmbCcd1Connection);

            GroupBox groupCcd2 = new GroupBox();
            groupCcd2.Text = "CCD2";
            groupCcd2.SetBounds(6, 106, 566, 90);
            UiTheme.StyleGroup(groupCcd2);
            page.Controls.Add(groupCcd2);

            _chkCcd2Enabled = new CheckBox();
            _chkCcd2Enabled.Text = "启用";
            _chkCcd2Enabled.SetBounds(20, 34, 70, 22);
            groupCcd2.Controls.Add(_chkCcd2Enabled);

            Label lblCcd2Conn = new Label();
            lblCcd2Conn.Text = "通讯连接";
            lblCcd2Conn.SetBounds(110, 38, 70, 16);
            groupCcd2.Controls.Add(lblCcd2Conn);

            _cmbCcd2Connection = new ComboBox();
            _cmbCcd2Connection.SetBounds(186, 32, 240, 22);
            _cmbCcd2Connection.DropDownStyle = ComboBoxStyle.DropDownList;
            groupCcd2.Controls.Add(_cmbCcd2Connection);

            Label lblNote = new Label();
            lblNote.Text = "说明：相机（检测项目）通过“通讯连接”与 PLC 交互；可在“通讯连接”页创建多条连接（基恩士 KV 上位链路 / 欧姆龙 FINS/TCP），\r\n不同相机可选择不同连接。连接成功后，主界面底部状态栏显示对应 CCD 的连接状态。";
            lblNote.SetBounds(16, 210, 540, 44);
            lblNote.ForeColor = UiTheme.SecondaryText;
            lblNote.Font = new Font("微软雅黑", 8F);
            page.Controls.Add(lblNote);
            return page;
        }

        private TabPage BuildTimeoutPage()
        {
            TabPage page = new TabPage("超时与重连");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            GroupBox group = new GroupBox();
            group.Text = "心跳与超时保护";
            group.SetBounds(6, 6, 566, 230);
            UiTheme.StyleGroup(group);
            page.Controls.Add(group);

            _numHeartbeatPeriod = CreateNum(group, 20, 32, "心跳翻转周期 (ms)", 100, 5000);
            _numCaptureTimeout = CreateNum(group, 20, 68, "视觉处理超时 (ms)", 500, 60000);
            _numResultAckTimeout = CreateNum(group, 20, 104, "触发复位等待超时 (ms)", 100, 30000);
            _numReconnectBase = CreateNum(group, 300, 32, "重连退避基准 (ms)", 100, 10000);
            _numReconnectMax = CreateNum(group, 300, 68, "重连退避上限 (ms)", 1000, 300000);

            Label lblHeartbeatNote = new Label();
            lblHeartbeatNote.Text = "心跳由上位机按周期写 1/0 翻转，PLC 侧监视跳变并自行判定心跳报警。";
            lblHeartbeatNote.SetBounds(300, 104, 250, 34);
            lblHeartbeatNote.ForeColor = UiTheme.SecondaryText;
            lblHeartbeatNote.Font = new Font("微软雅黑", 8F);
            group.Controls.Add(lblHeartbeatNote);
            return page;
        }

        private TabPage BuildSimPage()
        {
            TabPage page = new TabPage("视觉模拟");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            GroupBox group = new GroupBox();
            group.Text = "模拟视觉引擎参数";
            group.SetBounds(6, 6, 566, 160);
            UiTheme.StyleGroup(group);
            page.Controls.Add(group);

            _numSimMinMs = CreateNum(group, 20, 32, "推理耗时下限 (ms)", 1, 10000);
            _numSimMaxMs = CreateNum(group, 20, 68, "推理耗时上限 (ms)", 1, 60000);
            _numSimNgRate = CreateNum(group, 20, 104, "模拟 NG 率 (%)", 0, 100);
            return page;
        }

        private TabPage BuildDataPage()
        {
            TabPage page = new TabPage("数据与系统");
            page.BackColor = UiTheme.Background;
            page.Padding = new Padding(10);

            GroupBox groupData = new GroupBox();
            groupData.Text = "数据管理";
            groupData.SetBounds(6, 6, 566, 130);
            UiTheme.StyleGroup(groupData);
            page.Controls.Add(groupData);

            _lblRecordInfo = new Label();
            _lblRecordInfo.Text = "统计中…";
            _lblRecordInfo.SetBounds(20, 32, 520, 18);
            _lblRecordInfo.ForeColor = UiTheme.SecondaryText;
            groupData.Controls.Add(_lblRecordInfo);

            _btnClearRecords = new Button();
            _btnClearRecords.Text = "清空检测记录";
            _btnClearRecords.SetBounds(20, 66, 110, 30);
            UiTheme.StyleDangerButton(_btnClearRecords);
            _btnClearRecords.Click += OnClearRecordsClick;
            groupData.Controls.Add(_btnClearRecords);

            _btnClearLogs = new Button();
            _btnClearLogs.Text = "清空运行日志";
            _btnClearLogs.SetBounds(140, 66, 110, 30);
            UiTheme.StyleDangerButton(_btnClearLogs);
            _btnClearLogs.Click += OnClearLogsClick;
            groupData.Controls.Add(_btnClearLogs);

            _btnOpenDataDir = new Button();
            _btnOpenDataDir.Text = "打开数据目录";
            _btnOpenDataDir.SetBounds(260, 66, 110, 30);
            UiTheme.StyleButton(_btnOpenDataDir);
            _btnOpenDataDir.Click += OnOpenDataDirClick;
            groupData.Controls.Add(_btnOpenDataDir);

            GroupBox groupSys = new GroupBox();
            groupSys.Text = "系统";
            groupSys.SetBounds(6, 148, 566, 90);
            UiTheme.StyleGroup(groupSys);
            page.Controls.Add(groupSys);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = "开机自动启动";
            _chkAutoStart.SetBounds(20, 32, 200, 22);
            groupSys.Controls.Add(_chkAutoStart);
            return page;
        }

        private NumericUpDown CreateNum(Control parent, int x, int y, string label, int min, int max)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 3, 140, 16);
            lbl.ForeColor = UiTheme.PrimaryText;
            parent.Controls.Add(lbl);

            NumericUpDown num = new NumericUpDown();
            num.SetBounds(x + 150, y, 90, 22);
            num.Minimum = min;
            num.Maximum = max;
            parent.Controls.Add(num);
            return num;
        }
    }
}
