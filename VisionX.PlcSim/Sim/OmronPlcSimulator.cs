using System;
using System.Threading;
using HslCommunication;
using HslCommunication.Profinet.Omron;
using VisionX.Core;

namespace VisionX.PlcSim.Sim
{
    /// <summary>虚拟 PLC 统计信息。</summary>
    public sealed class PlcSimStats
    {
        /// <summary>已发出触发次数（D101 拍照序号累计）</summary>
        public int TriggerCount;

        /// <summary>已完成完整握手回合数（收到拍照完成并复位触发）</summary>
        public int CompletedCount;

        public int OkCount;
        public int NgCount;
        public bool LastOk;
        public bool LastEmpty;

        /// <summary>最近一次读取到的上位机料号（D111）</summary>
        public ushort LastHostPartNumber;
    }

    /// <summary>UI / 测试用的状态快照（一次性拷贝，线程安全）。</summary>
    public sealed class SimSnapshot
    {
        public bool ServerRunning;
        public int ClientCount;

        // 输入区（PLC → 上位机，本引擎写入）
        public bool Trigger;                    // D100.00
        public ushort PhotoIndex;               // D101
        public ushort PartNumber;               // D102
        public string SerialNumber = "";        // D105~D112（字符串）

        // 输出区（上位机 → PLC，镜像只读）
        public bool HostOnline;                 // D120.00
        public bool HostHeartbeatBit;           // D120.01
        public bool HostCaptureDone;            // D120.02
        public bool HostDetectionDone;          // D120.06
        public bool HostOk;                     // D120.03
        public bool HostNg;                     // D120.04
        public bool HostEmpty;                  // D120.05
        public ushort HostPartNumber;           // D121

        /// <summary>上位机心跳监视结果（true=心跳正常）</summary>
        public bool HostHeartbeatAlive;

        public int TriggerCount;
        public int CompletedCount;
        public int OkCount;
        public int NgCount;
        public bool LastOk;
        public bool LastEmpty;
        public ushort LastHostPartNumber;
    }

    /// <summary>
    /// 欧姆龙 FINS/TCP 虚拟 PLC：
    /// 基于 HSL OmronFinsServer 提供 D 区数据服务（端口默认 9600），
    /// 并按 VisionX 信号契约模拟 PLC 侧行为。
    ///
    /// D 区映射（须与 VisionX\Core\SignalContracts.cs 保持一致，字操作）：
    ///   输入（PLC→上位机）：D100.00 触发、D101 拍照序号、D102 料号、
    ///                       D103~D104 预留、D105~D112 SN 字符串（8 字，首字符低字节）
    ///   输出（上位机→PLC）：D120.00 联机、D120.01 心跳、D120.02 拍照完成、
    ///                       D120.03 OK、D120.04 NG、D120.05 空料、D121 上位机料号
    ///
    /// 握手时序：
    ///   触发置位（D100.00=1，同时写 D101~D103 与 D105~D112）→ 等待上位机 D120.02=1
    ///   → 读取 OK/NG/空料/D121 → 复位 D100.00，回合完成。
    /// 心跳监视：监视 D120.01 跳变，超过 HostHeartbeatTimeoutMs 未变化判定心跳报警。
    /// </summary>
    public sealed class OmronPlcSimulator : IDisposable
    {
        private readonly OmronFinsServer _server = new OmronFinsServer();
        private readonly object _stateLock = new object();
        private Thread _engineThread;
        private bool _running;
        private readonly Random _random = new Random();

        // ---------------- 输入区状态（D100 / D101~D103 / D105~D112，由引擎写入） ----------------
        private bool _trigger;
        private ushort _photoIndex;
        private ushort _partNumber;
        private string _serialNumber = "";
        private DateTime _lastAutoTrigger = DateTime.Now;
        private DateTime _triggerTime = DateTime.Now;

        // ---------------- 输出区镜像（D110 / D111，由引擎读取） ----------------
        private bool _hostHeartbeatValue;
        private DateTime _hostHeartbeatChange = DateTime.Now;
        private bool _prevHostCaptureDone;
        private bool _prevHostDetectionDone;

