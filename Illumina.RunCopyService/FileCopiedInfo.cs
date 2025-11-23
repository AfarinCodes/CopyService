using System;
using System.Collections.Generic;
using System.Linq;

namespace Illumina.RunCopyService;

public class FileCopiedInfo
{
	public long BytesCopied { get; set; }

	public uint FilesCopied { get; set; }

	public long TimeCopying { get; set; }

	public int TimeChecksumming { get; set; }

	public double BytesPerSecond
	{
		get
		{
			if (TimeCopying != 0L)
			{
				return (double)BytesCopied / (double)TimeCopying;
			}
			return 0.0;
		}
	}

	public int Errors { get; set; }

	public Queue<Run> Runs { get; set; }

	public void Update(FileCopyRequest fileCopyRequest)
	{
		BytesCopied += fileCopyRequest.FileSizeBytes;
		uint filesCopied = FilesCopied + 1;
		FilesCopied = filesCopied;
		TimeCopying += fileCopyRequest.MillisecondsSpentCopying / 1000;
		Errors += fileCopyRequest.TriedAttempts;
		Run run = new Run
		{
			FilesCopied = 1,
			Folder = fileCopyRequest.RunFolderLogPath
		};
		bool added = false;
		if (Runs == null)
		{
			Runs = new Queue<Run>();
		}
		Queue<Run> runs = Runs;
		Func<Run, bool> func = default(Func<Run, bool>);
		Func<Run, bool> func2 = func;
		if (func2 == null)
		{
			func2 = (func = (Run r) => r.Folder == run.Folder);
		}
		using (IEnumerator<Run> enumerator = runs.Where(func2).GetEnumerator())
		{
			if (enumerator.MoveNext())
			{
				Run current = enumerator.Current;
				int filesCopied2 = current.FilesCopied + 1;
				current.FilesCopied = filesCopied2;
				added = true;
			}
		}
		if (!added)
		{
			Runs.Enqueue(run);
		}
		if (Runs.Count > 5)
		{
			Runs.Dequeue();
		}
	}
}
