using System;
using System.Collections.Generic;
using System.IO;
using System.Timers;

namespace Illumina.RunCopyService.Logging;

public class OldFileCleanup : LogOriginator
{
	public string Directory { get; private set; }

	public TimeSpan TimerTimeSpan { get; private set; }

	public TimeSpan OldestToKeepTimeSpan { get; private set; }

	public int MaxFilesToDeletePerTimeout { get; private set; }

	public OldFileCleanup(string directory, TimeSpan timerTimeSpan, TimeSpan oldestToKeepTimeSpan, int maxFilesToDeletePerTimeout, IEnumerable<ILogger> loggers)
		: base("OldFileCleanup", loggers)
	{
		Directory = directory;
		TimerTimeSpan = timerTimeSpan;
		OldestToKeepTimeSpan = oldestToKeepTimeSpan;
		MaxFilesToDeletePerTimeout = maxFilesToDeletePerTimeout;
		Timer timer = new Timer(TimerTimeSpan.TotalMilliseconds);
		timer.Elapsed += OnTimedEvent;
		timer.Enabled = true;
	}

	private void OnTimedEvent(object sender, ElapsedEventArgs e)
	{
		Log($"Timer {Directory} older than {OldestToKeepTimeSpan}", LogLevel.Info);
		int count = 0;
		string[] files = System.IO.Directory.GetFiles(Directory);
		foreach (string fileToDelete in files)
		{
			DateTime fileTime = File.GetLastWriteTime(fileToDelete);
			if (DateTime.Now - fileTime > OldestToKeepTimeSpan)
			{
				Log($"Deleting {fileToDelete}", LogLevel.Info);
				File.Delete(fileToDelete);
				count++;
				if (count >= MaxFilesToDeletePerTimeout)
				{
					break;
				}
			}
		}
		Log($"Files deleted {count}", LogLevel.Info);
	}
}
