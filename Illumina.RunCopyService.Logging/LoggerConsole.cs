using System;

namespace Illumina.RunCopyService.Logging;

public class LoggerConsole : ILogger
{
	public void Log(object sender, string message, LogLevel level)
	{
		Console.Write($"{DateTime.Now.ToShortTimeString()}" + " ");
		if (LogLevel.Error == level)
		{
			Console.ForegroundColor = ConsoleColor.Red;
		}
		else if (LogLevel.Warning == level)
		{
			Console.ForegroundColor = ConsoleColor.DarkYellow;
		}
		Console.WriteLine(message);
		if (LogLevel.Error == level)
		{
			Console.ResetColor();
		}
		else if (LogLevel.Warning == level)
		{
			Console.ResetColor();
		}
	}

	public void Flush()
	{
	}
}
