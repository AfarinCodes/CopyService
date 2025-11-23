using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Illumina.RunCopyService.Logging;
using Illumina.RunCopyService.Utility;

namespace Illumina.RunCopyService;

public class FileCopyManager : LogOriginator, IFileCopyManager, IDisposable
{
	private readonly DateTime _startTime = DateTime.Now;

	private readonly object _fileCopyListSync = new object();

	private readonly IPriorityQueue<FileCopyRequest> _fileCopyPriorityQueue;

	private readonly List<FileCopyRequest> _fileCopyingList = new List<FileCopyRequest>();

	private readonly ManualResetEvent _stopSignal = new ManualResetEvent(initialState: false);

	private readonly List<Thread> _copyThreads = new List<Thread>();

	private readonly ThreadLocal<IFileCopy> _fileCopier;

	private bool _shutdownRequested;

	private bool _shutdownRequestedWaitForQueueEmpty;

	private readonly object _loggedEntrySync = new object();

	private readonly int _progressPercentReport;

	private readonly FileCopiedInfo _fileCopiedInfo = new FileCopiedInfo();

	public event EventHandler ShutdownRequested;

	public FileCopyManager(IEnumerable<ILogger> loggers, IEnumerable<string> previousRunPaths, int copyThreadCount, int progressPercentReport, Func<IFileCopy> createFileCopier, Func<ManualResetEvent, IPriorityQueue<FileCopyRequest>> createFileCopyPriorityQueue)
		: base("FileCopyManager", loggers)
	{
		FileCopyManager fileCopyManager = this;
		_fileCopier = new ThreadLocal<IFileCopy>(createFileCopier);
		_fileCopyPriorityQueue = createFileCopyPriorityQueue(_stopSignal);
		_progressPercentReport = progressPercentReport;
		Log("RunCopyService version 1.0.20, built 10/13/2015 10:00:00 AM");
		Log("FileCopyManager service created");
		new Thread((ThreadStart)delegate
		{
			fileCopyManager.LoadRunPaths(previousRunPaths);
		}).Start();
		lock (_fileCopyListSync)
		{
			int count = _fileCopyPriorityQueue.Count();
			if (count > 0)
			{
				Log("FileCopyManager started with " + count + " previous " + ((1 == count) ? "entry" : "entries"));
			}
		}
		if (copyThreadCount < 1)
		{
			Log("CopyThreadCount is less than 1, this is only useful for debugging", LogLevel.Warning);
		}
		for (int i = 0; i < copyThreadCount; i++)
		{
			_copyThreads.Add(new Thread(Copy)
			{
				Name = "FileCopyThread" + i,
				IsBackground = false
			});
			_copyThreads[i].Start();
		}
	}

	public void Shutdown(string requestor, bool waitForQueueEmpty)
	{
		Log("Shutdown from " + requestor + ", wait for queue empty " + waitForQueueEmpty);
		if (this.ShutdownRequested != null)
		{
			this.ShutdownRequested(this, null);
		}
		if (waitForQueueEmpty)
		{
			_shutdownRequestedWaitForQueueEmpty = true;
			new Thread((ThreadStart)delegate
			{
				while (true)
				{
					lock (_fileCopyListSync)
					{
						if (_fileCopyPriorityQueue.Count() < 1 && _fileCopyingList.Count < 1)
						{
							break;
						}
					}
					Thread.Sleep(1000);
				}
				_shutdownRequested = true;
				_stopSignal.Set();
			}).Start();
		}
		else
		{
			_shutdownRequested = true;
			_stopSignal.Set();
		}
	}

	public List<FileCopyRequest> GetCopyList()
	{
		lock (_fileCopyListSync)
		{
			List<FileCopyRequest> list = _fileCopyPriorityQueue.ToList();
			list.AddRange(_fileCopyingList);
			return list;
		}
	}

	public FileCopiedInfo GetCopiedStats()
	{
		lock (_fileCopiedInfo)
		{
			return _fileCopiedInfo;
		}
	}

	public DateTime UpSince()
	{
		return _startTime;
	}

