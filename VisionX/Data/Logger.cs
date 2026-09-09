using System;
using System.IO;
using System.Text;
using System.Threading;

namespace VisionX.Data
{
    public sealed class LogEntry
    {
        public DateTime Time;
        public string Level = "";
        public string Source = "";
        public string Message = "";

        public string DisplayText
        {
            get
            {
                return Time.ToString("HH:mm:ss.fff") + " [" + Level + "] " + Source + "  " + Message;
            }
        }
    }

    /// <summary>
    /// 线程安全日志：内存环形缓冲（供 UI 显示）+ 按天文件（Logs\yyyy-MM-dd.log）。
    /// </summary>
    public static class Logger
    {
        private static readonly object SyncRoot = new object();
        private static readonly LogEntry[] Buffer = new LogEntry[3000];
        private static int _bufferIndex;
        private static int _bufferCount;
        private static string _logDirectory = "";

        /// <summary>UI 订阅此事件刷新日志窗口（回调在任意线程，UI 需自行封送）。</summary>
        public static event Action<LogEntry> EntryAdded;

        public static void Init(string baseDirectory)
        {
            lock (SyncRoot)
            {
                _logDirectory = Path.Combine(baseDirectory, "Logs");
                try
                {
                    Directory.CreateDirectory(_logDirectory);
                }
                catch
                {
                    _logDirectory = "";
                }
            }
        }

        public static void Info(string source, string message)
        {
            Write("INFO", source, message);
        }

        public static void Warn(string source, string message)
        {
            Write("警告", source, message);
        }

        public static void Error(string source, string message)
        {
            Write("错误", source, message);
        }

        public static void Debug(string source, string message)
        {
            Write("调试", source, message);
        }

        /// <summary>获取最近的日志条目（新的在前）。</summary>
        public static LogEntry[] GetRecent(int count)
        {
            lock (SyncRoot)
            {
                int take = Math.Min(count, _bufferCount);
                LogEntry[] result = new LogEntry[take];
                for (int i = 0; i < take; i++)
                {
                    int idx = (_bufferIndex - 1 - i + Buffer.Length) % Buffer.Length;
                    result[i] = Buffer[idx];
                }
                return result;
            }
        }

        /// <summary>删除全部日志文件（高级设置-数据管理）。</summary>
        public static void ClearFiles()
        {
            lock (SyncRoot)
            {
                _bufferIndex = 0;
                _bufferCount = 0;
                if (_logDirectory.Length == 0 || !Directory.Exists(_logDirectory))
                {
                    return;
                }
                try
                {
                    string[] files = Directory.GetFiles(_logDirectory, "*.log");
                    foreach (string file in files)
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                }
            }
        }

        public static string GetLogDirectory()
        {
            return _logDirectory;
        }

        private static void Write(string level, string source, string message)
        {
            LogEntry entry = new LogEntry();
            entry.Time = DateTime.Now;
            entry.Level = level;
            entry.Source = source;
            entry.Message = message;

            lock (SyncRoot)
            {
                Buffer[_bufferIndex] = entry;
                _bufferIndex = (_bufferIndex + 1) % Buffer.Length;
                if (_bufferCount < Buffer.Length)
                {
                    _bufferCount++;
                }
                AppendToFile(entry);
            }

            Action<LogEntry> handler = EntryAdded;
            if (handler != null)
            {
                try
                {
                    handler(entry);
                }
                catch
                {
                }
            }
        }

        private static void AppendToFile(LogEntry entry)
        {
            if (_logDirectory.Length == 0)
            {
                return;
            }
            try
            {
                string file = Path.Combine(_logDirectory, entry.Time.ToString("yyyy-MM-dd") + ".log");
                string line = entry.Time.ToString("yyyy-MM-dd HH:mm:ss.fff")
                    + "\t[" + entry.Level + "]\t"
                    + entry.Source + "\t"
                    + entry.Message + Environment.NewLine;
                File.AppendAllText(file, line, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }
}
