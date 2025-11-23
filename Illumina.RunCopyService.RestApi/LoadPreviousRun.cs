using ServiceStack.ServiceHost;

namespace Illumina.RunCopyService.RestApi;

[Route("/LoadPreviousRun")]
public class LoadPreviousRun : IReturn<LoadPreviousRunResponse>, IReturn
{
	public string FilesAddedPath { get; set; }

	public string FilesCopiedPath { get; set; }

	public string FileDestSearch { get; set; }

	public string FileDestReplace { get; set; }
}
