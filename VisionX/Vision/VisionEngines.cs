using System;
using System.Threading;
using VisionX.Core;

namespace VisionX.Vision
{
    /// <summary>一次视觉检测的结果。</summary>
    public sealed class VisionResult
    {
        public int Code;
        public int InferenceMs;
        public string Note = "";
    }

    /// <summary>
    /// 视觉处理引擎接口：与通讯层完全解耦，图像采集→预处理→推理→结果判定的模拟入口。
    /// </summary>
    public interface IVisionEngine
    {
        string Name { get; }

        /// <summary>异步执行一次检测，完成后在线程池线程回调。</summary>
        void RunAsync(Action<VisionResult> callback);
    }

    /// <summary>
    /// 模拟视觉引擎：随机推理耗时 + 按设定 NG 率随机产生结果。
    /// 真实相机/算法接入时实现同接口替换即可。
    /// </summary>
    public sealed class SimulatedVisionEngine : IVisionEngine
    {
        private readonly AppSettings _settings;
        private readonly Random _random = new Random();

        public SimulatedVisionEngine(AppSettings settings)
        {
            _settings = settings;
        }

        public string Name
        {
            get { return "模拟视觉引擎"; }
        }

        public void RunAsync(Action<VisionResult> callback)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                int min = _settings.SimInferenceMinMs;
                int max = _settings.SimInferenceMaxMs;
                if (max < min)
                {
                    max = min;
                }
                int delay = min + _random.Next(Math.Max(1, max - min + 1));
                Thread.Sleep(delay);

                VisionResult result = new VisionResult();
                result.InferenceMs = delay;

                bool isNg = _random.Next(100) < _settings.SimNgRatePercent;
                if (isNg)
                {
                    int[] ngCodes = ResultCodes.NgCodes;
                    result.Code = ngCodes[_random.Next(ngCodes.Length)];
                }
                else
                {
                    result.Code = ResultCodes.Ok;
                }

                result.Note = "模拟检测";

                if (callback != null)
                {
                    try
                    {
                        callback(result);
                    }
                    catch
                    {
                    }
                }
            });
        }
    }
}
