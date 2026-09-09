using System;
using System.IO;

namespace VisionX.Communication.Omron
{
    /// <summary>
    /// 欧姆龙 FINS/TCP 帧构造与解析。
    ///
    /// FINS/TCP 帧格式（所有帧统一）：
    ///   'F','I','N','S' + Length(4字节大端) + Command(4字节大端) + Error(4字节大端) + 数据
    ///
    /// Command 取值：
    ///   0x00000000  客户端节点号通知（握手，Client→Server）
    ///   0x00000001  服务器节点号通知（握手，Server→Client）
    ///   0x00000002  FINS 报文传输（读写数据，双向）
    ///
    /// Command=0x00000002 时，数据部分为完整 FINS 帧（大端序）：
    ///   ICF(1) RSV(1) GCT(1) DNA(1) DA1(1) DA2(1) SNA(1) SA1(1) SA2(1) SID(1)
    ///   + MRC(1) SRC(1) + 命令参数 + 数据
    ///
    /// 完整数据帧偏移：
    ///   [0..3]='FINS'  [4..7]=长度  [8..11]=Command  [12..15]=Error
    ///   [16..25]=FINS头  [26..27]=MRC/SRC  [28..29]=响应结束码  [30..]=数据
    ///
    /// 注：HSL 虚拟服务器将 FINS 结束码写入 [12..15]（Error 字段），
    /// 真实 PLC 写入 [28..29]，两者成功时均为 0，校验时同时检查。
    /// </summary>
    internal static class FinsProtocol
    {
        /// <summary>D 区内存代码</summary>
        public const byte AreaCodeD = 0x82;

        /// <summary>E 区（扩展数据内存）内存代码</summary>
        public const byte AreaCodeE = 0x84;

        /// <summary>Memory Area Read</summary>
        public const ushort CommandMemoryRead = 0x0101;

        /// <summary>Memory Area Write</summary>
        public const ushort CommandMemoryWrite = 0x0102;

        /// <summary>FINS/TCP Command：FINS 报文传输</summary>
        private const uint TcpCommandFinsData = 0x00000002;

        /// <summary>FINS/TCP Command：服务器节点号通知响应</summary>
        private const uint TcpCommandNodeAddressResponse = 0x00000001;

        /// <summary>ICF：请求帧，需要响应</summary>
        private const byte IcfRequest = 0x80;

        /// <summary>ICF：响应帧</summary>
        private const byte IcfResponse = 0xC0;

        /// <summary>FINS 头（ICF~SID）在完整帧中的起始偏移</summary>
        private const int FinsHeaderOffset = 16;

        /// <summary>MRC/SRC 在完整帧中的起始偏移</summary>
        private const int CommandOffset = 26;

        /// <summary>响应结束码在完整帧中的偏移</summary>
        private const int EndCodeOffset = 28;

        /// <summary>读响应数据区在完整帧中的起始偏移</summary>
        private const int DataOffset = 30;

        // ---------------------------------------------------------------
        // FINS/TCP 节点号通知（连接握手）
        // ---------------------------------------------------------------

        /// <summary>构造节点号通知请求（Command=0x00000000，Client→Server）。</summary>
        public static byte[] BuildNodeAddressRequest(byte clientNode)
        {
            byte[] frame = new byte[20];
            frame[0] = (byte)'F';
            frame[1] = (byte)'I';
            frame[2] = (byte)'N';
            frame[3] = (byte)'S';
            frame[4] = 0;
            frame[5] = 0;
            frame[6] = 0;
            frame[7] = 12;                                  // 数据长度
            frame[8] = 0;
            frame[9] = 0;
            frame[10] = 0;
            frame[11] = 0;                                  // Command = 0x00000000
            frame[12] = 0;
            frame[13] = 0;
            frame[14] = 0;
            frame[15] = 0;                                  // Error Code
            frame[16] = clientNode;                         // Client Node Number
            frame[17] = 0;
            frame[18] = 0;
            frame[19] = 0;                                  // Reserved
            return frame;
        }

