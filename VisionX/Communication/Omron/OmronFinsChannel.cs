using System;
using System.Net.Sockets;
using System.Threading;
using VisionX.Core;
using VisionX.Data;

namespace VisionX.Communication.Omron
{
    /// <summary>
    /// 欧姆龙 FINS/TCP 通道：
    /// 连接（节点号通知握手）→ 周期轮询读输入区 → 输出镜像变化时写输出区。
    /// 断线后按指数退避自动重连（500ms→1s→2s→…→30s 封顶）。
    /// 地址区域（D/E）和具体地址由 PlcConnectionConfig.MemoryArea + AddressMap 配置。
    /// 写入顺序：数据字在前、位字在后，保证 CaptureDone 置位时料号已写入。
    /// </summary>
    public sealed class OmronFinsChannel : IPlcChannel
    {
        // ---------------- 区域代码选择 ----------------
        private byte AreaCode
        {
            get { return _connection.MemoryArea == "E" ? FinsProtocol.AreaCodeE : FinsProtocol.AreaCodeD; }
        }

        private readonly PlcConnectionConfig _connection;
        private readonly AppSettings _settings;
        private readonly object _ioLock = new object();
        private Thread _workerThread;
        private volatile bool _running;
        private TcpClient _client;
        private NetworkStream _stream;
        private volatile bool _connected;
        private byte _sid;
        private byte _srcNode;                            // SA1：握手分配的本地节点号
        private byte _dstNode;                            // DA1：握手确认的 PLC 节点号
        private bool _firstRead = true;
        private int _reconnectDelay;
        private PlcInputs _lastInputs = new PlcInputs();
        private HostOutputs _pendingOutputs;
        private HostOutputs _lastWritten = new HostOutputs();

        public event EventHandler Connected;
        public event EventHandler Disconnected;
        public event EventHandler<PlcInputs> InputsUpdated;

        public OmronFinsChannel(PlcConnectionConfig connection, AppSettings settings)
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
            get { return "FINS/TCP " + _connection.Ip + ":" + _connection.Port; }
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
            _reconnectDelay = Math.Max(100, _settings.ReconnectBaseMs);
            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.Name = "OmronFinsWorker";
            _workerThread.Start();
            Logger.Info(Name, "通道启动（FINS/TCP " + _connection.Ip + ":" + _connection.Port
                + "，本地节点 " + _connection.FinsLocalNode + "，PLC 节点 " + _connection.FinsPlcNode
                + "，轮询 " + _connection.PollMs + "ms）");
        }

        public void Stop()
        {
            _running = false;
            CloseConnection(false);
            Thread worker = _workerThread;
            if (worker != null && worker.IsAlive)
            {
                try
                {
                    worker.Join(1500);
                }
                catch
                {
                }
            }
            _workerThread = null;
            Logger.Info(Name, "通道停止");
        }

        public void CommitOutputs(HostOutputs outputs)
        {
            if (outputs == null)
            {
                return;
            }
            lock (_ioLock)
            {
                _pendingOutputs = outputs.Clone();
            }
        }

        public void Dispose()
        {
            Stop();
        }

        // ---------------------------------------------------------------
        // 工作线程：连接管理 + 轮询读写
        // ---------------------------------------------------------------

        private void WorkerLoop()
        {
            while (_running)
            {
                if (!_connected)
                {
                    TryConnect();
                    if (!_connected)
                    {
                        if (!_running)
                        {
                            break;
                        }
                        Thread.Sleep(Math.Min(_reconnectDelay, _settings.ReconnectMaxMs));
                        _reconnectDelay = Math.Min(_reconnectDelay * 2, _settings.ReconnectMaxMs);
                    }
                    continue;
                }

                try
                {
                    PollOnce();
                    Thread.Sleep(Math.Max(10, _connection.PollMs));
                }
                catch (Exception ex)
                {
                    HandleDisconnect("轮询异常: " + ex.Message);
                }
            }
        }

