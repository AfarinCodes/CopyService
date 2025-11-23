using System;

namespace Illumina.RunCopyService.Utility;

public class FileCopyEnums
{
	public enum CopyProgressResult : uint
	{
		PROGRESS_CONTINUE,
		PROGRESS_CANCEL,
		PROGRESS_STOP,
		PROGRESS_QUIET
	}

	[Flags]
	public enum CopyFileFlags : uint
	{
		COPY_FILE_FAIL_IF_EXISTS = 1u,
		COPY_FILE_NO_BUFFERING = 0x1000u,
		COPY_FILE_RESTARTABLE = 2u,
		COPY_FILE_OPEN_SOURCE_FOR_WRITE = 4u,
		COPY_FILE_ALLOW_DECRYPTED_DESTINATION = 8u
	}

	public enum CopyProgressCallbackReason : uint
	{
		CALLBACK_CHUNK_FINISHED,
		CALLBACK_STREAM_SWITCH
	}
}
