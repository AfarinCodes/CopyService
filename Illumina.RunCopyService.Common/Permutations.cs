using System.Collections.Generic;
using System.Linq;

namespace Illumina.RunCopyService.Common;

public class Permutations
{
	public static IEnumerable<IEnumerable<T>> GetPermutations<T>(IEnumerable<T> list, int length)
	{
		if (length == 1)
		{
			return list.Select((T t) => new T[1] { t });
		}
		T[] enumerable = (list as T[]) ?? list.ToArray();
		return GetPermutations(enumerable, length - 1).SelectMany((IEnumerable<T> t) => enumerable.Where((T e) => !t.Contains(e)), (IEnumerable<T> t1, T t2) => t1.Concat(new T[1] { t2 }));
	}
}
