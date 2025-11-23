namespace Illumina.RunCopyService.Logging;

public interface ILogger
{
	void Log(object sender, string message, LogLevel level);

	void Flush();
}
