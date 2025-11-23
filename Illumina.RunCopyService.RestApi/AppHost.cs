using System;
using System.Collections.Generic;
using System.Threading;
using Funq;
using Illumina.RunCopyService.Logging;
using ServiceStack;
using ServiceStack.ServiceHost;
using ServiceStack.WebHost.Endpoints;

namespace Illumina.RunCopyService.RestApi;

public class AppHost : AppHostHttpListenerBase
{
	private readonly CountdownEvent _serviceRequested = new CountdownEvent(1);

	public AppHost(IFileCopyManager fileCopyManager, IEnumerable<ILogger> loggers)
		: base("FileCopy HttpListener", typeof(FileCopyService).Assembly)
	{
		base.Container.Register(fileCopyManager);
		base.Container.Register(loggers);
		if (fileCopyManager != null)
		{
			fileCopyManager.ShutdownRequested += delegate
			{
			};
		}
	}

	public void Shutdown()
	{
		try
		{
			_serviceRequested.Signal();
			_serviceRequested.Wait();
			Thread.Sleep(3000);
			Stop();
		}
		catch (Exception exception)
		{
			Console.WriteLine("Shutdown exception from being called multiple times: " + exception);
		}
	}

	public override void Configure(Container container)
	{
		new CustomActionHandler(delegate(IHttpRequest httpReq, IHttpResponse httpRes)
		{
			httpRes.StatusCode = 503;
			httpRes.StatusDescription = "Unavailable";
			httpRes.Write("Service Unavailable");
			httpRes.EndRequest();
		});
		SetConfig(new EndpointHostConfig
		{
			PreExecuteServiceFilter = delegate
			{
				_serviceRequested.AddCount();
			},
			PostExecuteServiceFilter = delegate
			{
				_serviceRequested.Signal();
			}
		});
	}
}
