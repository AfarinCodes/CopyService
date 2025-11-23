using System;
using System.Collections.Generic;
using System.Linq;

namespace Illumina.RunCopyService.Logging;

public class LogOriginator
{
	protected IEnumerable<ILogger> Loggers;

	public string Name { get; protected set; }

	public LogOriginator(string name, IEnumerable<ILogger> loggers)
	{
		Name = name;
		Loggers = loggers;
	}

	protected void Log(string message, LogLevel level)
	{
		if (Loggers == null)
		{
			return;
		}
		foreach (ILogger logger in Loggers)
		{
			lock (logger)
			{
				logger.Log(this, message, level);
			}
		}
	}

	protected void Log(string message)
	{
		if (Loggers == null)
		{
			return;
		}
		foreach (ILogger logger in Loggers)
		{
			lock (logger)
			{
				logger.Log(this, message, LogLevel.Info);
			}
		}
	}

	protected void LogException(Exception ex)
	{
		string message = $"{ex}, Stack trace: {ex.StackTrace}";
		for (Exception innerException = ex.InnerException; innerException != null; innerException = innerException.InnerException)
		{
			message += $"\n{innerException}, Stack trace: {innerException.StackTrace}";
		}
		if (Loggers == null)
		{
			return;
		}
		foreach (ILogger logger in Loggers)
		{
			lock (logger)
			{
				logger.Log(this, message, LogLevel.Error);
			}
		}
	}

	protected void FlushLogs()
	{
		try
		{
			foreach (ILogger item in Loggers.Where((ILogger l) => l != null))
			{
				item.Flush();
			}
		}
		catch (Exception e)
		{
			Console.WriteLine("Exception flushing logs " + e);
		}
	}
}