        private void TryConnect()
        {
            try
            {
                _client = new TcpClient();
                _client.NoDelay = true;
                _client.ReceiveTimeout = Math.Max(1000, _connection.PollMs * 4);
                _client.SendTimeout = 1000;
                _client.Connect(_connection.Ip, _connection.Port);
                _stream = _client.GetStream();

                // FINS/TCP 节点号通知握手（Command=0x0000/0x0001）
                byte[] request = FinsProtocol.BuildNodeAddressRequest(_connection.FinsLocalNode);
                _stream.Write(request, 0, request.Length);
                byte[] response = FinsProtocol.ReadFrame(_stream);
                byte clientNode;
                byte serverNode;
                if (!FinsProtocol.TryParseNodeAddressResponse(response, out clientNode, out serverNode))
                {
                    throw new Exception("FINS/TCP 握手失败（节点号通知响应错误）");
                }
                // 以握手结果为准：服务器未分配/未上报时回退到配置值
                _srcNode = clientNode != 0 ? clientNode : _connection.FinsLocalNode;
                _dstNode = serverNode != 0 ? serverNode : _connection.FinsPlcNode;

                _connected = true;
                _firstRead = true;
                _reconnectDelay = Math.Max(100, _settings.ReconnectBaseMs);
                lock (_ioLock)
                {
                    _lastWritten = new HostOutputs();    // 重连后全量重写输出区
                }
                Logger.Info(Name, "已连接 PLC（PLC 节点 " + _dstNode + "，本地节点 " + _srcNode + "），握手成功");
                OnConnected();
            }
            catch (Exception ex)
            {
                Logger.Warn(Name, "连接失败: " + ex.Message + "，" + _reconnectDelay + "ms 后重试");
                CloseConnection(false);
            }
        }

        private void PollOnce()
        {
            // 从地址映射获取输入区布局
            PlcAddressEntry eTrigger = _connection.FindAddress("Trigger");
            PlcAddressEntry ePhotoIndex = _connection.FindAddress("PhotoIndex");
            PlcAddressEntry ePartNumber = _connection.FindAddress("PartNumber");
            PlcAddressEntry eExtra0 = _connection.FindAddress("ExtraInputs[0]");
            PlcAddressEntry eExtra1 = _connection.FindAddress("ExtraInputs[1]");
            PlcAddressEntry eSn = _connection.FindAddress("SerialNumber");

            // 计算输入区范围（从最小地址到最大地址+字数）
            int inputBase = eTrigger.Address;
            int inputEnd = eSn.Address + PlcInputs.SnWordCount;
            int readWordCount = inputEnd - inputBase;

            // 1) 轮询读取输入区
            byte[] readRequest = FinsProtocol.BuildMemoryRead(
                _srcNode, _dstNode, AreaCode,
                (ushort)inputBase, (ushort)readWordCount, NextSid());
            byte[] readResponse = Transact(readRequest);
            ushort[] words;
            if (!FinsProtocol.TryParseMemoryReadResponse(readResponse, readWordCount, out words))
            {
                throw new Exception("FINS 读区响应异常");
            }

            PlcInputs inputs = new PlcInputs();
            inputs.Trigger = (words[eTrigger.Address - inputBase] & (1 << eTrigger.BitIndex)) != 0;
            inputs.PhotoIndex = words[ePhotoIndex.Address - inputBase];
            inputs.PartNumber = words[ePartNumber.Address - inputBase];
            inputs.ExtraInputs[0] = words[eExtra0.Address - inputBase];
            inputs.ExtraInputs[1] = words[eExtra1.Address - inputBase];
            ushort[] snWords = new ushort[PlcInputs.SnWordCount];
            Array.Copy(words, eSn.Address - inputBase, snWords, 0, PlcInputs.SnWordCount);
            inputs.SerialNumber = SnCodec.Unpack(snWords, _connection.SnHighByteFirst);

            if (_firstRead || !inputs.ValueEquals(_lastInputs))
            {
                _lastInputs = inputs;
                _firstRead = false;
                OnInputs(inputs);
            }

            // 2) 写入发生变化的输出区数据（数据字在前、位字在后）
            HostOutputs pending;
            lock (_ioLock)
            {
                pending = _pendingOutputs;
            }
            if (pending != null)
            {
                WriteDiff(pending);
            }
        }

