using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/filecopy")]
public class FileCopy : IReturn<FileCopyResponse>, IReturn
{
	public string FileSource { get; set; }

	public string FileDestination { get; set; }

	public int MaxMinsForRequeueOnError { get; set; }

	public bool DeleteSourceAfterCopy { get; set; }

	public bool VerifyAfterCopy { get; set; }

	public string RunFolderLogPath { get; set; }
}
