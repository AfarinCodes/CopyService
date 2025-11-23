using System.Collections.Generic;

namespace Illumina.RunCopyService.RestApi;

public class StatusResponse
{
	public string RunCopyServiceVersion { get; set; }

	public bool Success { get; set; }

	public string Message { get; set; }

	public string UpSince { get; set; }

	public int FileCopyThreadCount { get; set; }

	public List<FileCopyRequest> Queue { get; set; }

	public FileCopiedInfo CopiedStats { get; set; }

	public StatusResponse(bool success)
	{
		Success = success;
	}
}
