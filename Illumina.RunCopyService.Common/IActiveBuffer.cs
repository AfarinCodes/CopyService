using System;

namespace Illumina.RunCopyService.Common;

public interface IActiveBuffer<in T> : IDisposable
{
	void Queue(T t);
}
