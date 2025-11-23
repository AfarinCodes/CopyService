using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/status")]
public class Status : IReturn<StatusResponse>, IReturn
{
	public string Requestor { get; set; }
}
