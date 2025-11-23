using System;
using System.IO;
using Illumina.RunCopyService.Utility;

namespace Illumina.RunCopyService;

public class FileCopyIlmn : IFileCopy
{
	private readonly byte[] _byteBuffer;

	private ulong _microSecondsSpentReading;

	private ulong _microSecondsSpentWriting;

	private ulong _totalBytesCopied;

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

	public FileCopyIlmn(int fileCopyBufferSize)
	{
		_byteBuffer = new byte[fileCopyBufferSize];
	}

	public bool Copy(string source, string destination, bool overwrite, bool nobuffering, Func<ProgressChanged, FileCopyEnums.CopyProgressResult> handler)
	{
		int isCancelled = 0;
		FileCopyEnums.CopyFileFlags copyFileFlags = FileCopyEnums.CopyFileFlags.COPY_FILE_RESTARTABLE;
		if (!overwrite)
		{
			copyFileFlags |= FileCopyEnums.CopyFileFlags.COPY_FILE_FAIL_IF_EXISTS;
		}
		if (nobuffering)
		{
			copyFileFlags |= FileCopyEnums.CopyFileFlags.COPY_FILE_NO_BUFFERING;
		}
		if (!CopyFileEx(source, destination, handler, ref isCancelled, copyFileFlags))
		{
			throw new Exception("File Copy failed");
		}
		return true;
	}

	private bool CopyFileEx(string lpExistingFileName, string lpNewFileName, Func<ProgressChanged, FileCopyEnums.CopyProgressResult> progressChanged, ref int pbCancel, FileCopyEnums.CopyFileFlags dwCopyFlags)
	{
		if (!File.Exists(lpExistingFileName))
		{
			return false;
		}
		_microSecondsSpentReading = 0uL;
		_microSecondsSpentWriting = 0uL;
		_totalBytesCopied = 0uL;
		using (BinaryReader br = new BinaryReader(File.Open(lpExistingFileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
		{
			long originalSrcFileLengthInBytes = br.BaseStream.Length;
			using (FileStream outFile = File.Open(lpNewFileName, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
			{
				using BinaryWriter bw = new BinaryWriter(outFile);
				int bytesTransferred = 0;
				int percentCompleted = 0;
				TimedActivity timedActivity = new TimedActivity(null);
				while (br.BaseStream.Position < originalSrcFileLengthInBytes)
				{
					timedActivity.Restart();
					int bytesRead = br.Read(_byteBuffer, 0, _byteBuffer.Length);
					if (br.BaseStream.Length < originalSrcFileLengthInBytes)
					{
						return false;
					}
					_microSecondsSpentReading += (ulong)timedActivity.GetMicroSeconds();
					_totalBytesCopied += (ulong)bytesRead;
					timedActivity.Restart();
					bw.Write(_byteBuffer, 0, bytesRead);
					_microSecondsSpentWriting += (ulong)timedActivity.GetMicroSeconds();
					bytesTransferred += bytesRead;
					if (progressChanged == null)
					{
						continue;
					}
					int percentCompletedUpdated2 = (int)((double)bytesTransferred / (double)br.BaseStream.Length * 100.0);
					if (percentCompletedUpdated2 != percentCompleted && percentCompletedUpdated2 < 100)
					{
						percentCompleted = percentCompletedUpdated2;
						if (CopyProgressHandler(percentCompleted, FileCopyEnums.CopyProgressCallbackReason.CALLBACK_CHUNK_FINISHED, progressChanged) != 0)
						{
							pbCancel = 1;
							return false;
						}
					}
				}
				timedActivity.Restart();
				bw.Flush();
				outFile.Flush(flushToDisk: true);
				_microSecondsSpentWriting += (ulong)timedActivity.GetMicroSeconds();
				if (progressChanged != null)
				{
					int percentCompletedUpdated = (int)((double)bytesTransferred / (double)br.BaseStream.Length * 100.0);
					if (percentCompletedUpdated != percentCompleted)
					{
						percentCompleted = percentCompletedUpdated;
						if (CopyProgressHandler(percentCompleted, FileCopyEnums.CopyProgressCallbackReason.CALLBACK_CHUNK_FINISHED, progressChanged) != 0)
						{
							pbCancel = 1;
							return false;
						}
					}
				}
			}
			if (FileSize.Get(lpNewFileName) != originalSrcFileLengthInBytes)
			{
				return false;
			}
		}
		return true;
	}

	private static FileCopyEnums.CopyProgressResult CopyProgressHandler(int percentCompleted, FileCopyEnums.CopyProgressCallbackReason reason, Func<ProgressChanged, FileCopyEnums.CopyProgressResult> progressChanged)
	{
		if (reason == FileCopyEnums.CopyProgressCallbackReason.CALLBACK_CHUNK_FINISHED)
		{
			return progressChanged?.Invoke(new ProgressChanged
			{
				Percent = percentCompleted
			}) ?? FileCopyEnums.CopyProgressResult.PROGRESS_CONTINUE;
		}
		return FileCopyEnums.CopyProgressResult.PROGRESS_CONTINUE;
	}
}
