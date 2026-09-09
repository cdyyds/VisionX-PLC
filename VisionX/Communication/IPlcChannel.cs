using System;
using VisionX.Core;

namespace VisionX.Communication
{
    /// <summary>
    /// 统一 PLC 通道抽象层：将 EtherNet/IP（隐式自动刷新）与 FINS/TCP（显式轮询读写）
    /// 的协议差异封装在底层，业务层只面对统一的输入/输出镜像。
    /// </summary>
    public interface IPlcChannel : IDisposable
    {
        /// <summary>通道显示名称（如“通道1 基恩士”）</summary>
        string Name { get; }

        /// <summary>协议显示名称（EtherNet/IP / FINS/TCP / 仿真）</summary>
        string ProtocolName { get; }

        /// <summary>当前是否已建立连接（含握手完成）</summary>
        bool IsConnected { get; }

        /// <summary>连接成功（含重连成功）时触发。回调在通道线程。</summary>
        event EventHandler Connected;

        /// <summary>连接断开时触发。回调在通道线程。</summary>
        event EventHandler Disconnected;

        /// <summary>输入区数据刷新（值发生变化时）。回调在通道线程，处理必须轻量非阻塞。</summary>
        event EventHandler<PlcInputs> InputsUpdated;

        /// <summary>启动通道（内部创建连接/轮询/重连线程）</summary>
        void Start();

        /// <summary>停止通道并释放通讯资源</summary>
        void Stop();

        /// <summary>
        /// 把输出镜像提交到 PLC：EIP 通道仅更新共享缓冲（下一 RPI 周期自动发出）；
        /// FINS 通道记录待写数据，在轮询周期内以 0102 命令写入 D 区。
        /// </summary>
        void CommitOutputs(HostOutputs outputs);
    }
}
