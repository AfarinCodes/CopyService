using System;

namespace Illumina.RunCopyService;

public class FileCopyRequest
{
	public string FileSource { get; set; }

	public string FileDestination { get; set; }

	public TimeSpan MaxTimeSpanForRequeueOnError { get; set; }

	public bool DeleteSourceAfterCopy { get; set; }

	public bool VerifyAfterCopy { get; set; }

	public string RunFolderLogPath { get; set; }

	public int TriedAttempts { get; set; }

	public long FileSizeBytes { get; set; }

	public int PercentCopied { get; set; }

	public int PercentVerified { get; set; }

	public long MillisecondsSpentCopying { get; set; }

	public string Checksum { get; set; }

	public string LastExceptionMsg { get; set; }

	public DateTime RequestMadeDateTime { get; set; }

	public static bool operator ==(FileCopyRequest a, FileCopyRequest b)
	{
		if ((object)a == b)
		{
			return true;
		}
		if ((object)a == null || (object)b == null)
		{
			return false;
		}
		if (a.FileSource == b.FileSource)
		{
			return a.FileDestination == b.FileDestination;
		}
		return false;
	}

	public static bool operator !=(FileCopyRequest left, FileCopyRequest right)
	{
		return !(left == right);
	}

	protected bool Equals(FileCopyRequest other)
	{
		if (string.Equals(FileSource, other.FileSource))
		{
			return string.Equals(FileDestination, other.FileDestination);
		}
		return false;
	}

	public override bool Equals(object obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (this == obj)
		{
			return true;
		}
		if (obj.GetType() != GetType())
		{
			return false;
		}
		return Equals((FileCopyRequest)obj);
	}

	public override int GetHashCode()
	{
		return (((FileSource != null) ? FileSource.GetHashCode() : 0) * 397) ^ ((FileDestination != null) ? FileDestination.GetHashCode() : 0);
	}
}
