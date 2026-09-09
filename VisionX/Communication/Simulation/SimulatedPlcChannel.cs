using System;
using System.Threading;
using VisionX.Core;
using VisionX.Data;

namespace VisionX.Communication.Simulation
{
    /// <summary>
    /// 仿真 PLC 通道：完整模拟 PLC 侧行为（无硬件联调整机流程）。
    /// - 触发时给出拍照序号 / 料号 / SN，置位 Trigger
    /// - 检测到上位机 DetectionDone 后延时读取 OK/NG/料号，再复位 Trigger
    /// 支持手动触发（SimulateTrigger）与自动周期触发（AutoTriggerIntervalMs）。
    /// </summary>
    public sealed class SimulatedPlcChannel : IPlcChannel
    {
        private readonly object _syncRoot = new object();
        private Thread _workerThread;
        private volatile bool _running;
        private volatile bool _connected;
        private readonly Random _random = new Random();

        // ---- PLC 侧状态（输入区）----
        private bool _trigger;
        private ushort _photoIndex;
        private ushort _partNumber;
        private string _serialNumber = "";

        // ---- 上位机输出镜像（PLC 视角读取的输出区）----
        private HostOutputs _hostView = new HostOutputs();

        // ---- 内部计时（tick = 50ms）----
        private long _tick;
        private int _detectionDoneSeenTick = -1;
        private int _nextAutoTriggerTick = 40;

        // ---- 通道配置 ----
        private readonly string _name;
        private readonly string _protocolName;
        private PlcInputs _lastInputs = new PlcInputs();
        private bool _firstInputs = true;

        /// <summary>自动周期触发间隔 ms（0=禁用自动触发，仅手动）。</summary>
        public int AutoTriggerIntervalMs = 0;

        public event EventHandler Connected;
        public event EventHandler Disconnected;
        public event EventHandler<PlcInputs> InputsUpdated;

        public SimulatedPlcChannel(string name, string protocolName)
        {
            _name = name;
            _protocolName = protocolName;
        }

        public string Name
        {
            get { return _name; }
        }

        public string ProtocolName
        {
            get { return _protocolName + "（仿真）"; }
        }

        public bool IsConnected
        {
            get { return _connected; }
        }

        public void Start()
        {
            if (_running)
            {
                return;
            }
            _running = true;
            _connected = true;
            _tick = 0;
            _firstInputs = true;
            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.Name = "SimPlc-" + _name;
            _workerThread.Start();
            Logger.Info(_name, "仿真通道启动（模拟 PLC 行为）");
            OnConnected();
        }

        public void Stop()
        {
            bool wasConnected = _connected;
            _running = false;
            _connected = false;
            Thread worker = _workerThread;
            if (worker != null && worker.IsAlive)
            {
                try
                {
                    worker.Join(1000);
                }
                catch
                {
                }
            }
            _workerThread = null;
            Logger.Info(_name, "仿真通道停止");
            if (wasConnected)
            {
                OnDisconnected();
            }
        }

        /// <summary>手动产生一次触发（上升沿），若上一触发未结束则忽略。</summary>
        public void SimulateTrigger()
        {
            lock (_syncRoot)
            {
                if (!_running || _trigger)
                {
                    return;
                }
                DoTriggerLocked("手动");
            }
        }

        public void CommitOutputs(HostOutputs outputs)
        {
            if (outputs == null)
            {
                return;
            }
            lock (_syncRoot)
            {
                _hostView = outputs.Clone();
            }
        }

        public void Dispose()
        {
            Stop();
        }

        // ---------------------------------------------------------------
        // PLC 行为模拟主循环（50ms tick）
        // ---------------------------------------------------------------

        private void WorkerLoop()
        {
            while (_running)
            {
                Thread.Sleep(50);
                PlcInputs inputs;
                bool changed;
                lock (_syncRoot)
                {
                    _tick++;
                    inputs = Step();
                    changed = _firstInputs || !inputs.ValueEquals(_lastInputs);
                    if (changed)
                    {
                        _lastInputs = inputs;
                        _firstInputs = false;
                    }
                }
                if (changed)
                {
                    // 在锁外触发：避免“通道锁→控制器锁→通道锁”与
                    // 心跳线程“控制器锁→通道锁”形成相反顺序导致死锁
                    OnInputs(inputs);
                }
            }
        }

        private PlcInputs Step()
        {
            HostOutputs host = _hostView;

            // 结果读取：PLC 检测到 DetectionDone（检测完成）后延时 100~150ms 读取 OK/NG/料号并复位 Trigger
            // CaptureDone 仅表示拍照完成，不读取结果；DetectionDone 才是结果就绪信号
            if (host.DetectionDone && _detectionDoneSeenTick < 0)
            {
                _detectionDoneSeenTick = (int)_tick;
            }
            if (host.DetectionDone && _detectionDoneSeenTick >= 0 && _tick - _detectionDoneSeenTick >= 3)
            {
                if (_trigger)
                {
                    _trigger = false;
                    Logger.Info(_name, "PLC 已读取结果（" + (host.Ok ? "OK" : "NG")
                        + (host.Empty ? "，空料" : "") + "，料号 " + host.PartNumber + "），复位触发");
                }
            }
            if (!host.DetectionDone)
            {
                _detectionDoneSeenTick = -1;
            }

            // 自动周期触发
            if (AutoTriggerIntervalMs > 0 && !_trigger && _tick >= _nextAutoTriggerTick)
            {
                DoTriggerLocked("自动");
                _nextAutoTriggerTick = (int)_tick + Math.Max(1, AutoTriggerIntervalMs / 50);
            }

            PlcInputs inputs = new PlcInputs();
            inputs.Trigger = _trigger;
            inputs.PhotoIndex = _photoIndex;
            inputs.PartNumber = _partNumber;
            inputs.SerialNumber = _serialNumber;
            return inputs;
        }

        /// <summary>产生一次触发：拍照序号 +1，随机料号，SN 递增（调用方持锁）。</summary>
        private void DoTriggerLocked(string source)
        {
            _trigger = true;
            _photoIndex++;
            _partNumber = (ushort)_random.Next(1, 20);
            _serialNumber = "SN" + _photoIndex.ToString("D6");
            Logger.Info(_name, source + "触发（拍照序号 " + _photoIndex
                + "，料号 " + _partNumber + "，SN " + _serialNumber + "）");
        }

        private void OnConnected()
        {
            EventHandler handler = Connected;
            if (handler != null)
            {
                try
                {
                    handler(this, EventArgs.Empty);
                }
                catch
                {
                }
            }
        }

        private void OnDisconnected()
        {
            EventHandler handler = Disconnected;
            if (handler != null)
            {
                try
                {
                    handler(this, EventArgs.Empty);
                }
                catch
                {
                }
            }
        }

        private void OnInputs(PlcInputs inputs)
        {
            EventHandler<PlcInputs> handler = InputsUpdated;
            if (handler != null)
            {
                try
                {
                    handler(this, inputs);
                }
                catch
                {
                }
            }
        }
    }
}
