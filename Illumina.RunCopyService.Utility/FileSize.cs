using System;
using System.IO;

namespace Illumina.RunCopyService.Utility;

public static class FileSize
{
	public static long Get(string filename)
	{
		return new FileInfo(filename).Length;
	}

	public static string FileSizeString(string filename)
	{
		return Get(filename).ToPrettySize(1);
	}

	public static string ToPrettySize(this int value, int decimalPlaces = 0)
	{
		return ((long)value).ToPrettySize(decimalPlaces);
	}

	public static string ToPrettySize(this long value, int decimalPlaces = 0)
	{
		if (value <= 1099511627776L)
		{
			if (value <= 1073741824)
			{
				if (value <= 1048576)
				{
					if (value <= 1024)
					{
						return $"{Math.Round((double)value, decimalPlaces)}B";
					}
					return $"{Math.Round((double)value / 1024.0, decimalPlaces)}Kb";
				}
				return $"{Math.Round((double)value / 1048576.0, decimalPlaces)}Mb";
			}
			return $"{Math.Round((double)value / 1073741824.0, decimalPlaces)}Gb";
		}
		return $"{Math.Round((double)value / 1099511627776.0, decimalPlaces)}Tb";
	}
}
