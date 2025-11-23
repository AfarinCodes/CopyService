using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Illumina.RunCopyService.Utility;

namespace Illumina.RunCopyService.Logging;

public class LogQueueWriter
{
	private readonly Queue<string> _logQueue = new Queue<string>();

	private readonly object _queueLock = new object();

	private readonly string _logFilePath;

	private int _currentLogFileIndex;

	private readonly int _maxQueueLength = 200;

	private readonly int _chunkingSize;

	public bool StartFlushing { get; set; }

	public bool EnableChunking => _chunkingSize > 0;

	public string LogFilePath => _logFilePath;

	public LogQueueWriter(string filepath, int maxQueueLength, int chunkingSize)
	{
		_logFilePath = filepath;
		_chunkingSize = chunkingSize;
		_maxQueueLength = maxQueueLength;
		if (EnableChunking)
		{
			_currentLogFileIndex = GetCurrentLogFileIndex(_logFilePath, _chunkingSize);
		}
	}

	public void QueueHeader(string message)
	{
		lock (_queueLock)
		{
			_logQueue.Enqueue(message);
		}
	}

	public void QueueLogRequest(string message)
	{
		if (!StartFlushing)
		{
			StartFlushing = true;
		}
		lock (_queueLock)
		{
			_logQueue.Enqueue(message);
			if (_logQueue.Count >= _maxQueueLength)
			{
				Flush();
			}
		}
	}

	public void Flush()
	{
		if (!StartFlushing)
		{
			return;
		}
		lock (_queueLock)
		{
			if (_logQueue.Count == 0)
			{
				return;
			}
			try
			{
				string currentLogFile = _logFilePath;
				if (EnableChunking)
				{
					currentLogFile = GetIndexedLogFileName(_logFilePath, _currentLogFileIndex);
					if (File.Exists(currentLogFile) && FileSize.Get(currentLogFile) > _chunkingSize)
					{
						_currentLogFileIndex++;
						currentLogFile = GetIndexedLogFileName(_logFilePath, _currentLogFileIndex);
					}
				}
				using (FileStream filestream = new FileStream(currentLogFile, FileMode.Append))
				{
					using StreamWriter writer = new StreamWriter(filestream);
					foreach (string logStatement in _logQueue)
					{
						writer.WriteLine(logStatement);
					}
				}
				_logQueue.Clear();
			}
			catch (Exception exp)
			{
				Console.WriteLine("Error flushing log: " + exp);
			}
		}
	}

	private static int GetCurrentLogFileIndex(string logPath, int chunkingSize)
	{
		string directoryName = Path.GetDirectoryName(logPath);
		if (directoryName == null)
		{
			throw new Exception("Could not get directory name from " + logPath);
		}
		IEnumerable<string> source = Directory.EnumerateFiles(directoryName, Path.GetFileNameWithoutExtension(logPath) + "_*");
		List<int> chunkIds = new List<int>();
		foreach (string item in from file in source
			select file.Split('_') into parts
			select parts[parts.Length - 1])
		{
			if (int.TryParse(item.Split('.')[0], out var chunkId))
			{
				chunkIds.Add(chunkId);
			}
		}
		int max = chunkIds.Aggregate(int.MinValue, Math.Max);
		if (int.MinValue == max)
		{
			max = 0;
		}
		string lastLogFile = GetIndexedLogFileName(logPath, max);
		if (File.Exists(lastLogFile) && FileSize.Get(lastLogFile) > chunkingSize)
		{
			return max + 1;
		}
		return max;
	}

	private static string GetIndexedLogFileName(string logPath, int index)
	{
		string logFileIndex = $"{index:00}";
		return Path.Combine(Path.GetDirectoryName(logPath) ?? "", Path.GetFileNameWithoutExtension(logPath) + "_" + logFileIndex + Path.GetExtension(logPath));
	}
}