        /// <summary>
        /// 写入发生变化的输出区。顺序：数据字在前，位字在后，
        /// 保证 CaptureDone 置位时上位机料号已经写入 PLC。
        /// </summary>
        private void WriteDiff(HostOutputs outputs)
        {
            PlcAddressEntry eHostPn = _connection.FindAddress("HostPartNumber");
            PlcAddressEntry eExtraOut0 = _connection.FindAddress("ExtraOutputs[0]");
            PlcAddressEntry eExtraOut1 = _connection.FindAddress("ExtraOutputs[1]");
            PlcAddressEntry eBits = _connection.FindAddress("Online");

            // 数据字：上位机料号 + 预留输出
            bool dataChanged = _lastWritten.PartNumber != outputs.PartNumber;
            if (!dataChanged)
            {
                for (int i = 0; i < HostOutputs.ExtraOutputCount; i++)
                {
                    if (_lastWritten.ExtraOutputs[i] != outputs.ExtraOutputs[i])
                    {
                        dataChanged = true;
                        break;
                    }
                }
            }
            if (dataChanged)
            {
                ushort[] block = new ushort[1 + HostOutputs.ExtraOutputCount];
                block[0] = outputs.PartNumber;
                Array.Copy(outputs.ExtraOutputs, 0, block, 1, HostOutputs.ExtraOutputCount);
                WriteWords((ushort)eHostPn.Address, block);
                _lastWritten.PartNumber = outputs.PartNumber;
                Array.Copy(outputs.ExtraOutputs, _lastWritten.ExtraOutputs, HostOutputs.ExtraOutputCount);
            }

            // 位字（联机/心跳/拍照完成/检测完成/OK/NG/空料）—— 最后写入
            bool bitsChanged = _lastWritten.Online != outputs.Online
                || _lastWritten.Heartbeat != outputs.Heartbeat
                || _lastWritten.CaptureDone != outputs.CaptureDone
                || _lastWritten.DetectionDone != outputs.DetectionDone
                || _lastWritten.Ok != outputs.Ok
                || _lastWritten.Ng != outputs.Ng
                || _lastWritten.Empty != outputs.Empty;
            if (bitsChanged)
            {
                ushort hostBits = PackHostBits(outputs);
                WriteWords((ushort)eBits.Address, new ushort[] { hostBits });
                _lastWritten.Online = outputs.Online;
                _lastWritten.Heartbeat = outputs.Heartbeat;
                _lastWritten.CaptureDone = outputs.CaptureDone;
                _lastWritten.DetectionDone = outputs.DetectionDone;
                _lastWritten.Ok = outputs.Ok;
                _lastWritten.Ng = outputs.Ng;
                _lastWritten.Empty = outputs.Empty;
            }
        }

        private static ushort PackHostBits(HostOutputs outputs)
        {
            ushort bits = 0;
            if (outputs.Online) bits |= 0x0001;
            if (outputs.Heartbeat) bits |= 0x0002;
            if (outputs.CaptureDone) bits |= 0x0004;
            if (outputs.Ok) bits |= 0x0008;
            if (outputs.Ng) bits |= 0x0010;
            if (outputs.Empty) bits |= 0x0020;
            if (outputs.DetectionDone) bits |= 0x0040;
            return bits;
        }

        private void WriteWords(ushort startWord, ushort[] words)
        {
            byte[] request = FinsProtocol.BuildMemoryWrite(
                _srcNode, _dstNode, AreaCode,
                startWord, words, NextSid());
            byte[] response = Transact(request);
            if (!FinsProtocol.TryParseMemoryWriteResponse(response))
            {
                throw new Exception("FINS 写 " + startWord + " 响应异常（EndCode != 0）");
            }
        }

        /// <summary>发送请求并读取应答（FINS/TCP 同一连接上请求-应答一一对应）。</summary>
        private byte[] Transact(byte[] request)
        {
            NetworkStream stream = _stream;
            if (stream == null)
            {
                throw new InvalidOperationException("连接未建立");
            }
            lock (_ioLock)
            {
                stream.Write(request, 0, request.Length);
                return FinsProtocol.ReadFrame(stream);
            }
        }

        private byte NextSid()
        {
            _sid++;
            if (_sid == 0)
            {
                _sid = 1;
            }
            return _sid;
        }

        private void HandleDisconnect(string reason)
        {
            if (!_connected)
            {
                return;
            }
            Logger.Warn(Name, "连接断开（" + reason + "），启动自动重连");
            CloseConnection(true);
        }

        private void CloseConnection(bool raiseEvent)
        {
            bool wasConnected = _connected;
            _connected = false;
            try
            {
                if (_stream != null)
                {
                    _stream.Close();
                }
            }
            catch
            {
            }
            try
            {
                if (_client != null)
                {
                    _client.Close();
                }
            }
            catch
            {
            }
            _stream = null;
            _client = null;
            if (raiseEvent && wasConnected)
            {
                OnDisconnected();
            }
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
