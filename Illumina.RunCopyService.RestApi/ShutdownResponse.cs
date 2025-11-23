namespace Illumina.RunCopyService.RestApi;

public class ShutdownResponse
{
	public bool Success { get; set; }

	public string Message { get; set; }

	public ShutdownResponse(bool success)
	{
		Success = success;
	}
}
