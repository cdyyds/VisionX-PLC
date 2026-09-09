using System;
using System.Threading;
using HslCommunication;
using HslCommunication.Profinet.Keyence;
using VisionX.Communication.Keyence;
using VisionX.Core;
using VisionX.Vision;

namespace VisionX.PlcSim.Test
{
    /// <summary>
    /// 基恩士 KV 上位链路端到端测试：
    /// HSL KeyenceNanoServer（TCP 9601）+ PLC 行为引擎 ↔ KeyenceUpperLinkChannel ↔ 握手控制器 ↔ 模拟视觉引擎。
    /// 验证 CR/CC 握手、B/W 区轮询读写、完整触发-完成-复位回合、心跳监视与断线重连。
    /// </summary>
    internal static class KeyenceE2e
    {
        private const int ServerPort = 9601;

        /// <summary>运行测试，返回失败项数。</summary>
        public static int Run()
        {
            Console.WriteLine();
            Console.WriteLine("===== 基恩士 KV 上位链路 E2E（HSL KeyenceNanoServer : " + ServerPort + "）=====");
            int failures = 0;
            KeyenceSimEngine sim = new KeyenceSimEngine(ServerPort);

            AppSettings settings = new AppSettings();
            settings.HeartbeatPeriodMs = 300;
            settings.SimInferenceMinMs = 20;
            settings.SimInferenceMaxMs = 60;

            PlcConnectionConfig conn = new PlcConnectionConfig();
            conn.Name = "通道1 基恩士";
            conn.Protocol = PlcProtocols.KeyenceUpperLink;
            conn.Ip = "127.0.0.1";
            conn.Port = ServerPort;
            conn.PollMs = 40;
            conn.SnHighByteFirst = true;                  // 基恩士：首字符高字节

            KeyenceUpperLinkChannel channel = new KeyenceUpperLinkChannel(conn, settings);
            SimulatedVisionEngine vision = new SimulatedVisionEngine(settings);
            HandshakeController controller = new HandshakeController(channel, vision, settings);
            int completed = 0;
            TriggerRecord lastRecord = null;
            controller.TriggerCompleted += delegate (TriggerRecord record)
            {
                Interlocked.Increment(ref completed);
                lastRecord = record;
            };

            try
            {
                sim.Start();
                Console.WriteLine("[E2E] 虚拟基恩士 PLC 已启动（端口 " + ServerPort + "）");

                // ---------------- 阶段1：连接握手 ----------------
                controller.Start();
                if (!WaitUntil(delegate { return channel.IsConnected; }, 10000))
                {
                    return Fail(ref failures, "KV 上位链路 CR/CC 握手");
                }
                Pass("KV 上位链路 CR/CC 握手");
                if (!WaitUntil(delegate { return sim.ClientCount == 1; }, 3000))
                {
                    Fail(ref failures, "服务器端客户端计数");
                }
                else
                {
                    Pass("服务器端客户端计数 = 1");
                }

                // ---------------- 阶段2：自动循环完成 15 个完整回合 ----------------
                sim.AutoCycle = true;
                const int requiredCycles = 15;
                if (!WaitUntil(delegate { return Volatile.Read(ref completed) >= requiredCycles; }, 60000))
                {
                    return Fail(ref failures, "自动循环完成 " + requiredCycles + " 个回合（当前 " + Volatile.Read(ref completed) + "）");
                }
                Pass("自动循环完成 " + requiredCycles + " 个完整握手回合");

                // ---------------- 阶段3：空闲收敛一致性 ----------------
                sim.AutoCycle = false;
                Thread.Sleep(1500);
                Check(ref failures, sim.Stats.TriggerCount == controller.TotalCount,
                    "PLC 触发计数与上位机触发数一致（" + sim.Stats.TriggerCount + " / " + controller.TotalCount + "）");
                Check(ref failures, sim.Stats.CompletedCount == controller.TotalCount,
                    "PLC 完成回合数与上位机完成数一致（" + sim.Stats.CompletedCount + " / " + controller.TotalCount + "）");
                Check(ref failures, sim.Stats.OkCount + sim.Stats.NgCount == sim.Stats.CompletedCount,
                    "OK+NG 统计与完成数一致（" + sim.Stats.OkCount + "+" + sim.Stats.NgCount + " / " + sim.Stats.CompletedCount + "）");
                Check(ref failures, sim.HostHeartbeatAlive, "上位机心跳监视正常（B041）");

                TriggerRecord last = lastRecord;
                if (last != null)
                {
                    Check(ref failures, sim.Stats.LastOk == ResultCodes.IsOk(last.ResultCode),
                        "B043/B044 OK/NG 写入正确（" + (sim.Stats.LastOk ? "OK" : "NG") + " / 码 " + last.ResultCode + "）");
                    Check(ref failures, last.PartNumber > 0,
                        "输入料号读取非零（DM101 映射正确，当前 " + last.PartNumber + "）");
                    Check(ref failures, last.PhotoIndex > 0,
                        "拍照序号读取非零（DM100 映射正确，当前 " + last.PhotoIndex + "）");
                    Check(ref failures, last.SerialNumber == "SN" + last.PhotoIndex.ToString("D6"),
                        "SN 字符串字节序正确（DM104~DM111，期望 \"SN" + last.PhotoIndex.ToString("D6")
                        + "\"，实际 \"" + last.SerialNumber + "\"）");
                    Check(ref failures, sim.Stats.LastHostPartNumber == last.PartNumber,
                        "DM000 上位机料号回显正确（" + sim.Stats.LastHostPartNumber + " / " + last.PartNumber + "）");
                }
                else
                {
                    Fail(ref failures, "未收到任何 TriggerRecord");
                }

                // ---------------- 阶段4：断线重连恢复 ----------------
                int completedBefore = Volatile.Read(ref completed);
                controller.Stop();
                if (!WaitUntil(delegate { return sim.ClientCount == 0; }, 5000))
                {
                    Fail(ref failures, "断开后服务器端客户端归零");
                }
                else
                {
                    Pass("通道断开，服务器端检测到客户端下线");
                }

                controller.Start();
                if (!WaitUntil(delegate { return channel.IsConnected; }, 10000))
                {
                    return Fail(ref failures, "重连握手");
                }
                Pass("断线后自动重连成功");

                sim.AutoCycle = true;
                if (!WaitUntil(delegate { return Volatile.Read(ref completed) >= completedBefore + 5; }, 20000))
                {
                    return Fail(ref failures, "重连后继续完成 5 个回合（当前 "
                        + (Volatile.Read(ref completed) - completedBefore) + "）");
                }
                Pass("重连后握手流程恢复并继续完成检测回合");

                sim.AutoCycle = false;
                Thread.Sleep(1500);
                Check(ref failures, sim.Stats.CompletedCount == controller.TotalCount,
                    "重连后回合数一致（" + sim.Stats.CompletedCount + " / " + controller.TotalCount + "）");
                Check(ref failures, sim.Stats.TriggerCount == controller.TotalCount,
                    "重连后触发计数一致（" + sim.Stats.TriggerCount + " / " + controller.TotalCount + "）");
            }
            finally
            {
                try
                {
                    controller.Stop();
                }
                catch
                {
                }
                try
                {
                    sim.Stop();
                }
                catch
                {
                }
            }

            Console.WriteLine("基恩士统计：触发 " + controller.TotalCount + "，完成 " + Volatile.Read(ref completed)
                + "，OK " + controller.OkCount + "，NG " + controller.NgCount);
            if (failures == 0)
            {
                Console.WriteLine("KEYENCE E2E RESULT: PASS");
            }
            else
            {
                Console.WriteLine("KEYENCE E2E RESULT: FAIL (" + failures + " 项未通过)");
            }
            return failures;
        }

