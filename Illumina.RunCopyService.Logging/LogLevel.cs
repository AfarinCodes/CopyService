using System.ComponentModel;

namespace Illumina.RunCopyService.Logging;

public enum LogLevel
{
	[Description("INFO")]
	Info,
	[Description("WARN")]
	Warning,
	[Description("ERR")]
	Error,
	[Description("DEBUG")]
	Debug
}
