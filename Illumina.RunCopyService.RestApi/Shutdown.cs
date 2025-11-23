using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/shutdown")]
public class Shutdown : IReturn<ShutdownResponse>, IReturn
{
	public string Requestor { get; set; }

	public bool WaitForQueueEmpty { get; set; }
}
