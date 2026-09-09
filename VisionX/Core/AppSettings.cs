using System;
using System.IO;
using System.Xml.Serialization;

namespace VisionX.Core
{
    /// <summary>PLC 通讯协议类型。</summary>
    public static class PlcProtocols
    {
        public const string KeyenceUpperLink = "基恩士 KV 上位链路";
        public const string OmronFins = "欧姆龙 FINS/TCP";

        public static readonly string[] All = new string[] { KeyenceUpperLink, OmronFins };
    }

    /// <summary>
    /// 一条 PLC 通讯地址映射条目：信号名 + 方向 + 字地址 + 字内位 + 字数。
    /// 地址区域由 PlcConnectionConfig.MemoryArea 统一指定。
    /// </summary>
    public sealed class PlcAddressEntry
    {
        /// <summary>信号名（如 "Trigger"、"Online"、"PhotoIndex" 等）</summary>
        public string Signal = "";

        /// <summary>方向："Input"（PLC→上位机）或 "Output"（上位机→PLC）</summary>
        public string Direction = "Input";

        /// <summary>字地址（十进制，如 100 表示 DM100 / D100 / E100）</summary>
        public int Address;

        /// <summary>字内位索引（-1=整字, 0~15=字内位，如 0 = bit00）</summary>
        public int BitIndex = -1;

        /// <summary>连续字数（1=单字, 8=SN 字符串块）</summary>
        public int WordCount = 1;

        /// <summary>说明</summary>
        public string Note = "";

        public PlcAddressEntry Clone()
        {
            return new PlcAddressEntry
            {
                Signal = Signal,
                Direction = Direction,
                Address = Address,
                BitIndex = BitIndex,
                WordCount = WordCount,
                Note = Note
            };
        }
    }

    /// <summary>
    /// 默认地址映射工厂：基恩士和欧姆龙共用同一编号布局（100~123），
    /// 仅 MemoryArea 前缀不同（DM/EM 或 D/E）。
    /// </summary>
    public static class PlcAddressMapDefaults
    {
        /// <summary>创建 15 条默认地址映射。</summary>
        public static PlcAddressEntry[] CreateDefault()
        {
            return new PlcAddressEntry[]
            {
                new PlcAddressEntry { Signal = "Trigger",         Direction = "Input",  Address = 100, BitIndex = 0,  WordCount = 1, Note = "触发拍照请求，上升沿有效" },
                new PlcAddressEntry { Signal = "PhotoIndex",      Direction = "Input",  Address = 101, BitIndex = -1, WordCount = 1, Note = "拍照序号（每次触发 +1，防丢校验）" },
                new PlcAddressEntry { Signal = "PartNumber",      Direction = "Input",  Address = 102, BitIndex = -1, WordCount = 1, Note = "PLC 给出的当前料号" },
                new PlcAddressEntry { Signal = "ExtraInputs[0]",  Direction = "Input",  Address = 103, BitIndex = -1, WordCount = 1, Note = "预留输入（配方号等）" },
                new PlcAddressEntry { Signal = "ExtraInputs[1]",  Direction = "Input",  Address = 104, BitIndex = -1, WordCount = 1, Note = "预留输入（工位号等）" },
                new PlcAddressEntry { Signal = "SerialNumber",   Direction = "Input",  Address = 105, BitIndex = -1, WordCount = 8, Note = "SN 字符串（8 字 16 字符 ASCII）" },
                new PlcAddressEntry { Signal = "Online",          Direction = "Output", Address = 120, BitIndex = 0,  WordCount = 1, Note = "联机/就绪（启动写 1，停止写 0）" },
                new PlcAddressEntry { Signal = "Heartbeat",       Direction = "Output", Address = 120, BitIndex = 1,  WordCount = 1, Note = "心跳（每 1s 写 1/0 翻转）" },
                new PlcAddressEntry { Signal = "CaptureDone",     Direction = "Output", Address = 120, BitIndex = 2,  WordCount = 1, Note = "拍照完成反馈（取像完成后置位）" },
                new PlcAddressEntry { Signal = "Ok",             Direction = "Output", Address = 120, BitIndex = 3,  WordCount = 1, Note = "检测结果 OK" },
                new PlcAddressEntry { Signal = "Ng",             Direction = "Output", Address = 120, BitIndex = 4,  WordCount = 1, Note = "检测结果 NG" },
                new PlcAddressEntry { Signal = "Empty",           Direction = "Output", Address = 120, BitIndex = 5,  WordCount = 1, Note = "空料信号" },
                new PlcAddressEntry { Signal = "DetectionDone",   Direction = "Output", Address = 120, BitIndex = 6,  WordCount = 1, Note = "检测完成反馈（结果写入后置位）" },
                new PlcAddressEntry { Signal = "HostPartNumber",  Direction = "Output", Address = 121, BitIndex = -1, WordCount = 1, Note = "上位机料号（先于位信号写入）" },
                new PlcAddressEntry { Signal = "ExtraOutputs[0]", Direction = "Output", Address = 122, BitIndex = -1, WordCount = 1, Note = "预留输出（NG 分类码等）" },
                new PlcAddressEntry { Signal = "ExtraOutputs[1]", Direction = "Output", Address = 123, BitIndex = -1, WordCount = 1, Note = "预留输出（处理耗时等）" }
            };
        }

