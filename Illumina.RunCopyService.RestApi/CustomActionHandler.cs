using System;
using System.Web;
using ServiceStack.ServiceHost;
using ServiceStack.WebHost.Endpoints.Extensions;
using ServiceStack.WebHost.Endpoints.Support;

namespace Illumina.RunCopyService.RestApi;

public class CustomActionHandler : IServiceStackHttpHandler, IHttpHandler
{
	public Action<IHttpRequest, IHttpResponse> Action { get; set; }

	public bool IsReusable => false;

	public CustomActionHandler(Action<IHttpRequest, IHttpResponse> action)
	{
		if (action == null)
		{
			throw new Exception("Action was not supplied to ActionHandler");
		}
		Action = action;
	}

	public void ProcessRequest(IHttpRequest httpReq, IHttpResponse httpRes, string operationName)
	{
		Action(httpReq, httpRes);
	}

	public void ProcessRequest(HttpContext context)
	{
		ProcessRequest(context.Request.ToRequest(GetType().Name), context.Response.ToResponse(), GetType().Name);
	}
}
