namespace Illumina.RunCopyService.RestApi;

public class FileCopyReadyResponse
{
	public bool Success { get; set; }

	public bool IsReady { get; set; }

	public string Message { get; set; }

	public FileCopyReadyResponse(bool success, bool isReady, string message)
	{
		Success = success;
		IsReady = isReady;
		Message = message;
	}
}