        /// <summary>致命失败：记录并打印结果后提前返回。</summary>
        private static int Fail(ref int failures, string name)
        {
            failures++;
            Console.WriteLine("[FAIL] " + name);
            Console.WriteLine("KEYENCE E2E RESULT: FAIL (" + failures + " 项未通过)");
            return failures;
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    if (condition())
                    {
                        return true;
                    }
                }
                catch
                {
                }
                Thread.Sleep(50);
            }
            return condition();
        }

        private static void Pass(string name)
        {
            Console.WriteLine("[PASS] " + name);
        }

        private static void Check(ref int failures, bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                failures++;
                Console.WriteLine("[FAIL] " + name);
            }
        }
    }

    /// <summary>
    /// 基恩士 PLC 行为引擎（测试用）：基于 HSL KeyenceNanoServer，
    /// 按 VisionX 信号契约模拟 PLC 侧行为。
    ///
    /// 软元件映射（与 SignalContracts 一致）：
    ///   输入（PLC→上位机）：B000 触发、DM100 拍照序号、DM101 料号、DM104~DM111 SN 字符串
    ///   输出（上位机→PLC）：B040 联机、B041 心跳、B042 拍照完成、B043 OK、B044 NG、B045 空料、DM000 料号
    /// 时序：触发置位 → 等待 B042=1 → 读 OK/NG/空料/DM000 → 复位触发。
    /// </summary>
    internal sealed class KeyenceSimEngine : IDisposable
    {
        public sealed class SimStats
        {
            public int TriggerCount;
            public int CompletedCount;
            public int OkCount;
            public int NgCount;
            public bool LastOk;
            public bool LastEmpty;
            public ushort LastHostPartNumber;
        }

        private readonly KeyenceNanoServer _server = new KeyenceNanoServer();
        private readonly int _port;
        private readonly object _lock = new object();
        private readonly Random _random = new Random();
        private Thread _thread;
        private bool _running;

        private bool _trigger;
        private ushort _photoIndex;
        private ushort _partNumber;
        private string _serialNumber = "";
        private DateTime _lastAutoTrigger = DateTime.Now;
        private DateTime _triggerTime = DateTime.Now;

        private bool _hostHeartbeatValue;
        private DateTime _hostHeartbeatChange = DateTime.Now;
        private bool _prevHostCaptureDone;

        public bool AutoCycle;
        public int AutoCycleIntervalMs = 400;
        public int HostHeartbeatTimeoutMs = 2500;
        public int CaptureDoneTimeoutMs = 5000;
        public SimStats Stats { get; } = new SimStats();
        public bool HostHeartbeatAlive { get; private set; }

        public KeyenceSimEngine(int port)
        {
            _port = port;
        }

        public int ClientCount
        {
            get { return _server.OnlineCount; }
        }

        public void Start()
        {
            _server.ServerStart(_port);
            lock (_lock)
            {
                _running = true;
            }
            _thread = new Thread(EngineLoop);
            _thread.IsBackground = true;
            _thread.Name = "KeyenceSimEngine";
            _thread.Start();
        }

        public void Stop()
        {
            lock (_lock)
            {
                _running = false;
            }
            Thread thread = _thread;
            if (thread != null)
            {
                try
                {
                    thread.Join(1500);
                }
                catch
                {
                }
            }
            _server.ServerClose();
        }

        public void Dispose()
        {
            Stop();
        }

        private void EngineLoop()
        {
            while (true)
            {
                bool running;
                lock (_lock)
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
                catch
                {
                }
                Thread.Sleep(25);
            }
        }

        private void Tick()
        {
            DateTime now = DateTime.Now;

            // 1) 读取上位机输出位 B040~B045 与料号 W000
            OperateResult<bool[]> hostRead = _server.ReadBool("B40", 6);
            if (!hostRead.IsSuccess || hostRead.Content == null || hostRead.Content.Length < 6)
            {
                return;
            }
            bool hostHeartbeat = hostRead.Content[1];
            bool hostCaptureDone = hostRead.Content[2];
            bool hostOk = hostRead.Content[3];
            bool hostEmpty = hostRead.Content[5];
            ushort hostPartNumber = ReadWord(0);

            lock (_lock)
            {
                // 2) 上位机心跳监视（B041 跳变）
                if (hostHeartbeat != _hostHeartbeatValue)
                {
                    _hostHeartbeatValue = hostHeartbeat;
                    _hostHeartbeatChange = now;
                    HostHeartbeatAlive = true;
                }
                else if ((now - _hostHeartbeatChange).TotalMilliseconds > HostHeartbeatTimeoutMs)
                {
                    HostHeartbeatAlive = false;
                }

                // 3) 结果读取：CaptureDone 上升沿 → 读 OK/NG/空料/W000 → 复位触发
                if (hostCaptureDone && !_prevHostCaptureDone)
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
                    _trigger = false;
                }
                _prevHostCaptureDone = hostCaptureDone;

                // 4) 触发等待超时保护
                if (_trigger && (now - _triggerTime).TotalMilliseconds > CaptureDoneTimeoutMs)
                {
                    _trigger = false;
                }

                // 5) 自动循环触发：上一回合 CaptureDone 复位后才允许新触发，
                //    否则立刻读到残留完成位会瞬间复位触发，窄脉冲被上位机轮询漏采
                if (AutoCycle && !_trigger && !hostCaptureDone
                    && (now - _lastAutoTrigger).TotalMilliseconds >= AutoCycleIntervalMs)
                {
                    _photoIndex++;
                    _partNumber = (ushort)_random.Next(1, 20);
                    _serialNumber = "SN" + _photoIndex.ToString("D6");
                    _trigger = true;
                    _triggerTime = now;
                    _lastAutoTrigger = now;
                    Stats.TriggerCount++;
                }

                // 6) 写输入区 B000 与 DM100~DM101 / DM104~DM111
                //    SN 按真实基恩士 PLC 格式（首字符高字节）写入
                _server.Write("B0", new bool[] { _trigger });
                WriteWord(100, _photoIndex);
                WriteWord(101, _partNumber);
                WriteWords(104, SnCodec.Pack(_serialNumber, true));
            }
        }

        private ushort ReadWord(int address)
        {
            OperateResult<byte[]> result = _server.Read("DM" + address, 1);
            if (!result.IsSuccess || result.Content == null || result.Content.Length < 2)
            {
                return 0;
            }
            return (ushort)(result.Content[0] | (result.Content[1] << 8));
        }

        private void WriteWord(int address, ushort value)
        {
            _server.Write("DM" + address, new byte[]
            {
                (byte)(value & 0xFF), (byte)(value >> 8)
            });
        }

        private void WriteWords(int address, ushort[] values)
        {
            byte[] data = new byte[values.Length * 2];
            for (int i = 0; i < values.Length; i++)
            {
                data[i * 2] = (byte)(values[i] & 0xFF);
                data[i * 2 + 1] = (byte)(values[i] >> 8);
            }
            _server.Write("DM" + address, data);
        }
    }
}
