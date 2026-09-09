using System;
using System.Windows.Forms;
using VisionX.PlcSim.Sim;

namespace VisionX.PlcSim.UI
{
    /// <summary>
    /// 高级设置：服务器端口与引擎参数（端口/引擎周期在下次启动后生效）。
    /// 界面布局见 SimSettingsForm.Designer.cs。
    /// </summary>
    public sealed partial class SimSettingsForm : Form
    {
        private readonly OmronPlcSimulator _sim;

        public SimSettingsForm(OmronPlcSimulator sim)
        {
            _sim = sim;
            InitializeComponent();
            LoadValues();
        }

        private void LoadValues()
        {
            _numPort.Value = Math.Max(1024, Math.Min(65535, _sim.Port));
            _numTick.Value = Math.Max(10, Math.Min(200, _sim.EngineTickMs));
            _numHostTimeout.Value = Math.Max(500, Math.Min(10000, _sim.HostHeartbeatTimeoutMs));
            _numAutoInterval.Value = Math.Max(200, Math.Min(60000, _sim.AutoCycleIntervalMs));
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            _sim.Port = (int)_numPort.Value;
            _sim.EngineTickMs = (int)_numTick.Value;
            _sim.HostHeartbeatTimeoutMs = (int)_numHostTimeout.Value;
            _sim.AutoCycleIntervalMs = (int)_numAutoInterval.Value;
            Close();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Close();
        }
    }
}
