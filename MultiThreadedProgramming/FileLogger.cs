using System;
using System.IO;
using System.Threading;

namespace multithreadedprogramming
{
    public sealed class FileLogger : IDisposable
    {
        private readonly StreamWriter _writer;
        private readonly object _lock = new();

        public string Path { get; }

        public FileLogger(string path, bool overwriteEachRun = false)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            var dir = System.IO.Path.GetDirectoryName(path);
            if (string.IsNullOrWhiteSpace(dir))
                throw new ArgumentException($"Invalid log path: '{path}'");

            Directory.CreateDirectory(dir);
            Path = path;

            var mode = overwriteEachRun ? FileMode.Create : FileMode.Append;
            var fs = new FileStream(path, mode, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(fs) { AutoFlush = true };
        }

        public void Info(string message) => Write("INFO", message);
        public void Warn(string message) => Write("WARN", message);
        public void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);
        public void Fatal(string message, Exception? ex = null) => Write("FATAL", message, ex);

        private void Write(string level, string message, Exception? ex = null)
        {
            var ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var tid = Thread.CurrentThread.ManagedThreadId;

            lock (_lock)
            {
                _writer.WriteLine($"[{ts}] [{level}] [T:{tid}] {message}");
                if (ex != null)
                {
                    _writer.WriteLine(ex.ToString()); // includes stack trace
                }
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _writer.Dispose();
            }
        }
    }
}