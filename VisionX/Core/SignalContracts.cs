using System;

namespace VisionX.Core
{
    /// <summary>
    /// 输入信号：PLC → 上位机（通道层刷新，业务层只读）。
    /// 基恩士对应 B000 / DM100~DM111；欧姆龙对应 D100~D112。
    /// </summary>
    public sealed class PlcInputs
    {
        /// <summary>预留输入字数（DM102~DM103 / D103~D104，配方号、工位号等扩展用）</summary>
        public const int ExtraInputCount = 2;

        /// <summary>SN 占用字数（8 字 = 16 个 ASCII 字符）</summary>
        public const int SnWordCount = 8;

        /// <summary>触发拍照请求，上升沿有效（B000 / D100.00）</summary>
        public bool Trigger;

        /// <summary>拍照序号：PLC 的第几次拍照，每次触发 +1，防丢校验（DM100 / D101）</summary>
        public ushort PhotoIndex;

        /// <summary>PLC 给出的当前料号（DM101 / D102）</summary>
        public ushort PartNumber;

        /// <summary>PLC 给出的产品序列号 SN 字符串（DM104~DM111 / D105~D112，首字符存低字节）</summary>
        public string SerialNumber = "";

        /// <summary>预留输入（DM102~DM103 / D103~D104）</summary>
        public readonly ushort[] ExtraInputs = new ushort[ExtraInputCount];

        public PlcInputs Clone()
        {
            PlcInputs copy = new PlcInputs();
            copy.Trigger = Trigger;
            copy.PhotoIndex = PhotoIndex;
            copy.PartNumber = PartNumber;
            copy.SerialNumber = SerialNumber;
            Array.Copy(ExtraInputs, copy.ExtraInputs, ExtraInputCount);
            return copy;
        }

