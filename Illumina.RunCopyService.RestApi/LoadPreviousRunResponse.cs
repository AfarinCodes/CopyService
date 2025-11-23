namespace Illumina.RunCopyService.RestApi;

public class LoadPreviousRunResponse
{
	public bool Success { get; set; }

	public string Exception { get; set; }

	public LoadPreviousRunResponse(bool success)
	{
		Success = success;
	}

	public LoadPreviousRunResponse(bool success, string exception)
	{
		Success = success;
		Exception = exception;
	}
}
