namespace VisionX.Core
{
    /// <summary>
    /// 检测结果码规范（双通道统一）。
    /// </summary>
    public static class ResultCodes
    {
        /// <summary>OK（合格）</summary>
        public const int Ok = 0;

        /// <summary>外观缺陷（划痕/污点）</summary>
        public const int NgAppearance = 1;

        /// <summary>尺寸超差</summary>
        public const int NgDimension = 2;

        /// <summary>缺料/少件</summary>
        public const int NgMissingPart = 3;

        /// <summary>字符/条码识别失败</summary>
        public const int NgCodeReadFail = 4;

        /// <summary>图像质量异常</summary>
        public const int NgImageQuality = 5;

        /// <summary>处理超时（按 NG 处理 + 报警）</summary>
        public const int NgTimeout = 6;

        /// <summary>上位机异常（停机报警）</summary>
        public const int HostError = 7;

        private static readonly string[] Descriptions = new string[]
        {
            "OK 合格",
            "NG 外观缺陷（划痕/污点）",
            "NG 尺寸超差",
            "NG 缺料/少件",
            "NG 字符/条码识别失败",
            "NG 图像质量异常",
            "NG 处理超时",
            "NG 上位机异常"
        };

        /// <summary>供仿真随机取值的有效结果码集合（不含 OK）</summary>
        public static readonly int[] NgCodes = new int[]
        {
            NgAppearance,
            NgDimension,
            NgMissingPart,
            NgCodeReadFail,
            NgImageQuality
        };

        public static bool IsOk(int code)
        {
            return code == Ok;
        }

        public static string GetDescription(int code)
        {
            if (code >= 0 && code < Descriptions.Length)
            {
                return Descriptions[code];
            }
            return "未知结果码 " + code;
        }
    }
}