        /// <summary>
        /// 解析节点号通知响应（Command=0x00000001，Server→Client，共 24 字节）。
        /// [16..19] 为分配给客户端的节点号（大端 4 字节），[20..23] 为服务器节点号（大端 4 字节）。
        /// </summary>
        public static bool TryParseNodeAddressResponse(byte[] frame, out byte clientNode, out byte serverNode)
        {
            clientNode = 0;
            serverNode = 0;
            if (frame == null || frame.Length < 24)
            {
                return false;
            }
            if (frame[0] != (byte)'F' || frame[1] != (byte)'I' || frame[2] != (byte)'N' || frame[3] != (byte)'S')
            {
                return false;
            }
            uint command = ((uint)frame[8] << 24) | ((uint)frame[9] << 16) | ((uint)frame[10] << 8) | frame[11];
            if (command != TcpCommandNodeAddressResponse)
            {
                return false;
            }
            clientNode = frame[19];
            serverNode = frame[23];
            return true;
        }

        // ---------------------------------------------------------------
        // FINS 数据帧（Memory Area Read / Write）
        // ---------------------------------------------------------------

        /// <summary>构造 Memory Area Read（0x0101）请求帧（含 FINS/TCP 头）。</summary>
        public static byte[] BuildMemoryRead(byte srcNode, byte dstNode, byte areaCode, ushort startWord, ushort wordCount, byte sid)
        {
            byte[] core = new byte[8];
            core[0] = (byte)(CommandMemoryRead >> 8);        // MRC
            core[1] = (byte)(CommandMemoryRead & 0xFF);      // SRC
            core[2] = areaCode;
            core[3] = (byte)(startWord >> 8);                // 起始字地址高位
            core[4] = (byte)startWord;                       // 起始字地址低位
            core[5] = 0x00;                                  // 位编号
            core[6] = (byte)(wordCount >> 8);
            core[7] = (byte)wordCount;
            return BuildDataFrame(srcNode, dstNode, core, sid);
        }

        /// <summary>构造 Memory Area Write（0x0102）请求帧（含 FINS/TCP 头），字数据大端序。</summary>
        public static byte[] BuildMemoryWrite(byte srcNode, byte dstNode, byte areaCode, ushort startWord, ushort[] words, byte sid)
        {
            if (words == null)
            {
                words = new ushort[0];
            }
            byte[] core = new byte[8 + words.Length * 2];
            core[0] = (byte)(CommandMemoryWrite >> 8);       // MRC
            core[1] = (byte)(CommandMemoryWrite & 0xFF);     // SRC
            core[2] = areaCode;
            core[3] = (byte)(startWord >> 8);
            core[4] = (byte)startWord;
            core[5] = 0x00;                                  // 位编号
            core[6] = (byte)((ushort)words.Length >> 8);
            core[7] = (byte)words.Length;
            for (int i = 0; i < words.Length; i++)
            {
                core[8 + i * 2] = (byte)(words[i] >> 8);     // 高字节在前（大端）
                core[9 + i * 2] = (byte)words[i];
            }
            return BuildDataFrame(srcNode, dstNode, core, sid);
        }

        /// <summary>解析 Memory Area Read 响应，返回字数据（大端已还原）。</summary>
        public static bool TryParseMemoryReadResponse(byte[] frame, int expectedWords, out ushort[] words)
        {
            words = null;
            if (!CheckResponseFrame(frame, CommandMemoryRead))
            {
                return false;
            }
            int count = (frame.Length - DataOffset) / 2;
            if (count != expectedWords)
            {
                return false;
            }
            words = new ushort[count];
            for (int i = 0; i < count; i++)
            {
                words[i] = (ushort)((frame[DataOffset + i * 2] << 8) | frame[DataOffset + i * 2 + 1]);
            }
            return true;
        }

        /// <summary>解析 Memory Area Write 响应（EndCode == 0 即成功）。</summary>
        public static bool TryParseMemoryWriteResponse(byte[] frame)
        {
            return CheckResponseFrame(frame, CommandMemoryWrite);
        }

        /// <summary>从流中读取一条完整 FINS/TCP 帧（含 8 字节头）。</summary>
        public static byte[] ReadFrame(Stream stream)
        {
            byte[] header = ReadExactly(stream, 8);
            if (header[0] != (byte)'F' || header[1] != (byte)'I' || header[2] != (byte)'N' || header[3] != (byte)'S')
            {
                throw new IOException("FINS/TCP 帧头错误");
            }
            uint length = ((uint)header[4] << 24) | ((uint)header[5] << 16) | ((uint)header[6] << 8) | header[7];
            if (length > 4096)
            {
                throw new IOException("FINS/TCP 帧长度异常: " + length);
            }
            byte[] frame = new byte[8 + length];
            Array.Copy(header, frame, 8);
            if (length > 0)
            {
                byte[] body = ReadExactly(stream, (int)length);
                Array.Copy(body, 0, frame, 8, length);
            }
            return frame;
        }

