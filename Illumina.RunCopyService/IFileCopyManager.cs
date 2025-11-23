using System;
using System.Collections.Generic;

namespace Illumina.RunCopyService;

public interface IFileCopyManager : IDisposable
{
	event EventHandler ShutdownRequested;

	bool AddCopyRequest(string fileSource, string fileDestination, int maxMinsForRequeueOnError, bool deleteSourceAfterCopy, bool verifyAfterCopy, string runFolderLogPath, bool skipFilesAddedLogging);

	void Shutdown(string requestor, bool waitForQueueEmpty);

	List<FileCopyRequest> GetCopyList();

	FileCopiedInfo GetCopiedStats();

	DateTime UpSince();

	int FileCopyThreadCount();

	void WaitForShutdown();

	bool ShutDownRequestedSet();

	int QueueCountGood();

	int QueueCountError();

	int QueueCountTotal();
}
