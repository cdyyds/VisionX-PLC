using System;
using System.Threading;
using VisionX.Communication;
using VisionX.Data;
using VisionX.Vision;

namespace VisionX.Core
{
    /// <summary>
    /// 握手状态机（每通道独立实例）：管理“触发→拍照→推理→结果→复位”完整时序。
    ///
    /// 信号模型：
    ///   状态（上位机→PLC）：联机 Online（启动=1/停止=0）、心跳 Heartbeat（1s 翻转，PLC 监视跳变）
    ///   输入（PLC→上位机）：触发 Trigger + 拍照序号 / 料号 / SN
    ///   输出（上位机→PLC）：拍照完成 CaptureDone、检测完成 DetectionDone、OK、NG、空料 Empty、上位机料号
    ///
    /// 时序：PLC 置 Trigger → 上位机拍照取像（CaptureTimeMs）
    ///       → 置位 CaptureDone → 视觉推理 → 写入 OK/NG + 置位 DetectionDone
    ///       → PLC 读取结果并复位 Trigger → 上位机复位全部结果信号，回合完成。
    /// 遵循“谁置位，谁复位”原则。
    /// </summary>
    public sealed class HandshakeController : IDisposable
    {
        private enum HsState
        {
            Idle,
            Capturing,          // 拍照取像中（等待 CaptureTimeMs）
            Detecting,          // 推理中（CaptureDone 已置位，等待视觉结果）
            ResultReady         // 结果就绪（DetectionDone+OK/NG 已写入，等待 PLC 复位）
        }

        private readonly IPlcChannel _channel;
        private readonly IVisionEngine _vision;
        private readonly AppSettings _settings;
        private readonly object _stateLock = new object();

        private HsState _state = HsState.Idle;
        private readonly HostOutputs _outputs = new HostOutputs();
        private PlcInputs _lastInputs = new PlcInputs();
        private TriggerRecord _currentRecord;
        private DateTime _stateEntry = DateTime.Now;
        private Timer _heartbeatTimer;
        private Timer _watchdogTimer;
        private bool _started;

        // ---------------- 统计 ----------------
        private int _totalCount;
        private int _okCount;
        private int _ngCount;

        /// <summary>一次检测流程完成（PLC 复位触发）时触发，回调在通讯/看门狗线程。</summary>
        public event Action<TriggerRecord> TriggerCompleted;

        /// <summary>状态机状态文本变化。回调在通讯/看门狗线程。</summary>
        public event Action<string> StateChanged;

        /// <summary>异常/告警信息。回调在通讯/看门狗线程。</summary>
        public event Action<string> WarningRaised;

        public HandshakeController(IPlcChannel channel, IVisionEngine vision, AppSettings settings)
        {
            _channel = channel;
            _vision = vision;
            _settings = settings;
        }

        public IPlcChannel Channel
        {
            get { return _channel; }
        }

        public string StateText { get; private set; } = "未启动";

        public PlcInputs LastInputs
        {
            get
            {
                lock (_stateLock)
                {
                    return _lastInputs.Clone();
                }
            }
        }

        public HostOutputs LastOutputs
        {
            get
            {
                lock (_stateLock)
                {
                    return _outputs.Clone();
                }
            }
        }

        /// <summary>最近一次视觉检测耗时 ms（0=尚未检测）。</summary>
        public int LastInferenceMs { get; private set; }

        public int TotalCount
        {
            get { return _totalCount; }
        }

        public int OkCount
        {
            get { return _okCount; }
        }

        public int NgCount
        {
            get { return _ngCount; }
        }

