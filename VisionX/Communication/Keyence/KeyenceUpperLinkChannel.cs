using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using VisionX.Core;
using VisionX.Data;

namespace VisionX.Communication.Keyence
{
    /// <summary>
    /// 基恩士 KV 上位链路通道：
    /// TCP 连接（默认 8501）→ CR/CC 握手 → 周期轮询读取 PLC 输入区（全字区 DM/EM），
    /// 输出镜像变化时批量写入（字在前、位在后，保证 CaptureDone 置位时料号已写入）。
    /// 位信号打包到字中（如 DM100.0=触发），与欧姆龙 D100.00 同理。
    /// 地址区域（DM/EM）和具体地址由 PlcConnectionConfig.MemoryArea + AddressMap 配置。
    /// </summary>
    public sealed class KeyenceUpperLinkChannel : IPlcChannel
    {
        // ---------------- 字区域名 ----------------
        private string Device { get { return _connection.MemoryArea; } }

        private readonly PlcConnectionConfig _connection;
        private readonly AppSettings _settings;

        private readonly object _outputLock = new object();
        private HostOutputs _pendingOutputs;          // CommitOutputs 提交的最新镜像
        private bool _outputsDirty;                   // 有未同步的变化

        private Thread _manageThread;
        private volatile bool _running;
        private volatile bool _connected;
        private TcpClient _client;
        private PlcInputs _lastInputs = new PlcInputs();
        private bool _firstInputs = true;

        public event EventHandler Connected;
        public event EventHandler Disconnected;
        public event EventHandler<PlcInputs> InputsUpdated;

        public KeyenceUpperLinkChannel(PlcConnectionConfig connection, AppSettings settings)
        {
            _connection = connection;
            _settings = settings;
        }

        public string Name
        {
            get { return _connection.Name; }
        }

        public string ProtocolName
        {
            get { return "KV上位链路 " + _connection.Ip + ":" + _connection.Port; }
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
            _manageThread = new Thread(ManageLoop);
            _manageThread.IsBackground = true;
            _manageThread.Name = "KeyenceUpperLinkManage";
            _manageThread.Start();
            Logger.Info(Name, "通道启动（KV 上位链路 " + _connection.Ip + ":" + _connection.Port
                + "，轮询 " + _connection.PollMs + "ms）");
        }

        public void Stop()
        {
            if (!_running)
            {
                return;
            }
            _running = false;
            CloseConnection(false);
            Thread manage = _manageThread;
            if (manage != null && manage.IsAlive)
            {
                try
                {
                    manage.Join(2000);
                }
                catch
                {
                }
            }
            _manageThread = null;
            Logger.Info(Name, "通道停止");
        }

