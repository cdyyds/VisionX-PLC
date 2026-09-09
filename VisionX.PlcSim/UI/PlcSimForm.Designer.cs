using System.Drawing;
using System.Windows.Forms;

namespace VisionX.PlcSim.UI
{
    partial class PlcSimForm
    {

        /// <summary>初始化全部界面元素（窗体设计器维护区，勿手工修改结构）。</summary>
        private void InitializeComponent()
        {
            this.panelRight = new System.Windows.Forms.Panel();
            this.grpLog = new System.Windows.Forms.GroupBox();
            this._txtLog = new System.Windows.Forms.TextBox();
            this.grpData = new System.Windows.Forms.GroupBox();
            this.lblResultCaption = new System.Windows.Forms.Label();
            this._lblLastResult = new System.Windows.Forms.Label();
            this.lblStatCaption = new System.Windows.Forms.Label();
            this._lblStatTrigger = new System.Windows.Forms.Label();
            this._lblStatCompleted = new System.Windows.Forms.Label();
            this._lblStatOk = new System.Windows.Forms.Label();
            this._lblStatNg = new System.Windows.Forms.Label();
            this.panelLeft = new System.Windows.Forms.Panel();
            this.grpControl = new System.Windows.Forms.GroupBox();
            this._btnTrigger = new System.Windows.Forms.Button();
            this._chkAuto = new System.Windows.Forms.CheckBox();
            this._numInterval = new System.Windows.Forms.NumericUpDown();
            this.lblSeconds = new System.Windows.Forms.Label();
            this.lblNote = new System.Windows.Forms.Label();
            this.grpHostToPlc = new System.Windows.Forms.GroupBox();
            this.lblHostOnline = new System.Windows.Forms.Label();
            this.lblHostHeartbeat = new System.Windows.Forms.Label();
            this.lblHeartMonitor = new System.Windows.Forms.Label();
            this.lblHostCaptureDone = new System.Windows.Forms.Label();
            //this.lblHostDetectionDone = new System.Windows.Forms.Label();
            this.lblHostOk = new System.Windows.Forms.Label();
            this.lblHostNg = new System.Windows.Forms.Label();
            this.lblHostEmpty = new System.Windows.Forms.Label();
            this.lblHostPartCaption = new System.Windows.Forms.Label();
            this._lblHostPartNumber = new System.Windows.Forms.Label();
            this.grpPlcToHost = new System.Windows.Forms.GroupBox();
            this.lblTrigger = new System.Windows.Forms.Label();
            this.lblPhotoCaption = new System.Windows.Forms.Label();
            this._lblPhotoIndex = new System.Windows.Forms.Label();
            this.lblPartCaption = new System.Windows.Forms.Label();
            this._lblPartNumber = new System.Windows.Forms.Label();
            this.lblSnCaption = new System.Windows.Forms.Label();
            this._lblSerialNumber = new System.Windows.Forms.Label();
            this.panelTop = new System.Windows.Forms.Panel();
            this._lblServerState = new System.Windows.Forms.Label();
            this._lblEndpoint = new System.Windows.Forms.Label();
            this._lblClients = new System.Windows.Forms.Label();
            this._btnSettings = new System.Windows.Forms.Button();
            this._btnStartStop = new System.Windows.Forms.Button();
            this.separator = new System.Windows.Forms.Panel();
            this._ledHostOnline = new VisionX.PlcSim.UI.LedLight();
            this._ledHostHeartbeat = new VisionX.PlcSim.UI.LedLight();
            this._ledHeartMonitor = new VisionX.PlcSim.UI.LedLight();
            this._ledHostCaptureDone = new VisionX.PlcSim.UI.LedLight();
            //this._ledHostDetectionDone = new VisionX.PlcSim.UI.LedLight();
            this._ledHostOk = new VisionX.PlcSim.UI.LedLight();
            this._ledHostNg = new VisionX.PlcSim.UI.LedLight();
            this._ledHostEmpty = new VisionX.PlcSim.UI.LedLight();
            this._ledTrigger = new VisionX.PlcSim.UI.LedLight();
            this._ledServer = new VisionX.PlcSim.UI.LedLight();
            this.panelRight.SuspendLayout();
            this.grpLog.SuspendLayout();
            this.grpData.SuspendLayout();
            this.panelLeft.SuspendLayout();
            this.grpControl.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numInterval)).BeginInit();
            this.grpHostToPlc.SuspendLayout();
            this.grpPlcToHost.SuspendLayout();
            this.panelTop.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelRight
            // 
            this.panelRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(245)))), ((int)(((byte)(247)))));
            this.panelRight.Controls.Add(this.grpLog);
            this.panelRight.Controls.Add(this.grpData);
            this.panelRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelRight.Location = new System.Drawing.Point(392, 58);
            this.panelRight.Name = "panelRight";
            this.panelRight.Padding = new System.Windows.Forms.Padding(4, 10, 10, 10);
            this.panelRight.Size = new System.Drawing.Size(612, 623);
            this.panelRight.TabIndex = 0;
            // 
            // grpLog
            // 
            this.grpLog.Controls.Add(this._txtLog);
            this.grpLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpLog.Location = new System.Drawing.Point(4, 140);
            this.grpLog.Name = "grpLog";
            this.grpLog.Size = new System.Drawing.Size(598, 473);
            this.grpLog.TabIndex = 0;
            this.grpLog.TabStop = false;
            this.grpLog.Text = "信号日志";
            // 
            // _txtLog
            // 
            this._txtLog.BackColor = System.Drawing.Color.White;
            this._txtLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this._txtLog.Font = new System.Drawing.Font("Consolas", 9F);
            this._txtLog.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._txtLog.Location = new System.Drawing.Point(3, 19);
            this._txtLog.Multiline = true;
            this._txtLog.Name = "_txtLog";
            this._txtLog.ReadOnly = true;
            this._txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this._txtLog.Size = new System.Drawing.Size(592, 451);
            this._txtLog.TabIndex = 0;
            // 
            // grpData
            // 
            this.grpData.Controls.Add(this.lblResultCaption);
            this.grpData.Controls.Add(this._lblLastResult);
            this.grpData.Controls.Add(this.lblStatCaption);
            this.grpData.Controls.Add(this._lblStatTrigger);
            this.grpData.Controls.Add(this._lblStatCompleted);
            this.grpData.Controls.Add(this._lblStatOk);
            this.grpData.Controls.Add(this._lblStatNg);
            this.grpData.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpData.Location = new System.Drawing.Point(4, 10);
            this.grpData.Name = "grpData";
            this.grpData.Size = new System.Drawing.Size(598, 130);
            this.grpData.TabIndex = 1;
            this.grpData.TabStop = false;
            this.grpData.Text = "最近结果与统计";
            // 
            // lblResultCaption
            // 
            this.lblResultCaption.AutoSize = true;
            this.lblResultCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblResultCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblResultCaption.Location = new System.Drawing.Point(16, 28);
            this.lblResultCaption.Name = "lblResultCaption";
            this.lblResultCaption.Size = new System.Drawing.Size(51, 16);
            this.lblResultCaption.TabIndex = 0;
            this.lblResultCaption.Text = "最近读取";
            // 
            // _lblLastResult
            // 
            this._lblLastResult.AutoSize = true;
            this._lblLastResult.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblLastResult.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblLastResult.Location = new System.Drawing.Point(90, 26);
            this._lblLastResult.Name = "_lblLastResult";
            this._lblLastResult.Size = new System.Drawing.Size(21, 17);
            this._lblLastResult.TabIndex = 1;
            this._lblLastResult.Text = "—";
            // 
            // lblStatCaption
            // 
            this.lblStatCaption.AutoSize = true;
            this.lblStatCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblStatCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblStatCaption.Location = new System.Drawing.Point(16, 62);
            this.lblStatCaption.Name = "lblStatCaption";
            this.lblStatCaption.Size = new System.Drawing.Size(29, 16);
            this.lblStatCaption.TabIndex = 2;
            this.lblStatCaption.Text = "统计";
            // 
            // _lblStatTrigger
            // 
            this._lblStatTrigger.AutoSize = true;
            this._lblStatTrigger.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblStatTrigger.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblStatTrigger.Location = new System.Drawing.Point(16, 84);
            this._lblStatTrigger.Name = "_lblStatTrigger";
            this._lblStatTrigger.Size = new System.Drawing.Size(43, 17);
            this._lblStatTrigger.TabIndex = 3;
            this._lblStatTrigger.Text = "触发 0";
            // 
            // _lblStatCompleted
            // 
            this._lblStatCompleted.AutoSize = true;
            this._lblStatCompleted.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblStatCompleted.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblStatCompleted.Location = new System.Drawing.Point(110, 84);
            this._lblStatCompleted.Name = "_lblStatCompleted";
            this._lblStatCompleted.Size = new System.Drawing.Size(43, 17);
            this._lblStatCompleted.TabIndex = 4;
            this._lblStatCompleted.Text = "完成 0";
            // 
            // _lblStatOk
            // 
            this._lblStatOk.AutoSize = true;
            this._lblStatOk.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblStatOk.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblStatOk.Location = new System.Drawing.Point(204, 84);
            this._lblStatOk.Name = "_lblStatOk";
            this._lblStatOk.Size = new System.Drawing.Size(37, 17);
            this._lblStatOk.TabIndex = 5;
            this._lblStatOk.Text = "OK 0";
            // 
            // _lblStatNg
            // 
            this._lblStatNg.AutoSize = true;
            this._lblStatNg.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblStatNg.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblStatNg.Location = new System.Drawing.Point(272, 84);
            this._lblStatNg.Name = "_lblStatNg";
            this._lblStatNg.Size = new System.Drawing.Size(38, 17);
            this._lblStatNg.TabIndex = 6;
            this._lblStatNg.Text = "NG 0";
            // 
            // panelLeft
            // 
            this.panelLeft.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(245)))), ((int)(((byte)(247)))));
            this.panelLeft.Controls.Add(this.grpControl);
            this.panelLeft.Controls.Add(this.grpHostToPlc);
            this.panelLeft.Controls.Add(this.grpPlcToHost);
            this.panelLeft.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelLeft.Location = new System.Drawing.Point(0, 58);
            this.panelLeft.Name = "panelLeft";
            this.panelLeft.Padding = new System.Windows.Forms.Padding(10, 10, 4, 10);
            this.panelLeft.Size = new System.Drawing.Size(392, 623);
            this.panelLeft.TabIndex = 1;
            // 
            // grpControl
            // 
            this.grpControl.Controls.Add(this._btnTrigger);
            this.grpControl.Controls.Add(this._chkAuto);
            this.grpControl.Controls.Add(this._numInterval);
            this.grpControl.Controls.Add(this.lblSeconds);
            this.grpControl.Controls.Add(this.lblNote);
            this.grpControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpControl.Location = new System.Drawing.Point(10, 390);
            this.grpControl.Name = "grpControl";
            this.grpControl.Size = new System.Drawing.Size(378, 223);
            this.grpControl.TabIndex = 0;
            this.grpControl.TabStop = false;
            this.grpControl.Text = "PLC 行为控制";
            // 
            // _btnTrigger
            // 
            this._btnTrigger.Enabled = false;
            this._btnTrigger.Location = new System.Drawing.Point(16, 30);
            this._btnTrigger.Name = "_btnTrigger";
            this._btnTrigger.Size = new System.Drawing.Size(110, 23);
            this._btnTrigger.TabIndex = 0;
            this._btnTrigger.Text = "手动触发";
            this._btnTrigger.Click += new System.EventHandler(this.OnTriggerClick);
            // 
            // _chkAuto
            // 
            this._chkAuto.AutoSize = true;
            this._chkAuto.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._chkAuto.Location = new System.Drawing.Point(16, 76);
            this._chkAuto.Name = "_chkAuto";
            this._chkAuto.Size = new System.Drawing.Size(135, 21);
            this._chkAuto.TabIndex = 1;
            this._chkAuto.Text = "自动循环触发，间隔";
            this._chkAuto.CheckedChanged += new System.EventHandler(this.OnAutoCycleChanged);
            // 
            // _numInterval
            // 
            this._numInterval.DecimalPlaces = 1;
            this._numInterval.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numInterval.Location = new System.Drawing.Point(160, 74);
            this._numInterval.Maximum = new decimal(new int[] {
            60,
            0,
            0,
            0});
            this._numInterval.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numInterval.Name = "_numInterval";
            this._numInterval.Size = new System.Drawing.Size(56, 23);
            this._numInterval.TabIndex = 2;
            this._numInterval.Value = new decimal(new int[] {
            2,
            0,
            0,
            0});
            // 
            // lblSeconds
            // 
            this.lblSeconds.AutoSize = true;
            this.lblSeconds.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblSeconds.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblSeconds.Location = new System.Drawing.Point(222, 78);
            this.lblSeconds.Name = "lblSeconds";
            this.lblSeconds.Size = new System.Drawing.Size(20, 17);
            this.lblSeconds.TabIndex = 3;
            this.lblSeconds.Text = "秒";
            // 
            // lblNote
            // 
            this.lblNote.AutoSize = true;
            this.lblNote.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblNote.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblNote.Location = new System.Drawing.Point(16, 108);
            this.lblNote.Name = "lblNote";
            this.lblNote.Size = new System.Drawing.Size(311, 16);
            this.lblNote.TabIndex = 4;
            this.lblNote.Text = "触发时自动写入 D101 拍照序号、D102 料号、D105~D112 SN";
            // 
            // grpHostToPlc
            // 
            this.grpHostToPlc.Controls.Add(this._ledHostOnline);
            this.grpHostToPlc.Controls.Add(this.lblHostOnline);
            this.grpHostToPlc.Controls.Add(this._ledHostHeartbeat);
            this.grpHostToPlc.Controls.Add(this.lblHostHeartbeat);
            this.grpHostToPlc.Controls.Add(this._ledHeartMonitor);
            this.grpHostToPlc.Controls.Add(this.lblHeartMonitor);
            this.grpHostToPlc.Controls.Add(this._ledHostCaptureDone);
            this.grpHostToPlc.Controls.Add(this.lblHostCaptureDone);
            //this.grpHostToPlc.Controls.Add(this._ledHostDetectionDone);
            //this.grpHostToPlc.Controls.Add(this.lblHostDetectionDone);
            this.grpHostToPlc.Controls.Add(this._ledHostOk);
            this.grpHostToPlc.Controls.Add(this.lblHostOk);
            this.grpHostToPlc.Controls.Add(this._ledHostNg);
            this.grpHostToPlc.Controls.Add(this.lblHostNg);
            this.grpHostToPlc.Controls.Add(this._ledHostEmpty);
            this.grpHostToPlc.Controls.Add(this.lblHostEmpty);
            this.grpHostToPlc.Controls.Add(this.lblHostPartCaption);
            this.grpHostToPlc.Controls.Add(this._lblHostPartNumber);
            this.grpHostToPlc.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpHostToPlc.Location = new System.Drawing.Point(10, 148);
            this.grpHostToPlc.Name = "grpHostToPlc";
            this.grpHostToPlc.Size = new System.Drawing.Size(378, 268);
            this.grpHostToPlc.TabIndex = 1;
            this.grpHostToPlc.TabStop = false;
            this.grpHostToPlc.Text = "状态与输出：上位机 → PLC（D120 / D121）";
            // 
            // lblHostOnline
            // 
            this.lblHostOnline.AutoSize = true;
            this.lblHostOnline.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostOnline.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostOnline.Location = new System.Drawing.Point(38, 25);
            this.lblHostOnline.Name = "lblHostOnline";
            this.lblHostOnline.Size = new System.Drawing.Size(132, 17);
            this.lblHostOnline.TabIndex = 1;
            this.lblHostOnline.Text = "联机/就绪（D120.00）";
            // 
            // lblHostHeartbeat
            // 
            this.lblHostHeartbeat.AutoSize = true;
            this.lblHostHeartbeat.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostHeartbeat.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostHeartbeat.Location = new System.Drawing.Point(38, 51);
            this.lblHostHeartbeat.Name = "lblHostHeartbeat";
            this.lblHostHeartbeat.Size = new System.Drawing.Size(139, 17);
            this.lblHostHeartbeat.TabIndex = 3;
            this.lblHostHeartbeat.Text = "上位机心跳（D120.01）";
            // 
            // lblHeartMonitor
            // 
            this.lblHeartMonitor.AutoSize = true;
            this.lblHeartMonitor.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHeartMonitor.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHeartMonitor.Location = new System.Drawing.Point(38, 77);
            this.lblHeartMonitor.Name = "lblHeartMonitor";
            this.lblHeartMonitor.Size = new System.Drawing.Size(152, 17);
            this.lblHeartMonitor.TabIndex = 5;
            this.lblHeartMonitor.Text = "心跳监视（跳变超时报警）";
            // 
            // lblHostCaptureDone
            // 
            this.lblHostCaptureDone.AutoSize = true;
            this.lblHostCaptureDone.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostCaptureDone.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostCaptureDone.Location = new System.Drawing.Point(38, 103);
            this.lblHostCaptureDone.Name = "lblHostCaptureDone";
            this.lblHostCaptureDone.Size = new System.Drawing.Size(127, 17);
            this.lblHostCaptureDone.TabIndex = 7;
            this.lblHostCaptureDone.Text = "拍照完成（D120.02）";
            //
            // lblHostDetectionDone
            //
            //this.lblHostDetectionDone.AutoSize = true;
            //this.lblHostDetectionDone.Font = new System.Drawing.Font("微软雅黑", 9F);
            //this.lblHostDetectionDone.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            //this.lblHostDetectionDone.Location = new System.Drawing.Point(38, 129);
            //this.lblHostDetectionDone.Name = "lblHostDetectionDone";
            //this.lblHostDetectionDone.Size = new System.Drawing.Size(127, 17);
            //this.lblHostDetectionDone.TabIndex = 17;
            //this.lblHostDetectionDone.Text = "检测完成（D120.06）";
            //
            // lblHostOk
            //
            this.lblHostOk.AutoSize = true;
            this.lblHostOk.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostOk.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostOk.Location = new System.Drawing.Point(38, 155);
            this.lblHostOk.Name = "lblHostOk";
            this.lblHostOk.Size = new System.Drawing.Size(97, 17);
            this.lblHostOk.TabIndex = 9;
            this.lblHostOk.Text = "OK（D120.03）";
            //
            // lblHostNg
            //
            this.lblHostNg.AutoSize = true;
            this.lblHostNg.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostNg.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostNg.Location = new System.Drawing.Point(38, 181);
            this.lblHostNg.Name = "lblHostNg";
            this.lblHostNg.Size = new System.Drawing.Size(98, 17);
            this.lblHostNg.TabIndex = 11;
            this.lblHostNg.Text = "NG（D120.04）";
            //
            // lblHostEmpty
            //
            this.lblHostEmpty.AutoSize = true;
            this.lblHostEmpty.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblHostEmpty.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblHostEmpty.Location = new System.Drawing.Point(38, 207);
            this.lblHostEmpty.Name = "lblHostEmpty";
            this.lblHostEmpty.Size = new System.Drawing.Size(103, 17);
            this.lblHostEmpty.TabIndex = 13;
            this.lblHostEmpty.Text = "空料（D120.05）";
            //
            // lblHostPartCaption
            //
            this.lblHostPartCaption.AutoSize = true;
            this.lblHostPartCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblHostPartCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblHostPartCaption.Location = new System.Drawing.Point(36, 235);
            this.lblHostPartCaption.Name = "lblHostPartCaption";
            this.lblHostPartCaption.Size = new System.Drawing.Size(110, 16);
            this.lblHostPartCaption.TabIndex = 14;
            this.lblHostPartCaption.Text = "上位机料号（D121）";
            // 
            // _lblHostPartNumber
            // 
            this._lblHostPartNumber.AutoSize = true;
            this._lblHostPartNumber.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblHostPartNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblHostPartNumber.Location = new System.Drawing.Point(172, 235);
            this._lblHostPartNumber.Name = "_lblHostPartNumber";
            this._lblHostPartNumber.Size = new System.Drawing.Size(15, 17);
            this._lblHostPartNumber.TabIndex = 15;
            this._lblHostPartNumber.Text = "0";
            // 
            // grpPlcToHost
            // 
            this.grpPlcToHost.Controls.Add(this._ledTrigger);
            this.grpPlcToHost.Controls.Add(this.lblTrigger);
            this.grpPlcToHost.Controls.Add(this.lblPhotoCaption);
            this.grpPlcToHost.Controls.Add(this._lblPhotoIndex);
            this.grpPlcToHost.Controls.Add(this.lblPartCaption);
            this.grpPlcToHost.Controls.Add(this._lblPartNumber);
            this.grpPlcToHost.Controls.Add(this.lblSnCaption);
            this.grpPlcToHost.Controls.Add(this._lblSerialNumber);
            this.grpPlcToHost.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpPlcToHost.Location = new System.Drawing.Point(10, 10);
            this.grpPlcToHost.Name = "grpPlcToHost";
            this.grpPlcToHost.Size = new System.Drawing.Size(378, 138);
            this.grpPlcToHost.TabIndex = 2;
            this.grpPlcToHost.TabStop = false;
            this.grpPlcToHost.Text = "输入：PLC → 上位机（D100 / D101~D112）";
            // 
            // lblTrigger
            // 
            this.lblTrigger.AutoSize = true;
            this.lblTrigger.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.lblTrigger.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this.lblTrigger.Location = new System.Drawing.Point(38, 25);
            this.lblTrigger.Name = "lblTrigger";
            this.lblTrigger.Size = new System.Drawing.Size(103, 17);
            this.lblTrigger.TabIndex = 1;
            this.lblTrigger.Text = "触发（D100.00）";
            // 
            // lblPhotoCaption
            // 
            this.lblPhotoCaption.AutoSize = true;
            this.lblPhotoCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblPhotoCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblPhotoCaption.Location = new System.Drawing.Point(36, 53);
            this.lblPhotoCaption.Name = "lblPhotoCaption";
            this.lblPhotoCaption.Size = new System.Drawing.Size(99, 16);
            this.lblPhotoCaption.TabIndex = 2;
            this.lblPhotoCaption.Text = "拍照序号（D101）";
            // 
            // _lblPhotoIndex
            // 
            this._lblPhotoIndex.AutoSize = true;
            this._lblPhotoIndex.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblPhotoIndex.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblPhotoIndex.Location = new System.Drawing.Point(160, 53);
            this._lblPhotoIndex.Name = "_lblPhotoIndex";
            this._lblPhotoIndex.Size = new System.Drawing.Size(15, 17);
            this._lblPhotoIndex.TabIndex = 3;
            this._lblPhotoIndex.Text = "0";
            // 
            // lblPartCaption
            // 
            this.lblPartCaption.AutoSize = true;
            this.lblPartCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblPartCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblPartCaption.Location = new System.Drawing.Point(36, 79);
            this.lblPartCaption.Name = "lblPartCaption";
            this.lblPartCaption.Size = new System.Drawing.Size(77, 16);
            this.lblPartCaption.TabIndex = 4;
            this.lblPartCaption.Text = "料号（D102）";
            // 
            // _lblPartNumber
            // 
            this._lblPartNumber.AutoSize = true;
            this._lblPartNumber.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblPartNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblPartNumber.Location = new System.Drawing.Point(160, 79);
            this._lblPartNumber.Name = "_lblPartNumber";
            this._lblPartNumber.Size = new System.Drawing.Size(15, 17);
            this._lblPartNumber.TabIndex = 5;
            this._lblPartNumber.Text = "0";
            // 
            // lblSnCaption
            // 
            this.lblSnCaption.AutoSize = true;
            this.lblSnCaption.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this.lblSnCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this.lblSnCaption.Location = new System.Drawing.Point(36, 105);
            this.lblSnCaption.Name = "lblSnCaption";
            this.lblSnCaption.Size = new System.Drawing.Size(104, 16);
            this.lblSnCaption.TabIndex = 6;
            this.lblSnCaption.Text = "SN（D105~D112）";
            // 
            // _lblSerialNumber
            // 
            this._lblSerialNumber.AutoSize = true;
            this._lblSerialNumber.Font = new System.Drawing.Font("微软雅黑", 9F);
            this._lblSerialNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblSerialNumber.Location = new System.Drawing.Point(160, 105);
            this._lblSerialNumber.Name = "_lblSerialNumber";
            this._lblSerialNumber.Size = new System.Drawing.Size(15, 17);
            this._lblSerialNumber.TabIndex = 7;
            this._lblSerialNumber.Text = "0";
            // 
            // panelTop
            // 
            this.panelTop.BackColor = System.Drawing.Color.White;
            this.panelTop.Controls.Add(this._ledServer);
            this.panelTop.Controls.Add(this._lblServerState);
            this.panelTop.Controls.Add(this._lblEndpoint);
            this.panelTop.Controls.Add(this._lblClients);
            this.panelTop.Controls.Add(this._btnSettings);
            this.panelTop.Controls.Add(this._btnStartStop);
            this.panelTop.Controls.Add(this.separator);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            this.panelTop.Size = new System.Drawing.Size(1004, 58);
            this.panelTop.TabIndex = 2;
            // 
            // _lblServerState
            // 
            this._lblServerState.AutoSize = true;
            this._lblServerState.Font = new System.Drawing.Font("微软雅黑", 10.5F, System.Drawing.FontStyle.Bold);
            this._lblServerState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblServerState.Location = new System.Drawing.Point(38, 10);
            this._lblServerState.Name = "_lblServerState";
            this._lblServerState.Size = new System.Drawing.Size(93, 19);
            this._lblServerState.TabIndex = 1;
            this._lblServerState.Text = "服务器已停止";
            // 
            // _lblEndpoint
            // 
            this._lblEndpoint.AutoSize = true;
            this._lblEndpoint.Font = new System.Drawing.Font("微软雅黑", 8.25F);
            this._lblEndpoint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(122)))), ((int)(((byte)(134)))), ((int)(((byte)(148)))));
            this._lblEndpoint.Location = new System.Drawing.Point(40, 33);
            this._lblEndpoint.Name = "_lblEndpoint";
            this._lblEndpoint.Size = new System.Drawing.Size(119, 16);
            this._lblEndpoint.TabIndex = 2;
            this._lblEndpoint.Text = "FINS/TCP 0.0.0.0:9600";
            // 
            // _lblClients
            // 
            this._lblClients.AutoSize = true;
            this._lblClients.Font = new System.Drawing.Font("微软雅黑", 9F, System.Drawing.FontStyle.Bold);
            this._lblClients.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(52)))), ((int)(((byte)(64)))));
            this._lblClients.Location = new System.Drawing.Point(230, 10);
            this._lblClients.Name = "_lblClients";
            this._lblClients.Size = new System.Drawing.Size(63, 17);
            this._lblClients.TabIndex = 3;
            this._lblClients.Text = "客户端：0";
            // 
            // _btnSettings
            // 
            this._btnSettings.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._btnSettings.Location = new System.Drawing.Point(704, 13);
            this._btnSettings.Name = "_btnSettings";
            this._btnSettings.Size = new System.Drawing.Size(92, 23);
            this._btnSettings.TabIndex = 4;
            this._btnSettings.Text = "高级设置";
            this._btnSettings.Click += new System.EventHandler(this.OnSettingsClick);
            // 
            // _btnStartStop
            // 
            this._btnStartStop.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._btnStartStop.Location = new System.Drawing.Point(806, 13);
            this._btnStartStop.Name = "_btnStartStop";
            this._btnStartStop.Size = new System.Drawing.Size(110, 23);
            this._btnStartStop.TabIndex = 5;
            this._btnStartStop.Text = "启动服务器";
            this._btnStartStop.Click += new System.EventHandler(this.OnStartStopClick);
            // 
            // separator
            // 
            this.separator.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(222)))), ((int)(((byte)(228)))));
            this.separator.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.separator.Location = new System.Drawing.Point(12, 57);
            this.separator.Name = "separator";
            this.separator.Size = new System.Drawing.Size(980, 1);
            this.separator.TabIndex = 6;
            // 
            // _ledHostOnline
            // 
            this._ledHostOnline.IsOn = false;
            this._ledHostOnline.Location = new System.Drawing.Point(16, 27);
            this._ledHostOnline.Name = "_ledHostOnline";
            this._ledHostOnline.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostOnline.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(111)))), ((int)(((byte)(178)))));
            this._ledHostOnline.Size = new System.Drawing.Size(14, 14);
            this._ledHostOnline.TabIndex = 0;
            // 
            // _ledHostHeartbeat
            // 
            this._ledHostHeartbeat.IsOn = false;
            this._ledHostHeartbeat.Location = new System.Drawing.Point(16, 53);
            this._ledHostHeartbeat.Name = "_ledHostHeartbeat";
            this._ledHostHeartbeat.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostHeartbeat.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(111)))), ((int)(((byte)(178)))));
            this._ledHostHeartbeat.Size = new System.Drawing.Size(14, 14);
            this._ledHostHeartbeat.TabIndex = 2;
            // 
            // _ledHeartMonitor
            // 
            this._ledHeartMonitor.IsOn = true;
            this._ledHeartMonitor.Location = new System.Drawing.Point(16, 79);
            this._ledHeartMonitor.Name = "_ledHeartMonitor";
            this._ledHeartMonitor.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHeartMonitor.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(153)))), ((int)(((byte)(75)))));
            this._ledHeartMonitor.Size = new System.Drawing.Size(14, 14);
            this._ledHeartMonitor.TabIndex = 4;
            // 
            // _ledHostCaptureDone
            // 
            this._ledHostCaptureDone.IsOn = false;
            this._ledHostCaptureDone.Location = new System.Drawing.Point(16, 105);
            this._ledHostCaptureDone.Name = "_ledHostCaptureDone";
            this._ledHostCaptureDone.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostCaptureDone.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(111)))), ((int)(((byte)(178)))));
            this._ledHostCaptureDone.Size = new System.Drawing.Size(14, 14);
            this._ledHostCaptureDone.TabIndex = 6;
            // 
            // _ledHostOk
            // 
            this._ledHostOk.IsOn = false;
            this._ledHostOk.Location = new System.Drawing.Point(16, 131);
            this._ledHostOk.Name = "_ledHostOk";
            this._ledHostOk.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostOk.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(153)))), ((int)(((byte)(75)))));
            this._ledHostOk.Size = new System.Drawing.Size(14, 14);
            this._ledHostOk.TabIndex = 8;
            // 
            // _ledHostNg
            // 
            this._ledHostNg.IsOn = false;
            this._ledHostNg.Location = new System.Drawing.Point(16, 157);
            this._ledHostNg.Name = "_ledHostNg";
            this._ledHostNg.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostNg.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(64)))), ((int)(((byte)(64)))));
            this._ledHostNg.Size = new System.Drawing.Size(14, 14);
            this._ledHostNg.TabIndex = 10;
            // 
            // _ledHostEmpty
            // 
            this._ledHostEmpty.IsOn = false;
            this._ledHostEmpty.Location = new System.Drawing.Point(16, 183);
            this._ledHostEmpty.Name = "_ledHostEmpty";
            this._ledHostEmpty.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledHostEmpty.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(111)))), ((int)(((byte)(178)))));
            this._ledHostEmpty.Size = new System.Drawing.Size(14, 14);
            this._ledHostEmpty.TabIndex = 12;
            // 
            // _ledTrigger
            // 
            this._ledTrigger.IsOn = false;
            this._ledTrigger.Location = new System.Drawing.Point(16, 27);
            this._ledTrigger.Name = "_ledTrigger";
            this._ledTrigger.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledTrigger.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(111)))), ((int)(((byte)(178)))));
            this._ledTrigger.Size = new System.Drawing.Size(14, 14);
            this._ledTrigger.TabIndex = 0;
            // 
            // _ledServer
            // 
            this._ledServer.IsOn = false;
            this._ledServer.Location = new System.Drawing.Point(16, 22);
            this._ledServer.Name = "_ledServer";
            this._ledServer.OffColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(201)))), ((int)(((byte)(208)))));
            this._ledServer.OnColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(153)))), ((int)(((byte)(75)))));
            this._ledServer.Size = new System.Drawing.Size(14, 14);
            this._ledServer.TabIndex = 0;
            // 
            // PlcSimForm
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(245)))), ((int)(((byte)(247)))));
            this.ClientSize = new System.Drawing.Size(1004, 681);
            this.Controls.Add(this.panelRight);
            this.Controls.Add(this.panelLeft);
            this.Controls.Add(this.panelTop);
            this.Font = new System.Drawing.Font("微软雅黑", 9F);
            this.MinimumSize = new System.Drawing.Size(920, 640);
            this.Name = "PlcSimForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "VisionX PLC 虚拟服务器（欧姆龙 FINS/TCP）";
            this.panelRight.ResumeLayout(false);
            this.grpLog.ResumeLayout(false);
            this.grpLog.PerformLayout();
            this.grpData.ResumeLayout(false);
            this.grpData.PerformLayout();
            this.panelLeft.ResumeLayout(false);
            this.grpControl.ResumeLayout(false);
            this.grpControl.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numInterval)).EndInit();
            this.grpHostToPlc.ResumeLayout(false);
            this.grpHostToPlc.PerformLayout();
            this.grpPlcToHost.ResumeLayout(false);
            this.grpPlcToHost.PerformLayout();
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            this.ResumeLayout(false);

        }

        // ---------------- 控件字段（设计器维护） ----------------
        private LedLight _ledServer;
        private Label _lblServerState;
        private Label _lblEndpoint;
        private Label _lblClients;
        private Button _btnStartStop;
        private Button _btnSettings;

        private LedLight _ledTrigger;
        private LedLight _ledHostOnline;
        private LedLight _ledHostHeartbeat;
        private LedLight _ledHeartMonitor;
        private LedLight _ledHostCaptureDone;
        private LedLight _ledHostOk;
        private LedLight _ledHostNg;
        private LedLight _ledHostEmpty;

        private Label _lblPhotoIndex;
        private Label _lblPartNumber;
        private Label _lblSerialNumber;
        private Label _lblHostPartNumber;
        private Label _lblStatTrigger;
        private Label _lblStatCompleted;
        private Label _lblStatOk;
        private Label _lblStatNg;
        private Label _lblLastResult;

        private Button _btnTrigger;
        private CheckBox _chkAuto;
        private NumericUpDown _numInterval;
        private TextBox _txtLog;
        private Panel panelRight;
        private GroupBox grpLog;
        private GroupBox grpData;
        private Label lblResultCaption;
        private Label lblStatCaption;
        private Panel panelLeft;
        private GroupBox grpControl;
        private Label lblSeconds;
        private Label lblNote;
        private GroupBox grpHostToPlc;
        private Label lblHostOnline;
        private Label lblHostHeartbeat;
        private Label lblHeartMonitor;
        private Label lblHostCaptureDone;
        private Label lblHostOk;
        private Label lblHostNg;
        private Label lblHostEmpty;
        private Label lblHostPartCaption;
        private GroupBox grpPlcToHost;
        private Label lblTrigger;
        private Label lblPhotoCaption;
        private Label lblPartCaption;
        private Label lblSnCaption;
        private Panel panelTop;
        private Panel separator;
    }
}
