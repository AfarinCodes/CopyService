using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Illumina.RunCopyService;

public class FileCopyLog
{
	public enum LogType
	{
		Added,
		Copied,
		Error
	}

	public static string ToCsv(FileCopyRequest fcr)
	{
		return string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8}", fcr.FileSource, fcr.FileDestination, fcr.MaxTimeSpanForRequeueOnError.TotalMinutes, fcr.DeleteSourceAfterCopy, fcr.VerifyAfterCopy, fcr.RunFolderLogPath, fcr.Checksum, string.IsNullOrEmpty(fcr.LastExceptionMsg) ? "" : fcr.LastExceptionMsg, fcr.MillisecondsSpentCopying);
	}

	public static FileCopyRequest FromCsv(string csv)
	{
		string[] values = csv.Split(',');
		if (9 != values.Length)
		{
			throw new Exception("Invalid split length " + values.Length);
		}
		return new FileCopyRequest
		{
			FileSource = values[0],
			FileDestination = values[1],
			MaxTimeSpanForRequeueOnError = new TimeSpan(0, (int)double.Parse(values[2]), 0),
			DeleteSourceAfterCopy = bool.Parse(values[3]),
			VerifyAfterCopy = bool.Parse(values[4]),
			RunFolderLogPath = values[5],
			Checksum = values[6],
			LastExceptionMsg = values[7],
			MillisecondsSpentCopying = long.Parse(values[8])
		};
	}

	public static List<FileCopyRequest> FromCsvFile(string filename)
	{
		List<FileCopyRequest> r = new List<FileCopyRequest>();
		if (File.Exists(filename))
		{
			using StreamReader streamReader = new StreamReader(filename);
			for (string line = streamReader.ReadLine(); line != null; line = streamReader.ReadLine())
			{
				FileCopyRequest entry = FromCsv(line);
				r.Add(entry);
			}
		}
		return r;
	}

	public static void ToCsvFile(List<FileCopyRequest> list, string filename)
	{
		if (File.Exists(filename))
		{
			File.Delete(filename);
		}
		string path = Path.GetDirectoryName(filename);
		if (path != null && !Directory.Exists(path))
		{
			Directory.CreateDirectory(path);
		}
		using StreamWriter streamWriter = new StreamWriter(filename);
		foreach (string line in list.Select(ToCsv))
		{
			streamWriter.WriteLine(line);
		}
	}

	public static string GetFileName(string path, LogType logType)
	{
		return Path.Combine(path, string.Concat("Files", logType, ".csv"));
	}

	public static void AppendToLog(LogType logType, FileCopyRequest fileCopyRequest, object sync, Action<string> err)
	{
		if (!string.IsNullOrEmpty(fileCopyRequest.RunFolderLogPath))
		{
			if (Directory.Exists(fileCopyRequest.RunFolderLogPath))
			{
				string filename = GetFileName(fileCopyRequest.RunFolderLogPath, logType);
				lock (sync)
				{
					AppendToCsvFile(fileCopyRequest, filename);
					return;
				}
			}
			err(string.Concat("Cannot update ", logType, " file log because ", fileCopyRequest.RunFolderLogPath, " does not exist"));
		}
		else
		{
			err(string.Concat("Cannot update ", logType, " file log because ", fileCopyRequest.FileDestination, " did not specify a RunFolderLogPath"));
		}
	}

	public static void AppendToCsvFile(FileCopyRequest fileCopyRequest, string filename)
	{
		File.AppendAllText(filename, $"{ToCsv(fileCopyRequest)}{Environment.NewLine}");
	}
}
