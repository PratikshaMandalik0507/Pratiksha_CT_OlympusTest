using multithreadedprogramming;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace multithreadedprogramming
{
    public sealed class Logic_MultiThreadedProgram : IDisposable
    {
        // Total number of worker threads to launch
        private readonly int _threadCount;
        // Number of lines each thread should write
        private readonly int _writesPerThread;
        // Logger instance for diagnostics
        private readonly FileLogger _logger;

        // Lock object to serialize access to the shared writer
        private readonly object _fileLock = new();
        // Collection to capture exceptions thrown by worker threads
        private readonly ConcurrentBag<Exception> _threadErrors = new();

        // Global line counter shared across threads (incremented atomically)
        private int _globalLineCount = 0;
        // Output file path determined at runtime
        private string? _outputPath;
        // Shared file stream used for append operations
        private FileStream? _fileStream;
        // Shared stream writer used for thread-safe line writes
        private StreamWriter? _writer;
        // Guard flag to prevent double disposal
        private bool _disposed;

        // Constructor: initializes thread/write counts and the logger
        public Logic_MultiThreadedProgram(int threadCount, int writesPerThread, FileLogger logger)
        {
            _threadCount = threadCount;
            _writesPerThread = writesPerThread;
            _logger = logger;
        }

        // Run: orchestrates the whole flow (resolve path, prepare file, start threads, wait, report)
        public void Run()
        {
            _outputPath = ResolveOutputPath();
            _logger.Info($"Data file: {_outputPath}");

            PrepareFile(_outputPath);
            OpenAppendWriter(_outputPath);

            var threads = StartWorkerThreads();
            WaitForAll(threads);
            ReportThreadErrors();
        }

        // ResolveOutputPath: honors LOG_PATH; otherwise defaults per OS (Windows vs non-Windows)
        private static string ResolveOutputPath()
        {
            // Check the Output path via environment variable override first
            // var env = Environment.GetEnvironmentVariable("LOG_PATH");
            // return !string.IsNullOrWhiteSpace(env)
            //     ? env
            //     // Windows default -> C:\log\out.txt; Linux/non-Windows -> ./out.txt in current directory
            //     : (OperatingSystem.IsWindows() ? @"C:\log\out.txt" : Path.Combine(Environment.CurrentDirectory, "out.txt"));


            var env = Environment.GetEnvironmentVariable("LOG_PATH");
            if (!string.IsNullOrWhiteSpace(env)) return env;

            if (OperatingSystem.IsLinux())
                return "/log/out.txt";       // <-- critical for docker bind-mount c:\junk:/log

            return @"C:\log\out.txt";


        }

        // EnsureDirectoryExists: validates and creates the parent directory of the target path
        private static void EnsureDirectoryExists(string path)
        {
            // Check if directory is exist or not; throw if path is malformed
            var dir = Path.GetDirectoryName(path);
            if (string.IsNullOrWhiteSpace(dir))
                throw new ArgumentException($"Invalid log path: '{path}'");
            Directory.CreateDirectory(dir);
        }

        // PrepareFile: creates/truncates the file and writes the initial line "0, 0, <timestamp>"
        private void PrepareFile(string path)
        {
            try
            {
                EnsureDirectoryExists(path);
                using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                using var sw = new StreamWriter(fs) { AutoFlush = true };
                sw.WriteLine($"0, 0, {DateTime.Now:HH:mm:ss.fff}");
                _logger.Info("Initialized data file with initial line.");
            }
            catch (Exception ex)
            {
                _logger.Fatal($"Failed to prepare data file '{path}'", ex);
                throw;
            }
        }

        // OpenAppendWriter: opens a shared StreamWriter in append mode for all threads
        private void OpenAppendWriter(string path)
        {
            try
            {
                _fileStream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
                _writer = new StreamWriter(_fileStream) { AutoFlush = true };
                _logger.Info("Opened append writer for threaded writes.");
            }
            catch (Exception ex)
            {
                _logger.Fatal($"Failed to open append writer for '{path}'", ex);
                throw;
            }
        }

        // StartWorkerThreads: creates and starts foreground threads that will write lines
        private Thread[] StartWorkerThreads()
        {
            var threads = new Thread[_threadCount];
            for (int i = 0; i < _threadCount; i++)
            {
                threads[i] = new Thread(WorkerBody)
                {
                    IsBackground = false,
                    Name = $"WriterThread-{i + 1}"
                };
                threads[i].Start();
            }
            _logger.Info($"Launched {_threadCount} threads.");
            return threads;
        }

        // WorkerBody: increments global count and writes formatted lines under a write lock
        private void WorkerBody()
        {
            try
            {
                for (int j = 0; j < _writesPerThread; j++)
                {
                    int next = Interlocked.Increment(ref _globalLineCount);
                    int tid = Thread.CurrentThread.ManagedThreadId;
                    string ts = DateTime.Now.ToString("HH:mm:ss.fff");

                    lock (_fileLock)
                    {
                        _writer!.WriteLine($"{next}, {tid}, {ts}");
                    }
                }
            }
            catch (Exception ex)
            {
                _threadErrors.Add(ex);
                _logger.Error($"Worker thread '{Thread.CurrentThread.Name}' failed.", ex);
            }
        }

        // WaitForAll: joins all worker threads to ensure completion before proceeding
        private static void WaitForAll(Thread[] threads)
        {
            foreach (var t in threads) t.Join();
        }

        // ReportThreadErrors: logs a summary and details if any worker thread failed
        private void ReportThreadErrors()
        {
            if (_threadErrors.IsEmpty)
            {
                _logger.Info("All threads completed successfully.");
                return;
            }

            _logger.Warn("One or more threads encountered exceptions.");
            foreach (var ex in _threadErrors)
            {
                _logger.Error("Thread exception captured.", ex);
            }
        }

        // Dispose: safely releases writer/stream under the same lock and marks disposed
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            lock (_fileLock)
            {
                try { _writer?.Dispose(); } catch (Exception ex) { _logger.Warn($"Writer dispose failed: {ex.Message}"); }
                try { _fileStream?.Dispose(); } catch (Exception ex) { _logger.Warn($"Stream dispose failed: {ex.Message}"); }
            }
            _logger.Info("Logic disposed.");
        }
    }
}
