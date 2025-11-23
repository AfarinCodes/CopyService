using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/filecopyready")]
public class FileCopyReady : IReturn<FileCopyReadyResponse>, IReturn
{
	public string Requestor { get; set; }
}
