using System;
using System.Globalization;
using System.Text;

namespace VisionX.Core
{
    /// <summary>
    /// 一次触发的完整检测记录（触发→拍照→推理→结果回传全时序）。
    /// </summary>
    public sealed class TriggerRecord
    {
        public string ChannelName = "";
        public DateTime TriggerTime;
        public DateTime CaptureTime;
        public int InferenceMs;
        public DateTime ResultTime;
        public int ResultCode;
        public bool Completed;
        public string Note = "";

        /// <summary>拍照序号（PLC 的第几次拍照，随触发一同读取）</summary>
        public ushort PhotoIndex;

        /// <summary>PLC 给出的料号</summary>
        public ushort PartNumber;

        /// <summary>PLC 给出的产品序列号 SN（字符串）</summary>
        public string SerialNumber = "";

        private static string Fmt(DateTime time)
        {
            return time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        }

        public static string CsvHeader()
        {
            return "通道,触发时间,拍照序号,料号,SN,拍照完成时间,推理耗时(ms),结果回传时间,结果码,结果说明,完成,备注";
        }

        public string ToCsvLine()
        {
            object[] fields = new object[]
            {
                ChannelName,
                Fmt(TriggerTime),
                PhotoIndex.ToString(CultureInfo.InvariantCulture),
                PartNumber.ToString(CultureInfo.InvariantCulture),
                SerialNumber,
                Fmt(CaptureTime),
                InferenceMs.ToString(CultureInfo.InvariantCulture),
                Fmt(ResultTime),
                ResultCode.ToString(CultureInfo.InvariantCulture),
                ResultCodes.GetDescription(ResultCode),
                Completed ? "是" : "否",
                Note
            };
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(EscapeCsv(Convert.ToString(fields[i], CultureInfo.InvariantCulture)));
            }
            return sb.ToString();
        }

        private static string EscapeCsv(string value)
        {
            if (value == null)
            {
                return "";
            }
            if (value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