        /// <summary>根据协议获取默认 MemoryArea。</summary>
        public static string DefaultArea(string protocol)
        {
            return protocol == PlcProtocols.OmronFins ? "D" : "DM";
        }
    }

    /// <summary>
    /// 一条 PLC 通讯连接配置：协议 + 网络参数 + 轮询周期 + 地址映射。
    /// 相机（检测项目）按需选择其中一个连接。
    /// </summary>
    public sealed class PlcConnectionConfig
    {
        /// <summary>连接名称（唯一，相机按名称引用）</summary>
        public string Name = "连接1";

        /// <summary>协议（PlcProtocols.KeyenceUpperLink / OmronFins）</summary>
        public string Protocol = PlcProtocols.KeyenceUpperLink;

        /// <summary>启用本连接</summary>
        public bool Enabled = true;

        /// <summary>仿真模式（无硬件联调，使用内置模拟 PLC 通道）</summary>
        public bool Simulated = true;

        /// <summary>PLC IP 地址</summary>
        public string Ip = "192.168.0.10";

        /// <summary>TCP 端口（KV 上位链路默认 8501，FINS/TCP 默认 9600）</summary>
        public int Port = 8501;

        /// <summary>轮询周期 ms（建议 40~100）</summary>
        public int PollMs = 50;

        /// <summary>FINS 源节点号（SA1），0=连接握手时由 PLC 自动分配（仅欧姆龙）</summary>
        public byte FinsLocalNode = 0;

        /// <summary>FINS 目标节点号（DA1，通常为 IP 末段，握手后自动校正；仅欧姆龙）</summary>
        public byte FinsPlcNode = 20;

        /// <summary>SN 字符串首字符存高字节（基恩士格式）；false=首字符低字节（欧姆龙格式）。
        /// 读出的 SN 两两颠倒（如 1234→2143）时切换本选项。</summary>
        public bool SnHighByteFirst = false;

        /// <summary>字区域名（基恩士 "DM"/"EM"，欧姆龙 "D"/"E"）</summary>
        public string MemoryArea = "DM";

        /// <summary>PLC 通讯地址映射表（可编辑，保存于 Settings.xml）</summary>
        public PlcAddressEntry[] AddressMap;

        public PlcConnectionConfig()
        {
            MemoryArea = "DM";
            AddressMap = PlcAddressMapDefaults.CreateDefault();
        }

        public PlcConnectionConfig Clone()
        {
            PlcConnectionConfig copy = new PlcConnectionConfig();
            copy.Name = Name;
            copy.Protocol = Protocol;
            copy.Enabled = Enabled;
            copy.Simulated = Simulated;
            copy.Ip = Ip;
            copy.Port = Port;
            copy.PollMs = PollMs;
            copy.FinsLocalNode = FinsLocalNode;
            copy.FinsPlcNode = FinsPlcNode;
            copy.SnHighByteFirst = SnHighByteFirst;
            copy.MemoryArea = MemoryArea;
            if (AddressMap != null)
            {
                copy.AddressMap = new PlcAddressEntry[AddressMap.Length];
                for (int i = 0; i < AddressMap.Length; i++)
                {
                    copy.AddressMap[i] = AddressMap[i] != null ? AddressMap[i].Clone() : null;
                }
            }
            return copy;
        }

        /// <summary>按信号名查找地址条目（未找到返回 null）。</summary>
        public PlcAddressEntry FindAddress(string signal)
        {
            if (AddressMap == null || signal == null)
            {
                return null;
            }
            for (int i = 0; i < AddressMap.Length; i++)
            {
                if (AddressMap[i] != null && AddressMap[i].Signal == signal)
                {
                    return AddressMap[i];
                }
            }
            return null;
        }
    }

    /// <summary>
    /// 相机（检测项目）配置：选择使用哪一条 PLC 通讯连接。
    /// </summary>
    public sealed class CameraConfig
    {
        /// <summary>相机名称（CCD1 / CCD2）</summary>
        public string Name = "CCD1";

        /// <summary>启用本相机</summary>
        public bool Enabled = true;

        /// <summary>关联的 PLC 通讯连接名称</summary>
        public string ConnectionName = "连接1";