        // ---------------------------------------------------------------
        // 内部工具
        // ---------------------------------------------------------------

        /// <summary>
        /// 构造完整 FINS/TCP 数据帧：
        /// 'FINS' + 长度 + Command(0x00000002) + Error + FINS头 + 命令核心。
        /// </summary>
        private static byte[] BuildDataFrame(byte srcNode, byte dstNode, byte[] core, byte sid)
        {
            byte[] frame = new byte[FinsHeaderOffset + 10 + core.Length];
            frame[0] = (byte)'F';
            frame[1] = (byte)'I';
            frame[2] = (byte)'N';
            frame[3] = (byte)'S';
            uint len = (uint)(frame.Length - 8);
            frame[4] = (byte)(len >> 24);
            frame[5] = (byte)(len >> 16);
            frame[6] = (byte)(len >> 8);
            frame[7] = (byte)len;
            frame[8] = (byte)(TcpCommandFinsData >> 24);     // Command = 0x00000002
            frame[9] = (byte)(TcpCommandFinsData >> 16);
            frame[10] = (byte)(TcpCommandFinsData >> 8);
            frame[11] = (byte)TcpCommandFinsData;
            frame[12] = 0;                                   // Error Code
            frame[13] = 0;
            frame[14] = 0;
            frame[15] = 0;
            frame[FinsHeaderOffset] = IcfRequest;            // ICF
            frame[FinsHeaderOffset + 1] = 0x00;              // RSV
            frame[FinsHeaderOffset + 2] = 0x02;              // GCT
            frame[FinsHeaderOffset + 3] = 0x00;              // DNA（本地网络）
            frame[FinsHeaderOffset + 4] = dstNode;           // DA1
            frame[FinsHeaderOffset + 5] = 0x00;              // DA2（PC）
            frame[FinsHeaderOffset + 6] = 0x00;              // SNA
            frame[FinsHeaderOffset + 7] = srcNode;           // SA1
            frame[FinsHeaderOffset + 8] = 0x00;              // SA2
            frame[FinsHeaderOffset + 9] = sid;               // SID
            Array.Copy(core, 0, frame, CommandOffset, core.Length);
            return frame;
        }

        /// <summary>
        /// 校验 FINS/TCP 数据响应帧：'FINS' 头、Command=0x00000002、ICF=0xC0、
        /// MRC/SRC 匹配、Error 字段与结束码均为 0。
        /// </summary>
        private static bool CheckResponseFrame(byte[] frame, ushort expectedCommand)
        {
            if (frame == null || frame.Length < DataOffset)
            {
                return false;
            }
            if (frame[0] != (byte)'F' || frame[1] != (byte)'I' || frame[2] != (byte)'N' || frame[3] != (byte)'S')
            {
                return false;
            }
            uint command = ((uint)frame[8] << 24) | ((uint)frame[9] << 16) | ((uint)frame[10] << 8) | frame[11];
            if (command != TcpCommandFinsData)
            {
                return false;
            }
            if (frame[FinsHeaderOffset] != IcfResponse)
            {
                return false;
            }
            ushort cmd = (ushort)((frame[CommandOffset] << 8) | frame[CommandOffset + 1]);
            if (cmd != expectedCommand)
            {
                return false;
            }
            // Error 字段（HSL 写入处）与 FINS 结束码（真实 PLC 写入处）均须为 0
            uint error = ((uint)frame[12] << 24) | ((uint)frame[13] << 16) | ((uint)frame[14] << 8) | frame[15];
            if (error != 0)
            {
                return false;
            }
            ushort endCode = (ushort)((frame[EndCodeOffset] << 8) | frame[EndCodeOffset + 1]);
            return endCode == 0x0000;
        }

        private static byte[] ReadExactly(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                {
                    throw new IOException("FINS/TCP 连接已关闭");
                }
                offset += read;
            }
            return buffer;
        }
    }
}
