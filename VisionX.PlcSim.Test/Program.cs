using System;
using System.IO;
using System.Threading;
using VisionX.Communication.Omron;
using VisionX.Core;
using VisionX.Data;
using VisionX.PlcSim.Sim;
using VisionX.Vision;

namespace VisionX.PlcSim.Test
{
    /// <summary>
    /// 端到端联调测试入口：
    /// 1) 欧姆龙：HSL OmronFinsServer ↔ VisionX FINS/TCP 通道 ↔ 握手控制器 ↔ 模拟视觉引擎。
    /// 2) 基恩士：HSL KeyenceNanoServer ↔ VisionX KV 上位链路通道 ↔ 握手控制器 ↔ 模拟视觉引擎。
    /// 覆盖：连接握手、软元件轮询读写、完整触发-确认-结果-确认回合、
    /// 心跳双向监控、断线重连后的流程恢复。
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            try
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
            }
            catch
            {
            }
            string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "E2eLogs");
            Logger.Init(logDir);

            int failures = RunOmronE2e();
            failures += KeyenceE2e.Run();

            Console.WriteLine();
            if (failures == 0)
            {
                Console.WriteLine("ALL E2E RESULT: PASS");
                return 0;
            }
            Console.WriteLine("ALL E2E RESULT: FAIL (" + failures + " 项未通过)");
            return 1;
        }

        /// <summary>欧姆龙 FINS/TCP 端到端测试，返回失败项数。</summary>
        private static int RunOmronE2e()
        {
            Console.WriteLine();
            Console.WriteLine("===== 欧姆龙 FINS/TCP E2E（HSL OmronFinsServer : 9600）=====");
            int failures = 0;
            int completed = 0;
            TriggerRecord lastRecord = null;
            object recordLock = new object();

            OmronPlcSimulator sim = new OmronPlcSimulator();
            sim.Port = 9600;
            sim.EngineTickMs = 20;
            sim.AutoCycle = true;
            sim.AutoCycleIntervalMs = 400;

            AppSettings settings = new AppSettings();
            settings.HeartbeatPeriodMs = 300;
            settings.SimInferenceMinMs = 20;
            settings.SimInferenceMaxMs = 60;

            PlcConnectionConfig conn = new PlcConnectionConfig();
            conn.Name = "通道2 欧姆龙";
            conn.Protocol = PlcProtocols.OmronFins;
            conn.Ip = "127.0.0.1";
            conn.Port = 9600;
            conn.PollMs = 40;
            conn.FinsLocalNode = 0;
            conn.FinsPlcNode = 20;

            OmronFinsChannel channel = new OmronFinsChannel(conn, settings);
            SimulatedVisionEngine vision = new SimulatedVisionEngine(settings);
            HandshakeController controller = new HandshakeController(channel, vision, settings);
            controller.TriggerCompleted += delegate (TriggerRecord record)
            {
                Interlocked.Increment(ref completed);
                lock (recordLock)
                {
                    lastRecord = record;
                }
            };

            try
            {
                sim.Start();
                Console.WriteLine("[E2E] 虚拟欧姆龙 PLC 已启动（端口 " + sim.Port + "）");

                // ---------------- 阶段1：连接握手 ----------------
                controller.Start();
                if (!WaitUntil(delegate { return channel.IsConnected; }, 10000))
                {
                    return Fail(ref failures, "FINS/TCP 连接与节点号握手");
                }
                Pass("FINS/TCP 连接与节点号握手");

                if (!WaitUntil(delegate { return sim.ClientCount == 1; }, 3000))
                {
                    Fail(ref failures, "服务器端客户端计数");
                }
                else
                {
                    Pass("服务器端客户端计数 = 1");
                }

                // ---------------- 阶段2：自动循环完成 15 个完整回合 ----------------
                const int requiredCycles = 15;
                if (!WaitUntil(delegate { return Volatile.Read(ref completed) >= requiredCycles; }, 60000))
                {
                    return Fail(ref failures, "自动循环完成 " + requiredCycles + " 个回合（当前 " + Volatile.Read(ref completed) + "）");
                }
                Pass("自动循环完成 " + requiredCycles + " 个完整握手回合");

                // ---------------- 阶段3：空闲收敛一致性 ----------------
                sim.AutoCycle = false;
                Thread.Sleep(1500);
                SimSnapshot snap = sim.GetSnapshot();
                Check(ref failures, snap.TriggerCount == controller.TotalCount,
                    "PLC 触发计数与上位机触发数一致（" + snap.TriggerCount + " / " + controller.TotalCount + "）");
                Check(ref failures, snap.CompletedCount == controller.TotalCount,
                    "PLC 确认回合数与上位机完成数一致（" + snap.CompletedCount + " / " + controller.TotalCount + "）");
                Check(ref failures, snap.OkCount + snap.NgCount == snap.CompletedCount,
                    "OK+NG 统计与完成数一致（" + snap.OkCount + "+" + snap.NgCount + " / " + snap.CompletedCount + "）");
                Check(ref failures, snap.HostHeartbeatAlive, "上位机心跳监视正常（D120.01）");

                TriggerRecord last;
                lock (recordLock)
                {
                    last = lastRecord;
                }
                if (last != null)
                {
                    Check(ref failures, snap.LastOk == ResultCodes.IsOk(last.ResultCode),
                        "D120.03/04 OK/NG 写入正确（" + (snap.LastOk ? "OK" : "NG") + " / 码 " + last.ResultCode + "）");
                    Check(ref failures, last.SerialNumber == "SN" + last.PhotoIndex.ToString("D6"),
                        "SN 字符串字节序正确（D105~D112，期望 \"SN" + last.PhotoIndex.ToString("D6")
                        + "\"，实际 \"" + last.SerialNumber + "\"）");
                    Check(ref failures, snap.LastHostPartNumber == last.PartNumber,
                        "D121 上位机料号回显正确（" + snap.LastHostPartNumber + " / " + last.PartNumber + "）");
                }
                else
                {
                    Fail(ref failures, "未收到任何 TriggerRecord");
                }

                // ---------------- 阶段4：断线重连恢复 ----------------
                int completedBefore = Volatile.Read(ref completed);
                controller.Stop();
                if (!WaitUntil(delegate { return sim.ClientCount == 0; }, 5000))
                {
                    Fail(ref failures, "断开后服务器端客户端归零");
                }
                else
                {
                    Pass("通道断开，服务器端检测到客户端下线");
                }

                controller.Start();
                if (!WaitUntil(delegate { return channel.IsConnected; }, 10000))
                {
                    return Fail(ref failures, "重连握手");
                }
                Pass("断线后自动重连成功");

                sim.AutoCycle = true;
                if (!WaitUntil(delegate { return Volatile.Read(ref completed) >= completedBefore + 5; }, 20000))
                {
                    return Fail(ref failures, "重连后继续完成 5 个回合（当前 "
                        + (Volatile.Read(ref completed) - completedBefore) + "）");
                }
                Pass("重连后握手流程恢复并继续完成检测回合");

                sim.AutoCycle = false;
                Thread.Sleep(1500);
                snap = sim.GetSnapshot();
                Check(ref failures, snap.CompletedCount == controller.TotalCount,
                    "重连后回合数一致（" + snap.CompletedCount + " / " + controller.TotalCount + "）");
                Check(ref failures, snap.TriggerCount == controller.TotalCount,
                    "重连后触发计数一致（" + snap.TriggerCount + " / " + controller.TotalCount + "）");
            }
            finally
            {
                try
                {
                    controller.Stop();
                }
                catch
                {
                }
                try
                {
                    sim.Dispose();
                }
                catch
                {
                }
            }

            Console.WriteLine("欧姆龙统计：触发 " + controller.TotalCount + "，完成 " + Volatile.Read(ref completed)
                + "，OK " + controller.OkCount + "，NG " + controller.NgCount);
            if (failures == 0)
            {
                Console.WriteLine("OMRON E2E RESULT: PASS");
            }
            else
            {
                Console.WriteLine("OMRON E2E RESULT: FAIL (" + failures + " 项未通过)");
            }
            return failures;
        }

        /// <summary>致命失败：记录并打印结果后提前返回。</summary>
        private static int Fail(ref int failures, string name)
        {
            failures++;
            Console.WriteLine("[FAIL] " + name);
            Console.WriteLine("OMRON E2E RESULT: FAIL (" + failures + " 项未通过)");
            return failures;
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    if (condition())
                    {
                        return true;
                    }
                }
                catch
                {
                }
                Thread.Sleep(50);
            }
            return condition();
        }

        private static void Pass(string name)
        {
            Console.WriteLine("[PASS] " + name);
        }

        private static void Check(ref int failures, bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                failures++;
                Console.WriteLine("[FAIL] " + name);
            }
        }
    }
}
