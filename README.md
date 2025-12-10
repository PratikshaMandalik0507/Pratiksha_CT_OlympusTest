MultiThreadedProgramming

Overview

A C# program that writes to a file using multiple threads with safe synchronization and logging.
Files
- Program.cs - Starts the app and sets up logging.
- Logic_MultiThreadedProgram.cs - Runs threads and writes lines to the file.
- FileLogger.cs - Logs messages with timestamps and thread IDs.
Usage
- Install .NET 6.0 or later.
- Run: dotnet run
-  Optional environment variables:
    - APP_LOG_PATH → Path for log file.
    - LOG_PATH → Path for output file.
    - 
Example Output

0, 0, 12:30:45.123

1, 5, 12:30:45.456

2, 7, 12:30:45.457




