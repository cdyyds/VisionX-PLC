using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace VisionX.Communication.Keyence
{
    /// <summary>
    /// 基恩士 KV 上位链路协议（Upper Computer Link）：
    /// TCP 显式 ASCII 命令（默认端口 8501），命令以 CR(0x0D) 结尾，应答以 CR LF 结尾。
    /// 帧格式与 HSL KeyenceNanoSerialOverTcp 及 KV 系列通讯手册一致（无站号、无校验和）。
    ///
    /// 常用命令：
    ///   连接 CR            → CC
    ///   断开 CQ            → CF
    ///   读位 RDS B0 6      → 1 0 1 0 1 0
    ///   读字 RDS DM100.U 12 → 00042 …（十进制，5 位补零）
    ///   写位 WRS B40 6 1 0 → OK
    ///   写字 WRS DM0.U 3 v… → OK
    ///   单点 ST B42 / RS B42 → OK
    ///   错误               → E0~E6
    ///
    /// 字区使用 DM（数据内存），位区使用 B；命令中的地址为十进制（KV 上位链路惯例）。
    /// </summary>
    internal static class UpperLinkProtocol
    {
        /// <summary>KV 上位链路 TCP 默认端口</summary>
        public const int DefaultPort = 8501;

        /// <summary>默认字软元件前缀（DM = 数据内存）</summary>
        public const string DefaultWordDevice = "DM";

        private static readonly Encoding Ascii = Encoding.ASCII;

        /// <summary>连接命令（TCP 连接后发送，PLC 应答 CC）</summary>
        public static byte[] BuildConnect()
        {
            return Ascii.GetBytes("CR\r");
        }

        /// <summary>断开命令（关闭前发送，PLC 应答 CF）</summary>
        public static byte[] BuildDisconnect()
        {
            return Ascii.GetBytes("CQ\r");
        }

        /// <summary>构造位批量读命令：RDS B{start:X} {count}</summary>
        public static byte[] BuildReadBits(int start, int count)
        {
            return Ascii.GetBytes("RDS B" + start.ToString("X") + " " + count + "\r");
        }

        /// <summary>构造字读命令（无符号十进制）：RDS {device}{start}.U 1</summary>
        public static byte[] BuildReadWord(string device, int start)
        {
            return Ascii.GetBytes("RDS " + device + start + ".U 1\r");
        }

        /// <summary>构造多字连续读命令（无符号十进制）：RDS {device}{start}.U {count}</summary>
        public static byte[] BuildReadWords(string device, int start, int count)
        {
            return Ascii.GetBytes("RDS " + device + start + ".U " + count + "\r");
        }

        /// <summary>构造位批量写命令：WRS B{start:X} {n} v0 v1 …</summary>
        public static byte[] BuildWriteBits(int start, bool[] values)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("WRS B").Append(start.ToString("X")).Append(" ").Append(values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                builder.Append(values[i] ? " 1" : " 0");
            }
            builder.Append("\r");
            return Ascii.GetBytes(builder.ToString());
        }

        /// <summary>构造单字写命令（无符号十进制）：WRS {device}{start}.U 1 {value}</summary>
        public static byte[] BuildWriteWord(string device, int start, ushort value)
        {
            return Ascii.GetBytes("WRS " + device + start + ".U 1 " + value + "\r");
        }

        /// <summary>构造多字连续写命令（无符号十进制）：WRS {device}{start}.U {n} v0 v1 …</summary>
        public static byte[] BuildWriteWords(string device, int start, ushort[] values)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("WRS ").Append(device).Append(start).Append(".U ").Append(values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                builder.Append(" ").Append(values[i]);
            }
            builder.Append("\r");
            return Ascii.GetBytes(builder.ToString());
        }

        /// <summary>发送命令（完整写入）。</summary>
        public static void WriteCommand(NetworkStream stream, byte[] command)
        {
            stream.Write(command, 0, command.Length);
            stream.Flush();
        }

        /// <summary>
        /// 读取一行应答（以 LF 结尾；超时由 NetworkStream.ReceiveTimeout 决定）。
        /// </summary>
        public static string ReadResponse(NetworkStream stream)
        {
            StringBuilder builder = new StringBuilder(64);
            while (true)
            {
                int value = stream.ReadByte();
                if (value < 0)
                {
                    throw new EndOfStreamException("PLC 关闭了连接");
                }
                if (value == '\n')
                {
                    break;
                }
                if (value != '\r')
                {
                    builder.Append((char)value);
                }
            }
            return builder.ToString();
        }

        /// <summary>执行单条命令并返回应答文本。</summary>
        public static string Execute(NetworkStream stream, byte[] command)
        {
            WriteCommand(stream, command);
            return ReadResponse(stream);
        }

        /// <summary>应答是否为 OK。</summary>
        public static bool IsOk(string response)
        {
            return response != null && response.StartsWith("OK", StringComparison.Ordinal);
        }

        /// <summary>应答为 E0~E6 时抛出协议错误。</summary>
        public static void ThrowIfError(string response)
        {
            if (response != null && response.Length > 0 && response[0] == 'E')
            {
                throw new IOException("PLC 返回错误：" + DescribeError(response));
            }
        }

        /// <summary>解析位读应答："1 0 1 0" → bool[]。</summary>
        public static bool[] ParseBits(string response, int expectedCount)
        {
            ThrowIfError(response);
            string[] parts = SplitTokens(response);
            if (parts.Length < expectedCount)
            {
                throw new IOException("位读应答长度不足（期望 " + expectedCount + "，收到 " + parts.Length + "）");
            }
            bool[] values = new bool[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                if (parts[i] != "1" && parts[i] != "0")
                {
                    throw new IOException("位读应答格式错误：\"" + response + "\"");
                }
                values[i] = parts[i] == "1";
            }
            return values;
        }

        /// <summary>解析字读应答："00042 00123" → ushort[]（十进制，可带前导零）。</summary>
        public static ushort[] ParseWords(string response, int expectedCount)
        {
            ThrowIfError(response);
            string[] parts = SplitTokens(response);
            if (parts.Length < expectedCount)
            {
                throw new IOException("字读应答长度不足（期望 " + expectedCount + "，收到 " + parts.Length + "）");
            }
            ushort[] values = new ushort[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                if (!ushort.TryParse(parts[i], out values[i]))
                {
                    throw new IOException("字读应答格式错误：\"" + response + "\"");
                }
            }
            return values;
        }

        private static string[] SplitTokens(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return new string[0];
            }
            return response.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>KV 上位链路错误码描述（E0~E6）。</summary>
        public static string DescribeError(string code)
        {
            switch (code)
            {
                case "E0": return "E0 指令错误（命令名或格式不正确）";
                case "E1": return "E1 数据错误（软元件范围/数据值不合法）";
                case "E2": return "E2 校验和错误";
                case "E3": return "E3 超时错误";
                case "E4": return "E4 写入禁止（目标区域受保护）";
                case "E5": return "E5 无法执行（当前模式/状态不允许）";
                case "E6": return "E6 其他错误";
                default: return code + " 未知错误";
            }
        }
    }
}
