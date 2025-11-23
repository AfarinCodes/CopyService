using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Illumina.RunCopyService.RestApi;
using Illumina.RunCopyService.Utility;

namespace Illumina.RunCopyService;

internal class Program
{
	private static int Main(string[] args)
	{
		try
		{
			Console.WriteLine("RunCopyService starting");
			List<string> helps = new List<string> { "/h", "/help", "/?" };
			if ((from arg in args
				from h in from h in helps
					where h == arg
					select h
				select (arg)).Any())
			{
				Reflection.GetMembers(new RunCopyServiceConfig().GetType(), "", delegate(string name, string typeName)
				{
					Console.WriteLine(" " + name + "=\"" + typeName + "\"");
				});
				return 0;
			}
			Console.WriteLine("RunCopyService updating configuration");
			RunCopyServiceConfig runCopyServiceConfig = new RunCopyServiceConfig();
			Regex paramRegex = new Regex("(.*)=(.*)");
			Func<string, IEnumerable<Match>> func = default(Func<string, IEnumerable<Match>>);
			Func<string, IEnumerable<Match>> func2 = func;
			if (func2 == null)
			{
				func2 = (func = (string arg) => from Match m in paramRegex.Matches(arg)
					where m.Groups.Count == 3
					select m);
			}
			foreach (Match i in args.SelectMany(func2))
			{
				Console.WriteLine(string.Concat(" Setting ", i.Groups[1], " = \"", i.Groups[2], "\""));
				Reflection.SetMembers(i.Groups[1].ToString(), i.Groups[2].ToString(), runCopyServiceConfig);
			}
			Factory factory = new Factory(runCopyServiceConfig);
			IFileCopyManager fileCopyManager = factory.CreateFileCopyManager();
			AppHost appHost;
			try
			{
				appHost = factory.CreateAppHost(fileCopyManager);
			}
			catch (Exception)
			{
				Console.Error.WriteLine("RCS could not start app host");
				fileCopyManager.Shutdown("RCS startup error", waitForQueueEmpty: false);
				return 127;
			}
			Console.WriteLine("RunCopyService Ready");
			fileCopyManager.WaitForShutdown();
			appHost.Shutdown();
			Console.WriteLine("RunCopyService done.");
			return 0;
		}
		catch (Exception e)
		{
			Console.Error.WriteLine("RCS encountered an exception, exiting " + e);
			return -1;
		}
	}
}