        /// <summary>提交输出镜像，通道在下一轮询周期写入 PLC。</summary>
        public void CommitOutputs(HostOutputs outputs)
        {
            if (outputs == null)
            {
                return;
            }
            lock (_outputLock)
            {
                _pendingOutputs = outputs.Clone();
                _outputsDirty = true;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        // ---------------------------------------------------------------
        // 管理线程：连接（含重连退避）+ 轮询循环
        // ---------------------------------------------------------------

        private void ManageLoop()
        {
            int backoff = Math.Max(100, _settings.ReconnectBaseMs);
            while (_running)
            {
                try
                {
                    ConnectAndPoll();
                }
                catch (Exception ex)
                {
                    if (_running)
                    {
                        Logger.Warn(Name, "通讯失败: " + ex.Message + "，" + Math.Min(backoff, _settings.ReconnectMaxMs) + "ms 后重试");
                    }
                }
                bool wasConnected = _connected;
                _connected = false;
                CloseConnection(true);
                if (wasConnected && _running)
                {
                    Logger.Warn(Name, "连接断开，启动自动重连");
                    OnDisconnected();
                }
                if (!_running)
                {
                    break;
                }
                Thread.Sleep(Math.Min(backoff, _settings.ReconnectMaxMs));
                backoff = Math.Min(backoff * 2, _settings.ReconnectMaxMs);
            }
        }

        private void ConnectAndPoll()
        {
            // 1) TCP 连接（3 秒超时，避免被防火墙过滤时长时间阻塞）
            _client = new TcpClient();
            _client.NoDelay = true;
            IAsyncResult async = _client.BeginConnect(_connection.Ip, _connection.Port, null, null);
            if (!async.AsyncWaitHandle.WaitOne(3000))
            {
                throw new IOException("连接超时（" + _connection.Ip + ":" + _connection.Port + "）");
            }
            _client.EndConnect(async);
            NetworkStream stream = _client.GetStream();
            stream.ReadTimeout = 2000;
            stream.WriteTimeout = 2000;

            // 2) 上位链路握手：CR → CC
            string connectAck = UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildConnect());
            if (connectAck != "CC")
            {
                UpperLinkProtocol.ThrowIfError(connectAck);
                throw new IOException("上位链路握手失败（期望 CC，收到 \"" + connectAck + "\"）");
            }

            _firstInputs = true;
            _connected = true;
            Logger.Info(Name, "上位链路连接成功（CR/CC 握手通过）");
            OnConnected();

            // 3) 轮询循环
            int pollMs = Math.Max(20, _connection.PollMs);
            while (_running && _connected)
            {
                DateTime start = DateTime.UtcNow;
                PollOnce(stream);
                int elapsed = (int)(DateTime.UtcNow - start).TotalMilliseconds;
                if (elapsed < pollMs)
                {
                    Thread.Sleep(pollMs - elapsed);
                }
            }
        }

        /// <summary>一个轮询周期：读输入字区 → 处理变化 → 同步输出镜像。</summary>
        private void PollOnce(NetworkStream stream)
        {
            // 从地址映射获取输入区布局
            PlcAddressEntry eTrigger = _connection.FindAddress("Trigger");
            PlcAddressEntry ePhotoIndex = _connection.FindAddress("PhotoIndex");
            PlcAddressEntry ePartNumber = _connection.FindAddress("PartNumber");
            PlcAddressEntry eExtra0 = _connection.FindAddress("ExtraInputs[0]");
            PlcAddressEntry eExtra1 = _connection.FindAddress("ExtraInputs[1]");
            PlcAddressEntry eSn = _connection.FindAddress("SerialNumber");

            // 计算输入区范围
            int inputBase = eTrigger.Address;
            int inputEnd = eSn.Address + PlcInputs.SnWordCount;
            int readCount = inputEnd - inputBase;

            // 1) 读输入字区（全字区操作，位信号在字内解析）
            ushort[] words = UpperLinkProtocol.ParseWords(
                UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildReadWords(Device, inputBase, readCount)), readCount);

            // 2) 刷新输入镜像
            PlcInputs inputs = new PlcInputs();
            inputs.Trigger = (words[eTrigger.Address - inputBase] & (1 << eTrigger.BitIndex)) != 0;
            inputs.PhotoIndex = words[ePhotoIndex.Address - inputBase];
            inputs.PartNumber = words[ePartNumber.Address - inputBase];
            inputs.ExtraInputs[0] = words[eExtra0.Address - inputBase];
            inputs.ExtraInputs[1] = words[eExtra1.Address - inputBase];
            ushort[] snWords = new ushort[PlcInputs.SnWordCount];
            Array.Copy(words, eSn.Address - inputBase, snWords, 0, PlcInputs.SnWordCount);
            inputs.SerialNumber = SnCodec.Unpack(snWords, _connection.SnHighByteFirst);
            if (_firstInputs || !inputs.ValueEquals(_lastInputs))
            {
                _lastInputs = inputs;
                _firstInputs = false;
                OnInputs(inputs);
            }

            // 3) 同步输出镜像（字在前、位在后：CaptureDone 置位时料号必须已写入）
            HostOutputs pending;
            lock (_outputLock)
            {
                pending = _pendingOutputs;
                _outputsDirty = false;
            }
            if (pending != null)
            {
                SyncWords(stream, pending);
                SyncBits(stream, pending);
            }
        }

