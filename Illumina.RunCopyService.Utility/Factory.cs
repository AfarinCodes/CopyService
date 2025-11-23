using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Illumina.RunCopyService.Logging;
using Illumina.RunCopyService.RestApi;

namespace Illumina.RunCopyService.Utility;

public class Factory : LogOriginator
{
	private readonly RunCopyServiceConfig _runCopyServiceConfig;

	public Factory(RunCopyServiceConfig runCopyServiceConfig)
		: base(typeof(Factory).Name, CreateLoggers(runCopyServiceConfig))
	{
		_runCopyServiceConfig = runCopyServiceConfig;
	}

	private static IEnumerable<ILogger> CreateLoggers(RunCopyServiceConfig runCopyServiceConfig)
	{
		List<ILogger> loggers = new List<ILogger>
		{
			new LoggerConsole()
		};
		if (!string.IsNullOrEmpty(runCopyServiceConfig.LogDirectory))
		{
			OldFileCleanup oldFileCleanup = (runCopyServiceConfig.EnableOldLogFileDeletion ? new OldFileCleanup(runCopyServiceConfig.LogDirectory, new TimeSpan(0, 0, 0, runCopyServiceConfig.OldLogTimerSeconds), new TimeSpan(0, 0, 0, runCopyServiceConfig.OldLogDeleteSeconds), runCopyServiceConfig.MaxFilesToDeletePerTimeout, loggers) : null);
			LoggerFile loggerFile = new LoggerFile(runCopyServiceConfig.LogDirectory, runCopyServiceConfig.LogMaxQueueLength, runCopyServiceConfig.LogFileChunkSize)
			{
				OldFileCleanup = oldFileCleanup
			};
			loggers.Add(loggerFile);
		}
		return loggers;
	}

	public Func<IFileCopy> CreateFileCopyFactory()
	{
		if (_runCopyServiceConfig.FileCopierType == typeof(FileCopyEx).Name)
		{
			return () => new FileCopyEx();
		}
		if (_runCopyServiceConfig.FileCopierType == typeof(FileCopyIlmn).Name)
		{
			return () => new FileCopyIlmn(_runCopyServiceConfig.FileCopyBufferSize);
		}
		throw new ApplicationException("Cannot create type " + _runCopyServiceConfig.FileCopierType);
	}

	public Func<ManualResetEvent, IPriorityQueue<FileCopyRequest>> CreateFileCopyPriorityQueueFactory()
	{
		return (ManualResetEvent stopEvent) => new FileCopyPriorityQueue(_runCopyServiceConfig.MaxMsBetweenErrorQueueTries, stopEvent);
	}

	public IFileCopyManager CreateFileCopyManager()
	{
		return new FileCopyManager(Loggers, _runCopyServiceConfig.PreviousRunPaths.ToList(), _runCopyServiceConfig.CopyThreadCount, _runCopyServiceConfig.ProgressPercentReport, CreateFileCopyFactory(), CreateFileCopyPriorityQueueFactory());
	}

	public AppHost CreateAppHost(IFileCopyManager fileCopyManager)
	{
		AppHost appHost = new AppHost(fileCopyManager, Loggers);
		appHost.Init();
		Log("Trying to listen on " + _runCopyServiceConfig.ListenerUrlBase);
		appHost.Start(_runCopyServiceConfig.ListenerUrlBase);
		Log("Trying to listen on " + _runCopyServiceConfig.ListenerUrlBase + " successful");
		return appHost;
	}
}
