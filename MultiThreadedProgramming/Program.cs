using System;
using System.IO;
using multithreadedprogramming;

namespace multithreadedprogramming
{
    internal class Program
    {
        public static void Main(string[] args)
        {
            var appLogPath = Environment.GetEnvironmentVariable("APP_LOG_PATH");
            if (string.IsNullOrWhiteSpace(appLogPath))
            {
                //Log file for writting error/exeptions
                appLogPath = OperatingSystem.IsWindows()
                    ? @"C:\log\log.txt"
                    : Path.Combine(Environment.CurrentDirectory, "log.txt");
            }

            using var logger = new FileLogger(appLogPath, overwriteEachRun: true);
            logger.Info($"Logger initialized at: {appLogPath}");

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                logger.Fatal("Unhandled exception occurred.", ex);
            };

            var logic = new Logic_MultiThreadedProgram(threadCount: 10, writesPerThread: 10, logger);

            try
            {
                logic.Run();
                logger.Info("Run completed successfully.");
            }
            catch (Exception ex)
            {
                logger.Fatal("Run failed.", ex);
                Environment.ExitCode = 1;
            }
            finally
            {
                logic.Dispose();
                logger.Info("Disposed logic and exiting.");
            }

            Console.WriteLine("All threads finished. Press any key to exit.");
            Console.ReadKey(intercept: true);
        }
    }
}