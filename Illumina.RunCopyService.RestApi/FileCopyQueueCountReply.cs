namespace Illumina.RunCopyService.RestApi;

public class FileCopyQueueCountReply
{
	public bool Success { get; set; }

	public int TotalBacklog { get; set; }

	public int InitialQueue { get; set; }

	public int ErrorQueue { get; set; }
}
