using System.Drawing;
using System.Windows.Forms;
using VisionX.UI.Controls;

namespace VisionX.UI
{
    partial class MainForm
    {
        // ---------------- 控件字段（设计器维护） ----------------
        private Panel _headerPanel;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private LedIndicator _ledRunState;
        private Label _lblRunState;
        private Button _btnStart;
        private Button _btnStop;
        private Button _btnSettings;
        private ChannelStatusCard _cardCcd1;
        private ChannelStatusCard _cardCcd2;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusCcd1;
        private ToolStripStatusLabel _statusCcd2;
        private Panel _resultPanel;
        private Label _lblResultTitle;
        private Label _lblResultBig;
        private Label _lblResultDesc;
        private Label _lblResultMeta;
        private TabControl _tabMain;
        private TabPage _tabRecords;
        private TabPage _tabLogs;
        private TabPage _tabAddressMap;
        private DataGridView _gridRecords;
        private ListBox _listLogs;
        private DataGridView _gridAddressMap;
        private Timer _uiTimer;

        /// <summary>初始化全部界面元素（窗体设计器维护区，勿手工修改结构）。</summary>
        private void InitializeComponent()
        {
            // ---------------- 窗体 ----------------
            Text = "VisionX 视觉检测上位机";
            Font = new Font("微软雅黑", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1210, 790);
            Size = new Size(1210, 790);
            BackColor = UiTheme.Background;

            // ---------------- 顶栏 ----------------
            _headerPanel = new Panel();
            _headerPanel.Dock = DockStyle.Top;
            _headerPanel.Height = 56;
            _headerPanel.BackColor = UiTheme.HeaderBack;
            Controls.Add(_headerPanel);

            _lblTitle = new Label();
            _lblTitle.Text = "VisionX 视觉检测上位机";
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(16, 14);
            _lblTitle.Font = new Font("微软雅黑", 13F, FontStyle.Bold);
            _lblTitle.ForeColor = UiTheme.PrimaryText;
            _headerPanel.Controls.Add(_lblTitle);

            _lblSubtitle = new Label();
            _lblSubtitle.Text = "基恩士 KV 上位链路 + 欧姆龙 FINS/TCP 双通道直连";
            _lblSubtitle.AutoSize = true;
            _lblSubtitle.Location = new Point(300, 20);
            _lblSubtitle.Font = new Font("微软雅黑", 8.25F);
            _lblSubtitle.ForeColor = UiTheme.SecondaryText;
            _headerPanel.Controls.Add(_lblSubtitle);

            _ledRunState = new LedIndicator();
            _ledRunState.Location = new Point(760, 23);
            _ledRunState.Size = new Size(18, 12);
            _ledRunState.OnColor = UiTheme.OkGreen;
            _headerPanel.Controls.Add(_ledRunState);

            _lblRunState = new Label();
            _lblRunState.Text = "通讯停止";
            _lblRunState.AutoSize = true;
            _lblRunState.Location = new Point(784, 19);
            _lblRunState.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            _lblRunState.ForeColor = UiTheme.SecondaryText;
            _headerPanel.Controls.Add(_lblRunState);

            _btnStart = new Button();
            _btnStart.Text = "启动通讯";
            _btnStart.Size = new Size(96, 32);
            _btnStart.Location = new Point(874, 12);
            _btnStart.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            UiTheme.StylePrimaryButton(_btnStart);
            _btnStart.Click += OnStartClick;
            _headerPanel.Controls.Add(_btnStart);

            _btnStop = new Button();
            _btnStop.Text = "停止通讯";
            _btnStop.Size = new Size(96, 32);
            _btnStop.Location = new Point(980, 12);
            _btnStop.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            UiTheme.StyleButton(_btnStop);
            _btnStop.Enabled = false;
            _btnStop.Click += OnStopClick;
            _headerPanel.Controls.Add(_btnStop);

            _btnSettings = new Button();
            _btnSettings.Text = "高级设置";
            _btnSettings.Size = new Size(96, 32);
            _btnSettings.Location = new Point(1086, 12);
            _btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            UiTheme.StyleButton(_btnSettings);
            _btnSettings.Click += OnSettingsClick;
            _headerPanel.Controls.Add(_btnSettings);

            // ---------------- 相机卡片（CCD1 / CCD2） ----------------
            _cardCcd1 = new ChannelStatusCard();
            _cardCcd1.Location = new Point(12, 68);
            _cardCcd1.ManualTriggerRequested += OnManualTriggerCcd1;
            Controls.Add(_cardCcd1);

            _cardCcd2 = new ChannelStatusCard();
            _cardCcd2.Location = new Point(600, 68);
            _cardCcd2.ManualTriggerRequested += OnManualTriggerCcd2;
            Controls.Add(_cardCcd2);

            // ---------------- 最近结果 ----------------
            _resultPanel = new Panel();
            _resultPanel.Location = new Point(12, 286);
            _resultPanel.Size = new Size(1166, 96);
            _resultPanel.BackColor = UiTheme.CardBack;
            _resultPanel.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(_resultPanel);

            _lblResultTitle = new Label();
            _lblResultTitle.Text = "最近检测结果";
            _lblResultTitle.AutoSize = true;
            _lblResultTitle.Location = new Point(14, 10);
            _lblResultTitle.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            _lblResultTitle.ForeColor = UiTheme.SecondaryText;
            _resultPanel.Controls.Add(_lblResultTitle);

            _lblResultBig = new Label();
            _lblResultBig.Text = "--";
            _lblResultBig.AutoSize = true;
            _lblResultBig.Location = new Point(150, 28);
            _lblResultBig.Font = new Font("微软雅黑", 26F, FontStyle.Bold);
            _lblResultBig.ForeColor = UiTheme.SecondaryText;
            _resultPanel.Controls.Add(_lblResultBig);

            _lblResultDesc = new Label();
            _lblResultDesc.Text = "";
            _lblResultDesc.AutoSize = true;
            _lblResultDesc.Location = new Point(290, 44);
            _lblResultDesc.Font = new Font("微软雅黑", 12F, FontStyle.Bold);
            _lblResultDesc.ForeColor = UiTheme.PrimaryText;
            _resultPanel.Controls.Add(_lblResultDesc);

            _lblResultMeta = new Label();
            _lblResultMeta.Text = "";
            _lblResultMeta.AutoSize = true;
            _lblResultMeta.Location = new Point(720, 46);
            _lblResultMeta.Font = new Font("微软雅黑", 9F);
            _lblResultMeta.ForeColor = UiTheme.SecondaryText;
            _resultPanel.Controls.Add(_lblResultMeta);

            // ---------------- 记录 / 日志 / 地址映射 ----------------
            _tabMain = new TabControl();
            _tabMain.Location = new Point(12, 392);
            _tabMain.Size = new Size(1166, 322);
            Controls.Add(_tabMain);
            _tabMain.BringToFront();

            // ---------------- 底部状态栏：各 CCD 连接状态 ----------------
            _statusStrip = new StatusStrip();
            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.BackColor = UiTheme.HeaderBack;
            _statusStrip.SizingGrip = false;

            _statusCcd1 = new ToolStripStatusLabel();
            _statusCcd1.Text = "CCD1：未启动";
            _statusCcd1.Font = new Font("微软雅黑", 8.25F);
            _statusCcd1.ForeColor = UiTheme.SecondaryText;
            _statusStrip.Items.Add(_statusCcd1);

            ToolStripStatusLabel separator = new ToolStripStatusLabel();
            separator.Text = "｜";
            separator.ForeColor = UiTheme.SecondaryText;
            _statusStrip.Items.Add(separator);

            _statusCcd2 = new ToolStripStatusLabel();
            _statusCcd2.Text = "CCD2：未启动";
            _statusCcd2.Font = new Font("微软雅黑", 8.25F);
            _statusCcd2.ForeColor = UiTheme.SecondaryText;
            _statusStrip.Items.Add(_statusCcd2);

            Controls.Add(_statusStrip);
            _statusStrip.BringToFront();

            _tabRecords = new TabPage("检测记录");
            _tabRecords.BackColor = UiTheme.Background;
            _tabMain.TabPages.Add(_tabRecords);

            _gridRecords = new DataGridView();
            _gridRecords.Dock = DockStyle.Fill;
            UiTheme.StyleDataGrid(_gridRecords);
            _gridRecords.ColumnHeadersHeight = 30;
            _gridRecords.Columns.Add("ColTime", "时间");
            _gridRecords.Columns.Add("ColChannel", "通道");
            _gridRecords.Columns.Add("ColCounter", "拍照序号");
            _gridRecords.Columns.Add("ColCode", "结果码");
            _gridRecords.Columns.Add("ColDesc", "结果说明");
            _gridRecords.Columns.Add("ColMs", "耗时(ms)");
            _gridRecords.Columns.Add("ColDone", "完成");
            _gridRecords.Columns["ColTime"].FillWeight = 16;
            _gridRecords.Columns["ColChannel"].FillWeight = 12;
            _gridRecords.Columns["ColCounter"].FillWeight = 9;
            _gridRecords.Columns["ColCode"].FillWeight = 8;
            _gridRecords.Columns["ColDesc"].FillWeight = 30;
            _gridRecords.Columns["ColMs"].FillWeight = 10;
            _gridRecords.Columns["ColDone"].FillWeight = 8;
            _tabRecords.Controls.Add(_gridRecords);

            _tabLogs = new TabPage("运行日志");
            _tabLogs.BackColor = UiTheme.Background;
            _tabMain.TabPages.Add(_tabLogs);

            _listLogs = new ListBox();
            _listLogs.Dock = DockStyle.Fill;
            _listLogs.Font = new Font("Consolas", 8.5F);
            _listLogs.BackColor = Color.White;
            _listLogs.BorderStyle = BorderStyle.None;
            _listLogs.DrawMode = DrawMode.OwnerDrawFixed;
            _listLogs.ItemHeight = 16;
            _listLogs.DrawItem += OnLogDrawItem;
            _tabLogs.Controls.Add(_listLogs);

            _tabAddressMap = new TabPage("PLC 地址映射");
            _tabAddressMap.BackColor = UiTheme.Background;
            _tabMain.TabPages.Add(_tabAddressMap);

            _gridAddressMap = new DataGridView();
            _gridAddressMap.Dock = DockStyle.Fill;
            UiTheme.StyleDataGrid(_gridAddressMap);
            _gridAddressMap.ColumnHeadersHeight = 30;
            _gridAddressMap.Columns.Add("ColMapChannel", "通道");
            _gridAddressMap.Columns.Add("ColMapDirection", "方向");
            _gridAddressMap.Columns.Add("ColMapAddress", "地址");
            _gridAddressMap.Columns.Add("ColMapSignal", "信号");
            _gridAddressMap.Columns.Add("ColMapNote", "说明");
            _gridAddressMap.Columns["ColMapChannel"].FillWeight = 14;
            _gridAddressMap.Columns["ColMapDirection"].FillWeight = 12;
            _gridAddressMap.Columns["ColMapAddress"].FillWeight = 14;
            _gridAddressMap.Columns["ColMapSignal"].FillWeight = 20;
            _gridAddressMap.Columns["ColMapNote"].FillWeight = 40;
            _tabAddressMap.Controls.Add(_gridAddressMap);

            // ---------------- UI 刷新定时器 ----------------
            _uiTimer = new Timer();
            _uiTimer.Interval = 200;
            _uiTimer.Tick += OnUiTimerTick;
        }

    }
}
