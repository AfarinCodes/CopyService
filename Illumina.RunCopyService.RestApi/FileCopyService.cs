using System;
using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class FileCopyService : Service
{
	private readonly IFileCopyManager _fileCopyManager;

	public FileCopyService(IFileCopyManager fileCopyManager)
	{
		_fileCopyManager = fileCopyManager;
	}

	public object Any(FileCopy request)
	{
		if (request == null)
		{
			return new FileCopyResponse(success: false, "Request is empty");
		}
		if (_fileCopyManager == null)
		{
			return new FileCopyResponse(success: false, "File copy manager unavailable");
		}
		try
		{
			_fileCopyManager.AddCopyRequest(request.FileSource, request.FileDestination, request.MaxMinsForRequeueOnError, request.DeleteSourceAfterCopy, request.VerifyAfterCopy, request.RunFolderLogPath, skipFilesAddedLogging: false);
			return new FileCopyResponse(success: true);
		}
		catch (Exception e)
		{
			return new FileCopyResponse(success: false, e.ToString());
		}
	}
}
