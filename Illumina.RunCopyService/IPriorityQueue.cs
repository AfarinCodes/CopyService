using System.Collections.Generic;

namespace Illumina.RunCopyService;

public interface IPriorityQueue<T>
{
	void Enqueue(int priority, T t);

	T Dequeue(int priority);

	int Count();

	int Count(int priority);

	int WaitAny();

	List<T> ToList();

	int GetMaxPriorities();
}