        public void Start()
        {
            lock (_stateLock)
            {
                if (_started)
                {
                    return;
                }
                _started = true;
                _channel.InputsUpdated += OnInputs;
                _channel.Connected += OnChannelConnected;
                _channel.Disconnected += OnChannelDisconnected;
                int heartbeatPeriod = Math.Max(100, _settings.HeartbeatPeriodMs);
                _heartbeatTimer = new Timer(FlipHeartbeat, null, heartbeatPeriod, heartbeatPeriod);
                _watchdogTimer = new Timer(WatchdogTick, null, 200, 200);
                _state = HsState.Idle;
                _outputs.Online = false;                     // 启动时不预置联机，等连接建立后由 OnChannelConnected 置位
                _outputs.Heartbeat = false;                  // 心跳仅在连接建立后翻转
                SetStateLocked("等待连接");
                _channel.Start();
                _channel.CommitOutputs(_outputs);
                Logger.Info(_channel.Name, "握手控制器启动（等待通道连接后置联机/心跳）");
            }
        }

        public void Stop()
        {
            lock (_stateLock)
            {
                if (!_started)
                {
                    return;
                }
                _started = false;
                _channel.InputsUpdated -= OnInputs;
                _channel.Connected -= OnChannelConnected;
                _channel.Disconnected -= OnChannelDisconnected;
                if (_heartbeatTimer != null)
                {
                    _heartbeatTimer.Dispose();
                    _heartbeatTimer = null;
                }
                if (_watchdogTimer != null)
                {
                    _watchdogTimer.Dispose();
                    _watchdogTimer = null;
                }
                _state = HsState.Idle;
                _currentRecord = null;
                _outputs.Online = false;                     // 停止通讯：写 0 表示上位机未就绪
                _outputs.Heartbeat = false;                  // 停止心跳翻转
                _outputs.CaptureDone = false;
                _outputs.DetectionDone = false;
                _outputs.Ok = false;
                _outputs.Ng = false;
                _outputs.Empty = false;
                SetStateLocked("已停止");
                _channel.CommitOutputs(_outputs);            // 通道仍连接，最后一次同步
            }
            _channel.Stop();
            Logger.Info(_channel.Name, "握手控制器停止（联机信号已复位）");
        }

        public void Dispose()
        {
            Stop();
        }

        // ---------------------------------------------------------------
        // 通道事件处理（通讯线程回调，轻量非阻塞）
        // ---------------------------------------------------------------

        private void OnChannelConnected(object sender, EventArgs e)
        {
            lock (_stateLock)
            {
                _outputs.Online = true;                      // 重连后恢复就绪信号
                _state = HsState.Idle;
                _currentRecord = null;
                SetStateLocked("就绪");
                _channel.CommitOutputs(_outputs);
            }
        }

        private void OnChannelDisconnected(object sender, EventArgs e)
        {
            lock (_stateLock)
            {
                // 断线后动作：复位自身所有输出信号（联机/心跳随连接丢失自动失效）
                _outputs.Online = false;
                _outputs.Heartbeat = false;
                _outputs.CaptureDone = false;
                _outputs.DetectionDone = false;
                _outputs.Ok = false;
                _outputs.Ng = false;
                _outputs.Empty = false;
                _state = HsState.Idle;
                if (_currentRecord != null)
                {
                    _currentRecord.Note = "流程中断：通讯断线";
                    RaiseTriggerCompleted(_currentRecord);
                    _currentRecord = null;
                }
                SetStateLocked("断线");
                _channel.CommitOutputs(_outputs);
            }
        }

        private void OnInputs(object sender, PlcInputs inputs)
        {
            lock (_stateLock)
            {
                bool commit = false;

                switch (_state)
                {
                    case HsState.Idle:
                        if (inputs.Trigger && !_lastInputs.Trigger)
                        {
                            if (HandleNewTrigger(inputs))
                            {
                                commit = true;
                            }
                        }
                        break;

                    case HsState.ResultReady:
                        if (!inputs.Trigger && _lastInputs.Trigger)
                        {
                            // PLC 已读取结果并复位触发 → 上位机复位全部结果信号，回到 Idle
                            _outputs.CaptureDone = false;
                            _outputs.DetectionDone = false;
                            _outputs.Ok = false;
                            _outputs.Ng = false;
                            _outputs.Empty = false;
                            commit = true;
                            _state = HsState.Idle;
                            SetStateLocked("就绪");
                            if (_currentRecord != null)
                            {
                                _currentRecord.Completed = true;
                                RaiseTriggerCompleted(_currentRecord);
                                _currentRecord = null;
                            }
                        }
                        break;
                }

                _lastInputs = inputs.Clone();

                if (commit)
                {
                    _channel.CommitOutputs(_outputs);
                }
            }
        }