	public int FileCopyThreadCount()
	{
		return _copyThreads.Count;
	}

	public void WaitForShutdown()
	{
		while (WaitHandle.WaitAny(new WaitHandle[1] { _stopSignal }) != 0)
		{
		}
		foreach (Thread copyThread in _copyThreads)
		{
			copyThread.Join();
		}
		Log("Shutdown completed");
	}

	public bool ShutDownRequestedSet()
	{
		return _shutdownRequested;
	}

	public int QueueCountGood()
	{
		lock (_fileCopyListSync)
		{
			return _fileCopyPriorityQueue.Count(0);
		}
	}

	public int QueueCountError()
	{
		lock (_fileCopyListSync)
		{
			return _fileCopyPriorityQueue.Count(1);
		}
	}

	public int QueueCountTotal()
	{
		lock (_fileCopyListSync)
		{
			return _fileCopyPriorityQueue.Count(0) + _fileCopyPriorityQueue.Count(1);
		}
	}

	public bool AddCopyRequest(string fileSource, string fileDestination, int maxMinsForRequeueOnError, bool deleteSourceAfterCopy, bool verifyAfterCopy, string runFolderLogPath, bool skipFilesAddedLogging)
	{
		FileCopyRequest fileCopyRequest = new FileCopyRequest
		{
			FileSource = fileSource,
			FileDestination = fileDestination,
			MaxTimeSpanForRequeueOnError = new TimeSpan(0, maxMinsForRequeueOnError, 0),
			DeleteSourceAfterCopy = deleteSourceAfterCopy,
			VerifyAfterCopy = verifyAfterCopy,
			RunFolderLogPath = runFolderLogPath,
			TriedAttempts = 0,
			FileSizeBytes = 0L,
			PercentCopied = 0,
			PercentVerified = 0,
			RequestMadeDateTime = DateTime.Now
		};
		int queueBacklog;
		lock (_fileCopyListSync)
		{
			_fileCopyPriorityQueue.Enqueue(0, fileCopyRequest);
			queueBacklog = _fileCopyPriorityQueue.Count();
		}
		if (!skipFilesAddedLogging)
		{
			AppendToCopy(fileCopyRequest);
		}
		Log("Added " + fileSource + " " + fileDestination + " " + maxMinsForRequeueOnError + " " + deleteSourceAfterCopy.ToString() + " " + verifyAfterCopy.ToString() + "  (backlog " + queueBacklog + ")");
		return true;
	}

	private void AppendToCopy(FileCopyRequest fileCopyRequest)
	{
		if (string.IsNullOrEmpty(fileCopyRequest.RunFolderLogPath))
		{
			Log("Cannot save file copy request " + fileCopyRequest.FileDestination + " because it did not specify a RunFolderLogPath", LogLevel.Error);
		}
		else if (!Directory.Exists(fileCopyRequest.RunFolderLogPath))
		{
			try
			{
				Directory.CreateDirectory(fileCopyRequest.RunFolderLogPath);
			}
			catch
			{
				Log("Cannot save file copy request " + fileCopyRequest.FileDestination + " because the RunFolderLogPath could not be created " + fileCopyRequest.RunFolderLogPath, LogLevel.Error);
			}
		}
		FileCopyLog.AppendToLog(FileCopyLog.LogType.Added, fileCopyRequest, _loggedEntrySync, delegate(string s)
		{
			Log(s, LogLevel.Error);
		});
	}

