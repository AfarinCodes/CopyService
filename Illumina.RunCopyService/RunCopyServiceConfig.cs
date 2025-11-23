using System;

namespace Illumina.RunCopyService;

public class RunCopyServiceConfig
{
	public string LogDirectory;

	public int LogMaxQueueLength = 200;

	public int LogFileChunkSize = 5242880;

	public int CopyThreadCount = 1;

	public string ListenerUrlBase = "http://localhost:8090/";

	public string[] PreviousRunPaths = new string[0];

	public int ProgressPercentReport = 50;

	public string FileCopierType = "FileCopyIlmn";

	public bool CheckRequestQueueForDuplicates;

	public int FileCopyBufferSize = 71680;

	public bool EnableOldLogFileDeletion = true;

	public const int SecondsInAMinute = 60;

	public int OldLogTimerSeconds = 480;

	public const int SecondsInADay = 86400;

	public int OldLogDeleteSeconds = 1209600;

	public int MaxFilesToDeletePerTimeout = 2;

	public int MaxMsBetweenErrorQueueTries = (int)new TimeSpan(0, 1, 0).TotalMilliseconds;
}
