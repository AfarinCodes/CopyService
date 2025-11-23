using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class ShutdownService : Service
{
	private readonly IFileCopyManager _fileCopyManager;

	public ShutdownService(IFileCopyManager fileCopyManager)
	{
		_fileCopyManager = fileCopyManager;
	}

	public object Any(Shutdown request)
	{
		if (request == null)
		{
			return new ShutdownResponse(success: false)
			{
				Message = "Request null"
			};
		}
		if (string.IsNullOrEmpty(request.Requestor))
		{
			return new ShutdownResponse(success: false)
			{
				Message = "Requestor null or empty"
			};
		}
		if (_fileCopyManager == null)
		{
			return new ShutdownResponse(success: false)
			{
				Message = "FileCopyManager null"
			};
		}
		_fileCopyManager.Shutdown(request.Requestor, request.WaitForQueueEmpty);
		return new ShutdownResponse(success: true)
		{
			Message = "Shutdown request accepted"
		};
	}
}
