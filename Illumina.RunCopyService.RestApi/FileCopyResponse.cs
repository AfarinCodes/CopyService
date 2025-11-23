namespace Illumina.RunCopyService.RestApi;

public class FileCopyResponse
{
	public bool Success { get; set; }

	public string Exception { get; set; }

	public FileCopyResponse(bool success)
	{
		Success = success;
	}

	public FileCopyResponse(bool success, string exception)
	{
		Success = success;
		Exception = exception;
	}
}
