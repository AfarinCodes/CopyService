using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Illumina.RunCopyService.Common;

namespace Illumina.RunCopyService;

public class PriorityQueue<T> : IPriorityQueue<T>
{
	private readonly int _maxPriorities;

	protected readonly QueueWithEvent<T>[] Queues;

	protected readonly WaitHandle[][] QueueEventWaitHandles;

	protected int QueueEventWaitHandleIndex;

	private readonly object _queuesSync = new object();

	public PriorityQueue(int maxPriorities, ManualResetEvent stopEvent)
	{
		_maxPriorities = maxPriorities;
		Queues = (from i in Enumerable.Range(0, _maxPriorities)
			select new QueueWithEvent<T>()).ToArray();
		QueueEventWaitHandles = Permutations.GetPermutations(((IEnumerable<QueueWithEvent<T>>)Queues).Select((Func<QueueWithEvent<T>, int, WaitHandle>)((QueueWithEvent<T> @event, int i) => @event.Event)), _maxPriorities).Select(delegate(IEnumerable<WaitHandle> a)
		{
			List<WaitHandle> list = a.ToList();
			list.Add(stopEvent);
			return list.ToArray();
		}).ToArray();
	}

	protected void EnqueueOptional(int priority, T t, bool setEvent = true)
	{
		if (priority > _maxPriorities || priority < 0)
		{
			throw new Exception("Invalid enqueue priority " + priority + ", max " + _maxPriorities);
		}
		lock (_queuesSync)
		{
			Queues[priority].Queue.Enqueue(t);
			if (setEvent)
			{
				Queues[priority].Event.Set();
			}
		}
	}

	public virtual void Enqueue(int priority, T t)
	{
		EnqueueOptional(priority, t);
	}

	public virtual T Dequeue(int priority)
	{
		if (priority > _maxPriorities || priority < 0)
		{
			throw new Exception("Invalid dequeue priority " + priority + ", max " + _maxPriorities);
		}
		lock (_queuesSync)
		{
			QueueWithEvent<T> queue = Queues[priority];
			if (queue.Queue.Count < 1)
			{
				queue.Event.Reset();
				return default(T);
			}
			T val = queue.Queue.Dequeue();
			if (queue.Queue.Count < 1)
			{
				queue.Event.Reset();
			}
			return val;
		}
	}

	public int Count()
	{
		lock (_queuesSync)
		{
			return Queues.Sum((QueueWithEvent<T> x) => x.Queue.Count);
		}
	}

	public int Count(int priority)
	{
		if (priority < 0 || priority > _maxPriorities)
		{
			return -1;
		}
		lock (_queuesSync)
		{
			return Queues[priority].Queue.Count;
		}
	}

	public virtual int WaitAny()
	{
		int waitHandleIndex = Math.Abs(Interlocked.Increment(ref QueueEventWaitHandleIndex) % QueueEventWaitHandles.Length);
		int permutedIndex = WaitHandle.WaitAny(QueueEventWaitHandles[waitHandleIndex]);
		WaitHandle permutatedWaitHandle = QueueEventWaitHandles[waitHandleIndex][permutedIndex];
		return Array.IndexOf(QueueEventWaitHandles[0], permutatedWaitHandle, 0);
	}

	public List<T> ToList()
	{
		List<T> list = new List<T>(Count());
		list.AddRange(Queues.SelectMany((QueueWithEvent<T> queue) => queue.Queue));
		return list;
	}

	public int GetMaxPriorities()
	{
		return _maxPriorities;
	}
}
