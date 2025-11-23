using System;
using System.Collections.Generic;
using Illumina.RunCopyService.Utility;
using ServiceStack.ServiceInterface;

namespace Illumina.RunCopyService.RestApi;

public class StatusService : Service
{
	private readonly IFileCopyManager _fileCopyManager;

	public StatusService(IFileCopyManager fileCopyManager)
	{
		_fileCopyManager = fileCopyManager;
	}

	public object Any(Status request)
	{
		if (request == null)
		{
			return new StatusResponse(success: false)
			{
				Message = "Request is empty"
			};
		}
		if (_fileCopyManager == null)
		{
			return new StatusResponse(success: false)
			{
				Message = "File copy manager unavailable"
			};
		}
		try
		{
			List<FileCopyRequest> fileCopyList;
			try
			{
				fileCopyList = _fileCopyManager.GetCopyList();
			}
			catch (Exception)
			{
				fileCopyList = new List<FileCopyRequest>();
			}
			DateTime upSince = _fileCopyManager.UpSince();
			StatusResponse response = new StatusResponse(success: true)
			{
				RunCopyServiceVersion = "1.0.20",
				Message = "Files to copy " + fileCopyList.Count,
				UpSince = upSince.ToLongDateString() + " " + upSince.ToLongTimeString(),
				FileCopyThreadCount = _fileCopyManager.FileCopyThreadCount(),
				Queue = fileCopyList,
				CopiedStats = _fileCopyManager.GetCopiedStats()
			};
			foreach (FileCopyRequest e2 in response.Queue)
			{
				if (!(null == e2) && e2.FileSizeBytes != 0L)
				{
					try
					{
						e2.FileSizeBytes = FileSize.Get(e2.FileSource);
					}
					catch (Exception)
					{
						e2.FileSizeBytes = -1L;
					}
				}
			}
			return response;
		}
		catch (Exception e)
		{
			return new StatusResponse(success: false)
			{
				Message = e.ToString()
			};
		}
	}
}
