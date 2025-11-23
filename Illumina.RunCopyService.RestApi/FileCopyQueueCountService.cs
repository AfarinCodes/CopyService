using System;
using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class FileCopyQueueCountService : Service
{
	private readonly IFileCopyManager _fileCopyManager;

	public FileCopyQueueCountService(IFileCopyManager fileCopyManager)
	{
		_fileCopyManager = fileCopyManager;
	}

	public object Any(FileCopyQueueCount request)
	{
		if (request == null)
		{
			return new FileCopyQueueCountReply
			{
				Success = false
			};
		}
		if (_fileCopyManager == null)
		{
			return new FileCopyQueueCountReply
			{
				Success = false
			};
		}
		try
		{
			return new FileCopyQueueCountReply
			{
				InitialQueue = _fileCopyManager.QueueCountGood(),
				ErrorQueue = _fileCopyManager.QueueCountError(),
				TotalBacklog = _fileCopyManager.QueueCountTotal(),
				Success = true
			};
		}
		catch (Exception)
		{
			return new FileCopyQueueCountReply
			{
				Success = false
			};
		}
	}
}
