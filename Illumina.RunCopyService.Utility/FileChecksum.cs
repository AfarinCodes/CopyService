using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Illumina.RunCopyService.Utility;

public class FileChecksum
{
	public static string ComputeChecksum(string filename)
	{
		using BufferedStream stream = new BufferedStream(File.OpenRead(filename), 1200000);
		return HexStringFromHash(new MD5CryptoServiceProvider().ComputeHash(stream));
	}

	public static string ComputeChecksumProg(string filename, Func<int, bool> prog)
	{
		long fileSize = FileSize.Get(filename);
		byte[] buffer = new byte[1200000];
		using BufferedStream stream = new BufferedStream(File.OpenRead(filename), 1200000);
		int offset = 0;
		int previousProgressPercent = -1;
		MD5CryptoServiceProvider md5 = new MD5CryptoServiceProvider();
		for (int bytesRead = stream.Read(buffer, 0, buffer.Length); bytesRead > 0; bytesRead = stream.Read(buffer, 0, buffer.Length))
		{
			offset += md5.TransformBlock(buffer, 0, bytesRead, null, 0);
			int currentProgressPercent = (int)((double)offset / (double)fileSize * 100.0);
			if (currentProgressPercent > previousProgressPercent)
			{
				previousProgressPercent = currentProgressPercent;
				if (prog != null && !prog(currentProgressPercent))
				{
					throw new Exception("Checksum compute exit request");
				}
			}
		}
		md5.TransformFinalBlock(buffer, 0, 0);
		return HexStringFromHash(md5.Hash);
	}

	public static bool VerifyFileChecksum(string checksumOrig, string checksumNew)
	{
		return StringComparer.OrdinalIgnoreCase.Compare(checksumOrig, checksumNew) == 0;
	}

	public static string HexStringFromHash(byte[] hash)
	{
		StringBuilder sBuilder = new StringBuilder();
		foreach (byte t in hash)
		{
			sBuilder.Append(t.ToString("x2"));
		}
		return sBuilder.ToString();
	}
}
