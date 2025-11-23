using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/filecopyqueuecount")]
public class FileCopyQueueCount : IReturn<FileCopyQueueCountReply>, IReturn
{
}
