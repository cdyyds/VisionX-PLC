using System;
using System.Globalization;
using System.IO;
using System.Text;
using VisionX.Core;

namespace VisionX.Data
{
    /// <summary>
    /// 检测记录 CSV 存储：按月分目录、按天分文件（Records\yyyyMM\records_yyyyMMdd.csv）。
    /// </summary>
    public sealed class RecordStore
    {
        private readonly object _syncRoot = new object();
        private readonly string _baseDir;
        private long _totalCount;

        public RecordStore(string baseDirectory)
        {
            _baseDir = baseDirectory;
        }

        public string BaseDirectory
        {
            get { return _baseDir; }
        }

        public long TotalCount
        {
            get
            {
                lock (_syncRoot)
                {
                    return _totalCount;
                }
            }
        }

        public void Append(TriggerRecord record)
        {
            if (record == null)
            {
                return;
            }
            lock (_syncRoot)
            {
                try
                {
                    string monthDir = Path.Combine(_baseDir, DateTime.Now.ToString("yyyyMM", CultureInfo.InvariantCulture));
                    Directory.CreateDirectory(monthDir);
                    string file = Path.Combine(monthDir, "records_" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".csv");
                    bool writeHeader = !File.Exists(file) || new FileInfo(file).Length == 0;
                    StringBuilder sb = new StringBuilder();
                    if (writeHeader)
                    {
                        sb.AppendLine(TriggerRecord.CsvHeader());
                    }
                    sb.AppendLine(record.ToCsvLine());
                    File.AppendAllText(file, sb.ToString(), Encoding.UTF8);
                    _totalCount++;
                }
                catch
                {
                }
            }
        }

        /// <summary>清空全部记录文件（高级设置-数据管理），返回删除的文件数。</summary>
        public int ClearAll()
        {
            lock (_syncRoot)
            {
                _totalCount = 0;
                int deleted = 0;
                try
                {
                    if (!Directory.Exists(_baseDir))
                    {
                        return 0;
                    }
                    string[] files = Directory.GetFiles(_baseDir, "*.csv", SearchOption.AllDirectories);
                    foreach (string file in files)
                    {
                        try
                        {
                            File.Delete(file);
                            deleted++;
                        }
                        catch
                        {
                        }
                    }
                }
                catch
                {
                }
                return deleted;
            }
        }

        /// <summary>统计数据占用磁盘字节数。</summary>
        public long GetTotalSizeBytes()
        {
            lock (_syncRoot)
            {
                long total = 0;
                try
                {
                    if (!Directory.Exists(_baseDir))
                    {
                        return 0;
                    }
                    string[] files = Directory.GetFiles(_baseDir, "*.csv", SearchOption.AllDirectories);
                    foreach (string file in files)
                    {
                        try
                        {
                            total += new FileInfo(file).Length;
                        }
                        catch
                        {
                        }
                    }
                }
                catch
                {
                }
                return total;
            }
        }
    }
}
