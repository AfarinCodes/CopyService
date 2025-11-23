using System;

namespace Illumina.RunCopyService.Utility;

public interface IFileCopy
{
	bool Copy(string source, string destination, bool overwrite, bool nobuffering, Func<ProgressChanged, FileCopyEnums.CopyProgressResult> handler);

	ulong GetMsSpentReading();

	ulong GetMsSpentWriting();

	ulong GetTotalBytesCopied();
}