	private void Copy()
	{
		Log("FileCopyManager service thread started: " + Thread.CurrentThread.Name);
		while (!_shutdownRequested)
		{
			int priorityAvailable = _fileCopyPriorityQueue.WaitAny();
			if (_fileCopyPriorityQueue.GetMaxPriorities() == priorityAvailable || _shutdownRequested)
			{
				break;
			}
			FileCopyRequest entry;
			lock (_fileCopyListSync)
			{
				entry = _fileCopyPriorityQueue.Dequeue(priorityAvailable);
				if (null == entry)
				{
					continue;
				}
				_fileCopyingList.Add(entry);
				goto IL_00a9;
			}
			IL_00a9:
			TimedActivity activityFileCopyAttempt = null;
			try
			{
				string checksum = "";
				if (entry.VerifyAfterCopy)
				{
					checksum = FileChecksum.ComputeChecksum(entry.FileSource);
					Log(entry.FileSource + ", md5 " + checksum);
				}
				string destDirPath = Path.GetDirectoryName(entry.FileDestination);
				if (destDirPath != null)
				{
					if (!Directory.Exists(destDirPath))
					{
						Log("Creating directory for " + entry.FileDestination);
						Directory.CreateDirectory(destDirPath);
					}
				}
				else
				{
					Log("Destination directory path is null", LogLevel.Warning);
				}
				activityFileCopyAttempt = new TimedActivity(null);
				if (!CopyFile(entry.FileSource, entry.FileDestination, entry.DeleteSourceAfterCopy, entry.VerifyAfterCopy, entry))
				{
					throw new Exception("CopyFile returned false");
				}
				if (entry.VerifyAfterCopy)
				{
					Log(entry.FileDestination + " Verifying");
					using (new TimedActivity(delegate(long stopwatchElapsedMilliseconds)
					{
						Log(entry.FileDestination + " verification took: " + stopwatchElapsedMilliseconds + "ms");
					}))
					{
						if (!FileChecksum.VerifyFileChecksum(FileChecksum.ComputeChecksumProg(entry.FileDestination, delegate(int percent)
						{
							entry.PercentVerified = percent;
							if (_progressPercentReport != 0 && percent != 0 && percent % _progressPercentReport == 0)
							{
								Log(entry.FileDestination + " Checksum Prog: " + percent + "%");
							}
							return _shutdownRequestedWaitForQueueEmpty || !_shutdownRequested;
						}), checksum))
						{
							throw new Exception("FileChecksum did not match [" + checksum + "]");
						}
						Log(entry.FileDestination + " Copy OK md5 " + checksum);
					}
					entry.Checksum = checksum;
				}
				lock (_fileCopyListSync)
				{
					_fileCopyingList.Remove(entry);
				}
				entry.FileSizeBytes = entry.FileSizeBytes;
				FileCopyLog.AppendToLog(FileCopyLog.LogType.Copied, entry, _loggedEntrySync, delegate(string s)
				{
					Log(s, LogLevel.Error);
				});
				if (entry.DeleteSourceAfterCopy)
				{
					Log("Deleting original file " + entry.FileSource);
					File.Delete(entry.FileSource);
				}
			}
			catch (Exception exception)
			{
				entry.LastExceptionMsg = exception.Message;
				if (File.Exists(entry.FileDestination))
				{
					if (!File.Exists(entry.FileSource))
					{
						Log("Not deleting file destination because file source is missing, will requeue though " + entry.FileSource);
					}
					else
					{
						try
						{
							File.Delete(entry.FileDestination);
						}
						catch (Exception ex)
						{
							entry.LastExceptionMsg = ex.Message;
							Log("Could not delete destination: " + ex);
						}
					}
				}
				if (DateTime.Now - entry.RequestMadeDateTime < entry.MaxTimeSpanForRequeueOnError)
				{
					Log("Error copying, requeuing " + entry.FileSource + " " + entry.FileDestination + " " + exception, LogLevel.Info);
					FileCopyRequest fileCopyRequest = entry;
					int triedAttempts = fileCopyRequest.TriedAttempts + 1;
					fileCopyRequest.TriedAttempts = triedAttempts;
					lock (_fileCopyListSync)
					{
						_fileCopyingList.Remove(entry);
						_fileCopyPriorityQueue.Enqueue(1, entry);
					}
					continue;
				}
				try
				{
					FileCopyLog.AppendToLog(FileCopyLog.LogType.Error, entry, _loggedEntrySync, delegate(string s)
					{
						Log(s, LogLevel.Error);
					});
				}
				catch (Exception fcelException)
				{
					LogException(fcelException);
				}
				lock (_fileCopyListSync)
				{
					_fileCopyingList.Remove(entry);
				}
				Log("Error copying (not requeuing) file " + entry.FileSource + "\t" + entry.FileDestination + "\t" + exception, LogLevel.Error);
			}
			finally
			{
				if (activityFileCopyAttempt != null && null != entry)
				{
					entry.MillisecondsSpentCopying += activityFileCopyAttempt.GetMilliSeconds();
				}
				lock (_fileCopiedInfo)
				{
					_fileCopiedInfo.Update(entry);
				}
				FlushLogs();
			}
		}
	}