        public bool ValueEquals(PlcInputs other)
        {
            if (other == null)
            {
                return false;
            }
            if (Trigger != other.Trigger
                || PhotoIndex != other.PhotoIndex
                || PartNumber != other.PartNumber
                || SerialNumber != other.SerialNumber)
            {
                return false;
            }
            for (int i = 0; i < ExtraInputCount; i++)
            {
                if (ExtraInputs[i] != other.ExtraInputs[i])
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// 输出信号：上位机 → PLC（业务层写入，通道层同步到 PLC）。
    /// 状态信号（联机/心跳）：上位机写入，PLC 监视。
    /// 基恩士对应 B040~B045 / DM000~DM002；欧姆龙对应 D120 / D121~D123。
    /// 遵循“谁置位，谁复位”原则：本镜像中的信号只由上位机置位与复位。
    /// </summary>
    public sealed class HostOutputs
    {
        /// <summary>预留输出字数（DM001~DM002 / D122~D123，NG 分类码、处理耗时等扩展用）</summary>
        public const int ExtraOutputCount = 2;

        // ---------------- 状态信号 ----------------

        /// <summary>联机/就绪：启动通讯写 1，停止通讯写 0（B040 / D120.00）</summary>
        public bool Online;

        /// <summary>心跳：连接建立后每 1s 写 1/0 翻转，PLC 监视跳变判定心跳报警（B041 / D120.01）</summary>
        public bool Heartbeat;

        // ---------------- 输出信号 ----------------

        /// <summary>拍照完成反馈：拍照取像完成后置位（B042 / D120.02）。
        /// 与 DetectionDone 分离：CaptureDone 表示图像采集完成，DetectionDone 表示检测结果已就绪。</summary>
        public bool CaptureDone;

        /// <summary>检测完成反馈：视觉推理完成并写入结果后置位，PLC 复位触发后由上位机复位（B046 / D120.06）</summary>
        public bool DetectionDone;

        /// <summary>检测结果 OK（B043 / D120.03）</summary>
        public bool Ok;

        /// <summary>检测结果 NG（B044 / D120.04）</summary>
        public bool Ng;

        /// <summary>空料信号：视觉判定缺料/少件时置位（B045 / D120.05）</summary>
        public bool Empty;

        /// <summary>上位机确认的料号，回显输入料号（DM000 / D121）</summary>
        public ushort PartNumber;

        /// <summary>预留输出（DM001~DM002 / D122~D123）</summary>
        public readonly ushort[] ExtraOutputs = new ushort[ExtraOutputCount];

        public HostOutputs Clone()
        {
            HostOutputs copy = new HostOutputs();
            copy.Online = Online;
            copy.Heartbeat = Heartbeat;
            copy.CaptureDone = CaptureDone;
            copy.DetectionDone = DetectionDone;
            copy.Ok = Ok;
            copy.Ng = Ng;
            copy.Empty = Empty;
            copy.PartNumber = PartNumber;
            Array.Copy(ExtraOutputs, copy.ExtraOutputs, ExtraOutputCount);
            return copy;
        }
    }

    /// <summary>
    /// SN 字符串与 PLC 字区的编解码（支持两种字节序，按连接配置选择）。
    ///
    /// 每个字存放 2 个 ASCII 字符，字按地址递增排列；字内字节序因 PLC 而异：
    ///   欧姆龙：首字符在【低字节】（"1234" → 字0=0x3231）
    ///   基恩士：首字符在【高字节】（"1234" → 字0=0x3132）
    /// 字节序选错时会出现两两颠倒（"1234" 读成 "2143"），
    /// 在高级设置-通讯连接中勾选“SN 首字符高字节”即可切换。
    /// 非 ASCII 字符替换为 '?'，超长截断，不足补 0，解码遇 0 终止。
    /// </summary>
    public static class SnCodec
    {
        /// <summary>最大字符数（SnWordCount × 2）</summary>
        public const int MaxLength = PlcInputs.SnWordCount * 2;

        /// <summary>字符串 → 8 个字（默认首字符低字节，补 0 填充）。</summary>
        public static ushort[] Pack(string text)
        {
            return Pack(text, false);
        }

        /// <summary>字符串 → 8 个字。highByteFirst=true 时首字符存高字节（基恩士），否则存低字节（欧姆龙）。</summary>
        public static ushort[] Pack(string text, bool highByteFirst)
        {
            ushort[] words = new ushort[PlcInputs.SnWordCount];
            if (string.IsNullOrEmpty(text))
            {
                return words;
            }
            int charCount = Math.Min(text.Length, MaxLength);
            for (int i = 0; i < charCount; i++)
            {
                char c = text[i];
                byte value = c < 128 ? (byte)c : (byte)'?';
                bool firstOfPair = (i & 1) == 0;
                bool toHigh = firstOfPair == highByteFirst;   // 首字符去向由字节序决定
                if (toHigh)
                {
                    words[i / 2] |= (ushort)(value << 8);
                }
                else
                {
                    words[i / 2] |= value;
                }
            }
            return words;
        }

        /// <summary>8 个字 → 字符串（默认首字符取低字节，遇 0 终止）。</summary>
        public static string Unpack(ushort[] words)
        {
            return Unpack(words, false);
        }

        /// <summary>8 个字 → 字符串。highByteFirst=true 时首字符取高字节（基恩士），否则取低字节（欧姆龙）。</summary>
        public static string Unpack(ushort[] words, bool highByteFirst)
        {
            if (words == null)
            {
                return "";
            }
            char[] chars = new char[MaxLength];
            int count = 0;
            for (int i = 0; i < words.Length && i < PlcInputs.SnWordCount; i++)
            {
                byte low = (byte)(words[i] & 0xFF);
                byte high = (byte)(words[i] >> 8);
                byte first = highByteFirst ? high : low;
                byte second = highByteFirst ? low : high;
                if (first == 0)
                {
                    break;
                }
                chars[count++] = (char)first;
                if (second == 0)
                {
                    break;
                }
                chars[count++] = (char)second;
            }
            return new string(chars, 0, count);
        }
    }
}
