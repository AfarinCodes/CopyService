using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Illumina.RunCopyService.Logging;

public class LoggerFile : ILogger
{
	private readonly LogQueueWriter _fileCopyWriter;

	private readonly LogQueueWriter _fileCopyErrorWriter;

	public OldFileCleanup OldFileCleanup { get; set; }

	private IEnumerable<LogQueueWriter> GetWriters()
	{
		return new List<LogQueueWriter> { _fileCopyWriter, _fileCopyErrorWriter };
	}

	public LoggerFile(string logDirectory, int maxQueueLength, int fileChunkSize)
	{
		if (!Directory.Exists(logDirectory))
		{
			Directory.CreateDirectory(logDirectory);
		}
		string timestampLabel = DateTime.Now.ToString("yyyyMMdd-HHmm");
		_fileCopyWriter = new LogQueueWriter(Path.Combine(logDirectory, $"{timestampLabel}_FileCopyLog.tsv"), maxQueueLength, fileChunkSize);
		_fileCopyErrorWriter = new LogQueueWriter(Path.Combine(logDirectory, $"{timestampLabel}_FileCopyErrorLog.tsv"), maxQueueLength, fileChunkSize);
		foreach (LogQueueWriter writer in GetWriters())
		{
			writer.QueueHeader("Date\tTime\tSender\tLevel\tMessage");
		}
	}

	public void Log(object sender, string message, LogLevel level)
	{
		DateTime time = DateTime.Now;
		string logLine = $"{time.ToShortDateString()}\t{time.ToLongTimeString()}\t{((sender is LogOriginator) ? ((LogOriginator)sender).Name : Thread.CurrentThread.Name)}\t{level}\t{message}";
		if (level != LogLevel.Error)
		{
			_fileCopyWriter.QueueLogRequest(logLine);
		}
		else
		{
			_fileCopyErrorWriter.QueueLogRequest(logLine);
		}
	}

	public void Flush()
	{
		foreach (LogQueueWriter writer in GetWriters())
		{
			writer.Flush();
		}
	}
}