	private bool CopyFile(string fileSource, string fileDestination, bool deleteAfterCopy, bool verifyAfterCopy, FileCopyRequest req)
	{
		Log("Copying file " + fileSource + " (" + FileSize.FileSizeString(fileSource) + ") " + fileDestination + "  " + deleteAfterCopy + " " + verifyAfterCopy + " " + Thread.CurrentThread.Name);
		double mbReadPerSecond = 0.0;
		double mbWrotePerSecond = 0.0;
		double mbCopiedTotal = 0.0;
		TimedActivity ta = new TimedActivity(delegate(long stopwatchElapsedMilliseconds)
		{
			Log(fileDestination + " Copying took: " + stopwatchElapsedMilliseconds + " ms, Read " + $"{mbReadPerSecond:0.00}" + " MB/s, Wrote " + $"{mbWrotePerSecond:0.00}" + "MB/s, Total " + $"{mbCopiedTotal:0.00}" + " MB");
		});
		try
		{
			bool num = _fileCopier.Value.Copy(fileSource, fileDestination, overwrite: true, nobuffering: true, delegate(ProgressChanged args)
			{
				req.PercentCopied = args.Percent;
				long milliSeconds = ta.GetMilliSeconds();
				req.MillisecondsSpentCopying = milliSeconds;
				if (_progressPercentReport != 0 && args.Percent % _progressPercentReport == 0)
				{
					Log(fileDestination + " Copy Prog: " + args.Percent + "%");
				}
				return (_shutdownRequested && !_shutdownRequestedWaitForQueueEmpty) ? FileCopyEnums.CopyProgressResult.PROGRESS_STOP : FileCopyEnums.CopyProgressResult.PROGRESS_CONTINUE;
			});
			if (num)
			{
				double megabytesCopied = (double)_fileCopier.Value.GetTotalBytesCopied() / 1000000.0;
				double secondsReading = (double)_fileCopier.Value.GetMsSpentReading() / 1000.0;
				double secondsWriting = (double)_fileCopier.Value.GetMsSpentWriting() / 1000.0;
				mbReadPerSecond = ((Math.Abs(secondsReading) < 0.001) ? 0.0 : (megabytesCopied / secondsReading));
				mbWrotePerSecond = ((Math.Abs(secondsWriting) < 0.001) ? 0.0 : (megabytesCopied / secondsWriting));
				mbCopiedTotal = megabytesCopied;
			}
			return num;
		}
		finally
		{
			if (ta != null)
			{
				((IDisposable)ta).Dispose();
			}
		}
	}

	private void LoadRunPaths(IEnumerable<string> previousRunPaths)
	{
		List<string> prevRunPaths = previousRunPaths.ToList();
		Log("Loading previous runs, count " + prevRunPaths.Count());
		foreach (string listPath in prevRunPaths)
		{
			if (string.IsNullOrEmpty(listPath))
			{
				continue;
			}
			if (!Directory.Exists(listPath))
			{
				Log("Skipping previousRunPath " + listPath + " because it does not exist", LogLevel.Warning);
				continue;
			}
			foreach (FileCopyRequest entry in FileCopyLog.FromCsvFile(FileCopyLog.GetFileName(listPath, FileCopyLog.LogType.Added)).Except(FileCopyLog.FromCsvFile(FileCopyLog.GetFileName(listPath, FileCopyLog.LogType.Copied))))
			{
				Log("Adding " + entry.FileDestination);
				_fileCopyPriorityQueue.Enqueue(0, entry);
			}
		}
	}

	public void Dispose()
	{
		FlushLogs();
	}
}
