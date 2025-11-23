using System.Threading;
using System.Timers;

namespace Illumina.RunCopyService;

public class FileCopyPriorityQueue : PriorityQueue<FileCopyRequest>
{
	private readonly System.Timers.Timer _filesWithErrorTimer;

	public const int FileWithErrorQueueIndex = 1;

	public int MaxMsBetweenErrorQueueTries { get; private set; }

	public FileCopyPriorityQueue(int maxMsBetweenErrorQueueTries, ManualResetEvent stopEvent)
		: base(2, stopEvent)
	{
		MaxMsBetweenErrorQueueTries = maxMsBetweenErrorQueueTries;
		_filesWithErrorTimer = new System.Timers.Timer(MaxMsBetweenErrorQueueTries);
		_filesWithErrorTimer.Elapsed += delegate
		{
			TimeOutOccured();
		};
		_filesWithErrorTimer.Start();
	}

	private void TimeOutOccured()
	{
		Queues[1].Event.Set();
	}

	public override void Enqueue(int priority, FileCopyRequest t)
	{
		bool shouldSetEvent = 1 != priority;
		EnqueueOptional(priority, t, shouldSetEvent);
		if (!shouldSetEvent)
		{
			Queues[1].Event.Reset();
		}
	}
}