        /// <summary>处理新触发（上升沿）：记录拍照序号/料号/SN，进入拍照取像阶段。
        /// 拍照取像由 CaptureTimeMs 配置决定，取像完成后置位 CaptureDone 并启动视觉推理。</summary>
        private bool HandleNewTrigger(PlcInputs inputs)
        {
            if (!_channel.IsConnected)
            {
                RaiseWarning("收到触发但通道未连接，忽略");
                return false;
            }

            TriggerRecord record = new TriggerRecord();
            record.ChannelName = _channel.Name;
            record.TriggerTime = DateTime.Now;
            record.PhotoIndex = inputs.PhotoIndex;
            record.PartNumber = inputs.PartNumber;
            record.SerialNumber = inputs.SerialNumber;
            _currentRecord = record;

            _state = HsState.Capturing;
            _stateEntry = DateTime.Now;
            SetStateLocked("拍照取像中");
            _totalCount++;

            int captureMs = Math.Max(10, _settings.CaptureTimeMs);
            Logger.Info(_channel.Name, "收到触发（拍照序号 " + inputs.PhotoIndex
                + "，料号 " + inputs.PartNumber + "，SN " + inputs.SerialNumber
                + "），开始拍照取像（" + captureMs + "ms）");

            // 拍照取像异步执行，完成后在 OnCaptureDone 中置位 CaptureDone 并启动视觉推理
            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                Thread.Sleep(captureMs);
                OnCaptureDone();
            });
            return false;
        }

        /// <summary>拍照取像完成回调（线程池线程）：置位 CaptureDone，启动视觉推理。</summary>
        private void OnCaptureDone()
        {
            lock (_stateLock)
            {
                if (_state != HsState.Capturing)
                {
                    Logger.Warn(_channel.Name, "拍照完成回调到达但状态已离开 Capturing，丢弃");
                    return;
                }
                _state = HsState.Detecting;
                _stateEntry = DateTime.Now;
                _outputs.CaptureDone = true;
                SetStateLocked("检测中");
                Logger.Info(_channel.Name, "拍照取像完成，CaptureDone 已置位，启动视觉推理");
                _channel.CommitOutputs(_outputs);
            }
            _vision.RunAsync(OnVisionDone);
        }

        /// <summary>视觉推理完成回调（线程池线程）：写入结果位并置位 DetectionDone。</summary>
        private void OnVisionDone(VisionResult result)
        {
            lock (_stateLock)
            {
                if (_state != HsState.Detecting)
                {
                    Logger.Warn(_channel.Name, "视觉结果迟到（状态已离开 Detecting），丢弃");
                    return;
                }
                WriteResult(result);
            }
        }

        /// <summary>写入结果位与料号并置位 DetectionDone（调用方持锁）。</summary>
        private void WriteResult(VisionResult result)
        {
            if (_currentRecord != null)
            {
                _currentRecord.CaptureTime = DateTime.Now;
                _currentRecord.InferenceMs = result.InferenceMs;
                _currentRecord.ResultCode = result.Code;
                _currentRecord.ResultTime = DateTime.Now;
                _currentRecord.Note = result.Note;
                _outputs.PartNumber = _currentRecord.PartNumber;   // 回显本次触发料号
            }
            LastInferenceMs = result.InferenceMs;
            _outputs.Ok = ResultCodes.IsOk(result.Code);
            _outputs.Ng = !_outputs.Ok;
            _outputs.Empty = result.Code == ResultCodes.NgMissingPart;
            _outputs.DetectionDone = true;
            _state = HsState.ResultReady;
            _stateEntry = DateTime.Now;
            SetStateLocked("结果就绪");

            if (_outputs.Ok)
            {
                _okCount++;
            }
            else
            {
                _ngCount++;
            }
            Logger.Info(_channel.Name, "检测结果已写入（码 " + result.Code + " "
                + ResultCodes.GetDescription(result.Code) + "，推理耗时 " + result.InferenceMs + "ms"
                + (_outputs.Empty ? "，空料" : "") + "），DetectionDone 已置位");

            _channel.CommitOutputs(_outputs);
        }

        // ---------------------------------------------------------------
        // 心跳翻转（1s）与超时看门狗（200ms）
        // ---------------------------------------------------------------

        /// <summary>心跳：每周期翻转一次写入心跳地址，PLC 监视跳变判定心跳报警。
        /// 断线状态下不翻转并复位为 false，避免向已断开的 PLC 写入心跳。</summary>
        private void FlipHeartbeat(object state)
        {
            lock (_stateLock)
            {
                if (!_started)
                {
                    return;
                }
                if (!_channel.IsConnected)
                {
                    // 断线状态下不翻转心跳，复位为 false
                    if (_outputs.Heartbeat)
                    {
                        _outputs.Heartbeat = false;
                        _channel.CommitOutputs(_outputs);
                    }
                    return;
                }
                _outputs.Heartbeat = !_outputs.Heartbeat;
                _channel.CommitOutputs(_outputs);
            }
        }

        private void WatchdogTick(object state)
        {
            lock (_stateLock)
            {
                if (!_started)
                {
                    return;
                }
                double elapsed = (DateTime.Now - _stateEntry).TotalMilliseconds;
                if (_state == HsState.Capturing && elapsed > _settings.CaptureTimeMs * 5)
                {
                    // 拍照取像严重超时（CaptureTimeMs 的 5 倍）：异常，强制进入检测阶段
                    Logger.Warn(_channel.Name, "拍照取像严重超时（" + (int)elapsed + "ms），强制进入检测阶段");
                    RaiseWarning("拍照取像异常超时");
                    OnCaptureDone();
                }
                else if (_state == HsState.Detecting && elapsed > _settings.CaptureTimeoutMs)
                {
                    // 视觉推理超时：按 NG 处理
                    Logger.Warn(_channel.Name, "视觉推理超时（" + _settings.CaptureTimeoutMs + "ms），按 NG 处理");
                    VisionResult timeoutResult = new VisionResult();
                    timeoutResult.Code = ResultCodes.NgTimeout;
                    timeoutResult.InferenceMs = (int)elapsed;
                    timeoutResult.Note = "视觉推理超时";
                    WriteResult(timeoutResult);
                    RaiseWarning("视觉推理超时，按 NG 处理");
                }
                else if (_state == HsState.ResultReady && elapsed > _settings.ResultAckTimeoutMs)
                {
                    Logger.Warn(_channel.Name, "等待 PLC 复位触发超时（" + _settings.ResultAckTimeoutMs + "ms），保持结果等待");
                    RaiseWarning("等待 PLC 读取结果超时");
                    _stateEntry = DateTime.Now;              // 只提示一次，避免刷屏
                }
            }
        }

        // ---------------------------------------------------------------
        // 事件与状态
        // ---------------------------------------------------------------

        private void SetStateLocked(string text)
        {
            if (StateText != text)
            {
                StateText = text;
                Action<string> handler = StateChanged;
                if (handler != null)
                {
                    try
                    {
                        handler(text);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void RaiseTriggerCompleted(TriggerRecord record)
        {
            Action<TriggerRecord> handler = TriggerCompleted;
            if (handler != null)
            {
                try
                {
                    handler(record);
                }
                catch
                {
                }
            }
        }

        private void RaiseWarning(string message)
        {
            Action<string> handler = WarningRaised;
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
    }
}