        public CameraConfig Clone()
        {
            CameraConfig copy = new CameraConfig();
            copy.Name = Name;
            copy.Enabled = Enabled;
            copy.ConnectionName = ConnectionName;
            return copy;
        }
    }

    /// <summary>
    /// 应用配置（XML 序列化，保存于程序目录 Settings.xml，修改后重启通道生效）。
    /// </summary>
    [XmlRoot("VisionXSettings")]
    public sealed class AppSettings
    {
        // ---------------- 通讯连接与相机 ----------------

        /// <summary>PLC 通讯连接列表（可增删，相机按名称选择）</summary>
        public PlcConnectionConfig[] Connections = new PlcConnectionConfig[]
        {
            new PlcConnectionConfig
            {
                Name = "连接1 基恩士",
                Protocol = PlcProtocols.KeyenceUpperLink,
                Ip = "192.168.0.10",
                Port = 8501,
                SnHighByteFirst = true,
                MemoryArea = "DM"
            },
            new PlcConnectionConfig
            {
                Name = "连接2 欧姆龙",
                Protocol = PlcProtocols.OmronFins,
                Ip = "192.168.1.20",
                Port = 9600,
                FinsPlcNode = 20,
                MemoryArea = "D"
            }
        };

        /// <summary>相机（检测项目）列表，各自选择通讯连接</summary>
        public CameraConfig[] Cameras = new CameraConfig[]
        {
            new CameraConfig { Name = "CCD1", ConnectionName = "连接1 基恩士" },
            new CameraConfig { Name = "CCD2", ConnectionName = "连接2 欧姆龙" }
        };

        /// <summary>按名称查找连接（未找到返回 null）。</summary>
        public PlcConnectionConfig FindConnection(string name)
        {
            if (Connections == null || name == null)
            {
                return null;
            }
            for (int i = 0; i < Connections.Length; i++)
            {
                if (Connections[i] != null && Connections[i].Name == name)
                {
                    return Connections[i];
                }
            }
            return null;
        }

        // ---------------- 心跳与超时 ----------------

        /// <summary>心跳翻转周期 ms（上位机写入心跳地址，PLC 监视跳变判定心跳报警）</summary>
        public int HeartbeatPeriodMs = 1000;

        /// <summary>视觉处理（拍照→结果）超时 ms</summary>
        public int CaptureTimeoutMs = 3000;

        /// <summary>拍照取像耗时 ms（模拟相机曝光+图像传输，触发后等待此时间再置位 CaptureDone）</summary>
        public int CaptureTimeMs = 100;

        /// <summary>结果回传后等待 PLC 复位触发的超时 ms（超时仅告警，结果保持）</summary>
        public int ResultAckTimeoutMs = 5000;

        /// <summary>重连退避基准 ms</summary>
        public int ReconnectBaseMs = 500;

        /// <summary>重连退避上限 ms</summary>
        public int ReconnectMaxMs = 30000;

        // ---------------- 视觉模拟 ----------------

        /// <summary>模拟推理耗时下限 ms</summary>
        public int SimInferenceMinMs = 200;

        /// <summary>模拟推理耗时上限 ms</summary>
        public int SimInferenceMaxMs = 800;

        /// <summary>模拟 NG 率（百分比）</summary>
        public int SimNgRatePercent = 10;

        // ---------------- 界面 ----------------

        /// <summary>日志面板最大行数</summary>
        public int UiLogMaxLines = 500;

        public static AppSettings Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                    using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read))
                    {
                        AppSettings loaded = (AppSettings)serializer.Deserialize(stream);
                        if (loaded != null && loaded.Connections != null && loaded.Connections.Length > 0
                            && loaded.Cameras != null && loaded.Cameras.Length > 0)
                        {
                            loaded.NormalizeAddressMaps();
                            return loaded;
                        }
                    }
                }
            }
            catch
            {
            }
            return new AppSettings();
        }

        public void Save(string path)
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    serializer.Serialize(stream, this);
                }
            }
            catch
            {
            }
        }

        /// <summary>对缺少 MemoryArea 或 AddressMap 的连接补默认值（兼容旧 Settings.xml）。</summary>
        public void NormalizeAddressMaps()
        {
            if (Connections == null)
            {
                return;
            }
            for (int i = 0; i < Connections.Length; i++)
            {
                PlcConnectionConfig conn = Connections[i];
                if (conn == null)
                {
                    continue;
                }
                if (string.IsNullOrEmpty(conn.MemoryArea))
                {
                    conn.MemoryArea = PlcAddressMapDefaults.DefaultArea(conn.Protocol);
                }
                if (conn.AddressMap == null || conn.AddressMap.Length == 0)
                {
                    conn.AddressMap = PlcAddressMapDefaults.CreateDefault();
                }
            }
        }
    }
}
