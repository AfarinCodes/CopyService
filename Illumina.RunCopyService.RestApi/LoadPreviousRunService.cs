using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Illumina.RunCopyService.Common;
using Illumina.RunCopyService.Logging;
using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class LoadPreviousRunService : Service
{
	private class LoadPreviousRunThread : ActiveBuffer<LoadPreviousRun>
	{
		public Func<LoadPreviousRun, bool> HandleRequest { get; set; }

		protected override bool DoWorkOnEntry(LoadPreviousRun val)
		{
			return HandleRequest(val);
		}

		protected override void ProcessTimeout()
		{
		}
	}

	private readonly IFileCopyManager _fileCopyManager;

	private readonly IEnumerable<ILogger> _loggers;

	private readonly LoadPreviousRunThread _loadPreviousRunThread;

	public LoadPreviousRunService(IFileCopyManager fileCopyManager, IEnumerable<ILogger> loggers)
	{
		_fileCopyManager = fileCopyManager;
		_loggers = loggers;
		_loadPreviousRunThread = new LoadPreviousRunThread
		{
			HandleRequest = LoadRunPaths
		};
	}

	public object Any(LoadPreviousRun request)
	{
		_loadPreviousRunThread.Queue(request);
		return new LoadPreviousRunResponse(success: true);
	}

	public override void Dispose()
	{
		_loadPreviousRunThread.Dispose();
		base.Dispose();
	}

	protected void Log(string message, LogLevel level)
	{
		if (_loggers == null)
		{
			return;
		}
		foreach (ILogger logger in _loggers)
		{
			lock (_loggers)
			{
				logger.Log(this, message, level);
			}
		}
	}

	private bool LoadRunPaths(LoadPreviousRun request)
	{
		string filesAdded = request.FilesAddedPath;
		string filesCopied = request.FilesCopiedPath;
		try
		{
			Log("Loading previous run " + filesAdded + " copied " + filesCopied, LogLevel.Info);
			if (string.IsNullOrEmpty(filesAdded))
			{
				throw new Exception("Cannot load empty filesAdded path");
			}
			if (!File.Exists(filesAdded))
			{
				Log("Skipping filesAdded " + filesAdded + " because it does not exist", LogLevel.Warning);
				throw new Exception("Cannot load missing filesAdded");
			}
			foreach (FileCopyRequest entry in FileCopyLog.FromCsvFile(filesAdded).Except(FileCopyLog.FromCsvFile(filesCopied)))
			{
				if (!string.IsNullOrEmpty(request.FileDestSearch) && !string.IsNullOrEmpty(request.FileDestReplace) && entry.FileDestination.Contains(request.FileDestSearch))
				{
					entry.FileDestination = entry.FileDestination.Replace(request.FileDestSearch, request.FileDestReplace);
				}
				Log("Adding " + entry.FileDestination, LogLevel.Info);
				_fileCopyManager.AddCopyRequest(entry.FileSource, entry.FileDestination, (int)entry.MaxTimeSpanForRequeueOnError.TotalMinutes, entry.DeleteSourceAfterCopy, entry.VerifyAfterCopy, entry.RunFolderLogPath, skipFilesAddedLogging: true);
			}
		}
		catch (Exception e)
		{
			Log("Could not properly add previous run " + e, LogLevel.Info);
		}
		return true;
	}
}
