using System.Collections.Generic;
using System.Threading;

namespace Illumina.RunCopyService;

public class QueueWithEvent<T>
{
	public Queue<T> Queue { get; set; }

	public ManualResetEvent Event { get; set; }

	public QueueWithEvent()
	{
		Queue = new Queue<T>();
		Event = new ManualResetEvent(initialState: false);
	}
}