        private ushort _lastD100Written = 0xFFFF;     // 强制首帧写入

        /// <summary>引擎日志（回调在引擎线程，UI 需自行封送）。</summary>
        public event Action<string> Log;

        // ---------------- 可配置参数 ----------------

        /// <summary>FINS/TCP 监听端口（启动前设置）</summary>
        public int Port = 9600;

        /// <summary>行为引擎周期 ms</summary>
        public int EngineTickMs = 25;

        /// <summary>上位机心跳丢失判定 ms</summary>
        public int HostHeartbeatTimeoutMs = 2500;

        /// <summary>触发等待拍照完成超时 ms（超时自动放弃本次触发）</summary>
        public int CaptureDoneTimeoutMs = 5000;

        /// <summary>自动循环触发</summary>
        public bool AutoCycle;

        /// <summary>自动循环触发间隔 ms</summary>
        public int AutoCycleIntervalMs = 2000;

        public PlcSimStats Stats { get; } = new PlcSimStats();

        /// <summary>上位机心跳是否正常</summary>
        public bool HostHeartbeatAlive { get; private set; }

        public bool IsRunning
        {
            get { lock (_stateLock) { return _running; } }
        }

        /// <summary>当前客户端连接数</summary>
        public int ClientCount
        {
            get { return _server.OnlineCount; }
        }

        /// <summary>启动虚拟 PLC（监听端口 + 行为引擎线程）。</summary>
        public void Start()
        {
            lock (_stateLock)
            {
                if (_running)
                {
                    return;
                }
                _server.ServerStart(Port);                // 12.8.3 返回 void；端口被占用时 HSL 内部记录错误
                _running = true;
                _trigger = false;
                _prevHostCaptureDone = false;
                _prevHostDetectionDone = false;
                _lastD100Written = 0xFFFF;
                _engineThread = new Thread(EngineLoop);
                _engineThread.IsBackground = true;
                _engineThread.Name = "PlcSimEngine";
                _engineThread.Start();
                RaiseLogLocked("虚拟 PLC 已启动（FINS/TCP 端口 " + Port + "，D 区已就绪）");
            }
        }

        /// <summary>停止虚拟 PLC（断开全部客户端并释放监听）。</summary>
        public void Stop()
        {
            lock (_stateLock)
            {
                if (!_running)
                {
                    return;
                }
                _running = false;
            }
            Thread engine = _engineThread;
            if (engine != null)
            {
                try
                {
                    engine.Join(1500);
                }
                catch
                {
                }
            }
            _engineThread = null;
            _server.ServerClose();
            lock (_stateLock)
            {
                _trigger = false;
            }
            RaiseLog("虚拟 PLC 已停止");
        }

        /// <summary>手动发出一次触发（D100.00 置位 + D101 拍照序号 +1，防重入）。
        /// 上一回合 DetectionDone 未复位时忽略，避免瞬间读到残留完成位导致触发脉冲丢失。</summary>
        public void RequestTrigger()
        {
            lock (_stateLock)
            {
                if (!_running || _trigger || _prevHostDetectionDone)
                {
                    return;
                }
                DoTriggerLocked(DateTime.Now, "手动");
            }
        }

