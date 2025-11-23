using System;
using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class FileCopyReadyService : Service
{
	private readonly IFileCopyManager _fileCopyManager;

	public FileCopyReadyService(IFileCopyManager fileCopyManager)
	{
		_fileCopyManager = fileCopyManager;
	}

	public object Any(FileCopyReady request)
	{
		if (request == null)
		{
			return new FileCopyReadyResponse(success: false, isReady: false, "FileCopyReady Request is empty");
		}
		if (_fileCopyManager == null)
		{
			return new FileCopyReadyResponse(success: false, isReady: false, "File copy manager unavailable");
		}
		try
		{
			bool isShuttingDown = _fileCopyManager.ShutDownRequestedSet();
			return new FileCopyReadyResponse(success: true, !isShuttingDown, "Ready to copy");
		}
		catch (Exception e)
		{
			return new FileCopyReadyResponse(success: false, isReady: false, "Exception " + e);
		}
	}
}