        // ---------------- 输出同步（记录已写值，仅变化时下发） ----------------

        private int _lastBitsPattern = -1;
        private ushort _lastPartNumber = 0xFFFF;
        private readonly ushort[] _lastExtraOutputs = new ushort[HostOutputs.ExtraOutputCount];

        private void SyncWords(NetworkStream stream, HostOutputs outputs)
        {
            PlcAddressEntry eHostPn = _connection.FindAddress("HostPartNumber");
            bool changed = outputs.PartNumber != _lastPartNumber;
            if (!changed)
            {
                for (int i = 0; i < HostOutputs.ExtraOutputCount; i++)
                {
                    if (outputs.ExtraOutputs[i] != _lastExtraOutputs[i])
                    {
                        changed = true;
                        break;
                    }
                }
            }
            if (!changed)
            {
                return;
            }
            ushort[] block = new ushort[1 + HostOutputs.ExtraOutputCount];
            block[0] = outputs.PartNumber;
            Array.Copy(outputs.ExtraOutputs, 0, block, 1, HostOutputs.ExtraOutputCount);
            string ack = UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildWriteWords(Device, eHostPn.Address, block));
            UpperLinkProtocol.ThrowIfError(ack);
            if (!UpperLinkProtocol.IsOk(ack))
            {
                throw new IOException("料号写入失败（\"" + ack + "\"）");
            }
            _lastPartNumber = outputs.PartNumber;
            Array.Copy(outputs.ExtraOutputs, _lastExtraOutputs, HostOutputs.ExtraOutputCount);
        }

        private void SyncBits(NetworkStream stream, HostOutputs outputs)
        {
            PlcAddressEntry eOnline = _connection.FindAddress("Online");
            int pattern = 0;
            if (outputs.Online) pattern |= 0x01;
            if (outputs.Heartbeat) pattern |= 0x02;
            if (outputs.CaptureDone) pattern |= 0x04;
            if (outputs.Ok) pattern |= 0x08;
            if (outputs.Ng) pattern |= 0x10;
            if (outputs.Empty) pattern |= 0x20;
            if (outputs.DetectionDone) pattern |= 0x40;
            if (pattern == _lastBitsPattern)
            {
                return;
            }
            // 位信号打包到字中写入（与欧姆龙 D120 位字同理）
            ushort hostBits = (ushort)pattern;
            string ack = UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildWriteWord(Device, eOnline.Address, hostBits));
            UpperLinkProtocol.ThrowIfError(ack);
            if (!UpperLinkProtocol.IsOk(ack))
            {
                throw new IOException("位字写入失败（\"" + ack + "\"）");
            }
            _lastBitsPattern = pattern;
        }

        // ---------------------------------------------------------------
        // 连接清理
        // ---------------------------------------------------------------

        private void CloseConnection(bool sendDisconnect)
        {
            TcpClient client = _client;
            _client = null;
            if (client == null)
            {
                return;
            }
            try
            {
                if (sendDisconnect && client.Connected)
                {
                    NetworkStream stream = client.GetStream();
                    stream.WriteTimeout = 500;
                    stream.ReadTimeout = 500;
                    UpperLinkProtocol.Execute(stream, UpperLinkProtocol.BuildDisconnect());
                }
            }
            catch
            {
            }
            try
            {
                client.Close();
            }
            catch
            {
            }
            _lastBitsPattern = -1;                     // 重连后强制重写全部输出
            _lastPartNumber = 0xFFFF;
            for (int i = 0; i < _lastExtraOutputs.Length; i++)
            {
                _lastExtraOutputs[i] = 0xFFFF;
            }
            lock (_outputLock)
            {
                _outputsDirty = _pendingOutputs != null;
            }
        }

        // ---------------------------------------------------------------
        // 事件触发
        // ---------------------------------------------------------------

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