        /// <summary>读取当前状态快照。</summary>
        public SimSnapshot GetSnapshot()
        {
            lock (_stateLock)
            {
                SimSnapshot snapshot = new SimSnapshot();
                snapshot.ServerRunning = _running;
                snapshot.ClientCount = _server.OnlineCount;
                snapshot.Trigger = _trigger;
                snapshot.PhotoIndex = _photoIndex;
                snapshot.PartNumber = _partNumber;
                snapshot.SerialNumber = _serialNumber;
                snapshot.HostOnline = _hostOnlineMirror;
                snapshot.HostHeartbeatBit = _hostHeartbeatValue;
                snapshot.HostCaptureDone = _prevHostCaptureDone;
                snapshot.HostDetectionDone = _prevHostDetectionDone;
                snapshot.HostOk = _hostOkMirror;
                snapshot.HostNg = _hostNgMirror;
                snapshot.HostEmpty = _hostEmptyMirror;
                snapshot.HostPartNumber = _hostPartNumberMirror;
                snapshot.HostHeartbeatAlive = HostHeartbeatAlive;
                snapshot.TriggerCount = Stats.TriggerCount;
                snapshot.CompletedCount = Stats.CompletedCount;
                snapshot.OkCount = Stats.OkCount;
                snapshot.NgCount = Stats.NgCount;
                snapshot.LastOk = Stats.LastOk;
                snapshot.LastEmpty = Stats.LastEmpty;
                snapshot.LastHostPartNumber = Stats.LastHostPartNumber;
                return snapshot;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        // ---------------------------------------------------------------
        // 行为引擎
        // ---------------------------------------------------------------

        private void EngineLoop()
        {
            while (true)
            {
                bool running;
                lock (_stateLock)
                {
                    running = _running;
                }
                if (!running)
                {
                    break;
                }
                try
                {
                    Tick();
                }
                catch (Exception ex)
                {
                    RaiseLog("引擎异常：" + ex.Message);
                }
                Thread.Sleep(Math.Max(5, EngineTickMs));
            }
        }

        private bool _hostOnlineMirror;
        private bool _hostOkMirror;
        private bool _hostNgMirror;
        private bool _hostEmptyMirror;
        private ushort _hostPartNumberMirror;

        private void Tick()
        {
            DateTime now = DateTime.Now;

            // 1) 读取上位机输出区 D120（位字）与 D121（料号）
            ushort hostBits;
            if (!TryReadWord(120, out hostBits))
            {
                return;                                     // 服务器未就绪，下个周期重试
            }
            ushort hostPartNumber;
            TryReadWord(121, out hostPartNumber);

            bool hostOnline = (hostBits & 0x0001) != 0;
            bool hostHeartbeat = (hostBits & 0x0002) != 0;
            bool hostCaptureDone = (hostBits & 0x0004) != 0;
            bool hostOk = (hostBits & 0x0008) != 0;
            bool hostNg = (hostBits & 0x0010) != 0;
            bool hostEmpty = (hostBits & 0x0020) != 0;
            bool hostDetectionDone = (hostBits & 0x0040) != 0;

            lock (_stateLock)
            {
                if (!_running)
                {
                    return;
                }

                _hostOnlineMirror = hostOnline;
                _hostOkMirror = hostOk;
                _hostNgMirror = hostNg;
                _hostEmptyMirror = hostEmpty;
                _hostPartNumberMirror = hostPartNumber;

                // 2) 上位机心跳监视（D110.01 跳变）
                if (hostHeartbeat != _hostHeartbeatValue)
                {
                    _hostHeartbeatValue = hostHeartbeat;
                    _hostHeartbeatChange = now;
                    if (!HostHeartbeatAlive)
                    {
                        HostHeartbeatAlive = true;
                        RaiseLogLocked("上位机心跳恢复");
                    }
                }
                else if ((now - _hostHeartbeatChange).TotalMilliseconds > HostHeartbeatTimeoutMs)
                {
                    if (HostHeartbeatAlive)
                    {
                        HostHeartbeatAlive = false;
                        RaiseLogLocked("上位机心跳丢失（超过 " + HostHeartbeatTimeoutMs + "ms）");
                    }
                }

                // 3) 结果读取：DetectionDone 上升沿 → 读 OK/NG/空料/D111 → 复位触发
                //    CaptureDone 仅表示拍照完成，不读取结果；DetectionDone 才是结果就绪信号
                if (hostDetectionDone && !_prevHostDetectionDone)
                {
                    Stats.CompletedCount++;
                    Stats.LastOk = hostOk;
                    Stats.LastEmpty = hostEmpty;
                    Stats.LastHostPartNumber = hostPartNumber;
                    if (hostOk)
                    {
                        Stats.OkCount++;
                    }
                    else
                    {
                        Stats.NgCount++;
                    }
                    if (_trigger)
                    {
                        _trigger = false;
                        RaiseLogLocked("收到检测完成（" + (hostOk ? "OK" : "NG")
                            + (hostEmpty ? "，空料" : "") + "，上位机料号 " + hostPartNumber
                            + "），复位触发（序号 " + _photoIndex + "）");
                    }
                }
                _prevHostCaptureDone = hostCaptureDone;
                _prevHostDetectionDone = hostDetectionDone;

                // 4) 触发等待超时保护
                if (_trigger && (now - _triggerTime).TotalMilliseconds > CaptureDoneTimeoutMs)
                {
                    _trigger = false;
                    RaiseLogLocked("等待拍照完成超时（" + CaptureDoneTimeoutMs + "ms），放弃本次触发（序号 " + _photoIndex + "）");
                }

                // 5) 自动循环触发：上一回合 DetectionDone 复位后才允许新触发，
                //    否则立刻读到残留完成位会瞬间复位触发，窄脉冲被上位机轮询漏采
                if (AutoCycle && !_trigger && !hostDetectionDone
                    && (now - _lastAutoTrigger).TotalMilliseconds >= AutoCycleIntervalMs)
                {
                    DoTriggerLocked(now, "自动");
                }

                // 6) 写入输入区 D100 / D101~D103 / D105~D112（有变化才写 D100）
                ushort d100 = _trigger ? (ushort)0x0001 : (ushort)0x0000;
                if (d100 != _lastD100Written && TryWriteWord(100, d100))
                {
                    _lastD100Written = d100;
                }
                if (_inputWordsDirty)
                {
                    if (TryWriteWord(101, _photoIndex)
                        && TryWriteWord(102, _partNumber)
                        && TryWriteWords(105, SnCodec.Pack(_serialNumber)))
                    {
                        _inputWordsDirty = false;
                    }
                }
            }
        }

        private bool _inputWordsDirty = true;              // 上电后首帧全量写入

        private void DoTriggerLocked(DateTime now, string source)
        {
            _photoIndex++;
            _partNumber = (ushort)_random.Next(1, 20);
            _serialNumber = "SN" + _photoIndex.ToString("D6");
            _trigger = true;
            _triggerTime = now;
            _lastAutoTrigger = now;
            _inputWordsDirty = true;
            Stats.TriggerCount++;
            RaiseLogLocked(source + "触发发出（D100.00=1，拍照序号 " + _photoIndex
                + "，料号 " + _partNumber + "，SN " + _serialNumber + "）");
        }

        // ---------------------------------------------------------------
        // HSL 服务器 D 区读写（大端字，仅引擎线程调用）
        // ---------------------------------------------------------------

        private bool TryReadWord(int word, out ushort value)
        {
            value = 0;
            OperateResult<byte[]> result = _server.Read("D" + word, 1);
            if (!result.IsSuccess || result.Content == null || result.Content.Length < 2)
            {
                return false;
            }
            value = (ushort)((result.Content[0] << 8) | result.Content[1]);
            return true;
        }

        private bool TryWriteWord(int word, ushort value)
        {
            byte[] data = new byte[] { (byte)(value >> 8), (byte)value };
            OperateResult result = _server.Write("D" + word, data);
            return result.IsSuccess;
        }

        private bool TryWriteWords(int startWord, ushort[] values)
        {
            byte[] data = new byte[values.Length * 2];
            for (int i = 0; i < values.Length; i++)
            {
                data[i * 2] = (byte)(values[i] >> 8);
                data[i * 2 + 1] = (byte)values[i];
            }
            OperateResult result = _server.Write("D" + startWord, data);
            return result.IsSuccess;
        }

        // ---------------------------------------------------------------
        // 日志
        // ---------------------------------------------------------------

        private void RaiseLog(string message)
        {
            Action<string> handler = Log;
            if (handler != null)
            {
                try
                {
                    handler(message);
                }
                catch
                {
                }
            }
        }

        private void RaiseLogLocked(string message)
        {
            RaiseLog(message);
        }
    }
}
