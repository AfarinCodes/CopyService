using System;
using System.Runtime.InteropServices;

namespace Illumina.RunCopyService.Utility;

public class FileCopyEx : IFileCopy
{
	private delegate FileCopyEnums.CopyProgressResult CopyProgressRoutine(long totalFileSize, long totalBytesTransferred, long streamSize, long streamBytesTransferred, uint dwStreamNumber, FileCopyEnums.CopyProgressCallbackReason dwCallbackReason, IntPtr hSourceFile, IntPtr hDestinationFile, IntPtr lpData);

	private Func<ProgressChanged, FileCopyEnums.CopyProgressResult> _progressChanged;

	private int _percentCompleted;

	private ulong _microSecondsSpentReading;

	private ulong _microSecondsSpentWriting;

	private ulong _totalBytesCopied;

	public bool Copy(string source, string destination, bool overwrite, bool nobuffering, Func<ProgressChanged, FileCopyEnums.CopyProgressResult> handler)
	{
		int isCancelled = 0;
		_percentCompleted = 0;
		try
		{
			FileCopyEnums.CopyFileFlags copyFileFlags = FileCopyEnums.CopyFileFlags.COPY_FILE_RESTARTABLE;
			if (!overwrite)
			{
				copyFileFlags |= FileCopyEnums.CopyFileFlags.COPY_FILE_FAIL_IF_EXISTS;
			}
			if (nobuffering)
			{
				copyFileFlags |= FileCopyEnums.CopyFileFlags.COPY_FILE_NO_BUFFERING;
			}
			if (handler != null)
			{
				_progressChanged = (Func<ProgressChanged, FileCopyEnums.CopyProgressResult>)Delegate.Combine(_progressChanged, handler);
			}
			_microSecondsSpentReading = 0uL;
			_microSecondsSpentWriting = 0uL;
			_totalBytesCopied = 0uL;
			TimedActivity timedActivity = new TimedActivity(null);
			timedActivity.Restart();
			if (!CopyFileEx(source, destination, CopyProgressHandler, IntPtr.Zero, ref isCancelled, copyFileFlags))
			{
				throw new Exception("FileCopyEx failed");
			}
			_microSecondsSpentReading += (ulong)timedActivity.GetMicroSeconds();
			_microSecondsSpentWriting = _microSecondsSpentReading;
			_totalBytesCopied = (ulong)FileSize.Get(destination);
			return true;
		}
		catch (Exception)
		{
			if (handler != null && _progressChanged != null)
			{
				_progressChanged = (Func<ProgressChanged, FileCopyEnums.CopyProgressResult>)Delegate.Remove(_progressChanged, handler);
			}
			throw;
		}
	}

	public ulong GetMsSpentReading()
	{
		return _microSecondsSpentReading / 1000;
	}

	public ulong GetMsSpentWriting()
	{
		return _microSecondsSpentWriting / 1000;
	}

	public ulong GetTotalBytesCopied()
	{
		return _totalBytesCopied;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool CopyFileEx(string lpExistingFileName, string lpNewFileName, CopyProgressRoutine lpProgressRoutine, IntPtr lpData, ref int pbCancel, FileCopyEnums.CopyFileFlags dwCopyFlags);

	private FileCopyEnums.CopyProgressResult CopyProgressHandler(long total, long transferred, long streamSize, long streamByteTrans, uint dwStreamNumber, FileCopyEnums.CopyProgressCallbackReason reason, IntPtr hSourceFile, IntPtr hDestinationFile, IntPtr lpData)
	{
		if (reason == FileCopyEnums.CopyProgressCallbackReason.CALLBACK_CHUNK_FINISHED)
		{
			if (_progressChanged == null)
			{
				return FileCopyEnums.CopyProgressResult.PROGRESS_CONTINUE;
			}
			int percentCompletedUpdate = (int)((double)transferred / (double)total * 100.0);
			if (percentCompletedUpdate != _percentCompleted)
			{
				_percentCompleted = percentCompletedUpdate;
				return _progressChanged(new ProgressChanged
				{
					Percent = _percentCompleted
				});
			}
		}
		return FileCopyEnums.CopyProgressResult.PROGRESS_CONTINUE;
	}
}
