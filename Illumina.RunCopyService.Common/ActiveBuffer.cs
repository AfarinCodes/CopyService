using System;
using System.Collections.Generic;
using System.Threading;

namespace Illumina.RunCopyService.Common;

public abstract class ActiveBuffer<T> : IActiveBuffer<T>, IDisposable
{
	private readonly Queue<T> _buffer = new Queue<T>();

	private readonly ManualResetEvent _bufferHasData = new ManualResetEvent(initialState: false);

	private readonly ManualResetEvent _shutdownRequested = new ManualResetEvent(initialState: false);

	private Thread _thread;

	public bool WaitForEmptyBufferOnShutdown { get; set; }

	public int MillisecondsTimeout { get; set; }

	protected ActiveBuffer()
	{
		WaitForEmptyBufferOnShutdown = true;
		MillisecondsTimeout = 10000;
		_thread = new Thread(WorkQueue);
		_thread.Start();
	}

	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing)
	{
		_shutdownRequested.Set();
		Thread thread;
		lock (this)
		{
			thread = _thread;
			_thread = null;
		}
		thread?.Join();
	}

	public void Queue(T val)
	{
		lock (this)
		{
			_buffer.Enqueue(val);
			_bufferHasData.Set();
		}
	}

	private void WorkQueue()
	{
		WaitHandle[] signals = new WaitHandle[2] { _shutdownRequested, _bufferHasData };
		int index;
		do
		{
			index = WaitHandle.WaitAny(signals, MillisecondsTimeout);
			if (index == 258)
			{
				ProcessTimeout();
			}
			else
			{
				ProcessWorkItem();
			}
		}
		while (index != 0);
		ProcessRemainingData();
	}

	private int ProcessWorkItem()
	{
		bool hadData = false;
		T val = default(T);
		int bufferCount;
		lock (this)
		{
			if (_buffer.Count > 0)
			{
				hadData = true;
				val = _buffer.Dequeue();
				if (_buffer.Count < 1)
				{
					_bufferHasData.Reset();
				}
			}
			bufferCount = _buffer.Count;
		}
		if (hadData && !DoWorkOnEntry(val))
		{
			Queue(val);
		}
		return bufferCount;
	}

	private void ProcessRemainingData()
	{
		if (WaitForEmptyBufferOnShutdown)
		{
			while (ProcessWorkItem() > 0)
			{
			}
		}
	}

	protected abstract bool DoWorkOnEntry(T val);

	protected abstract void ProcessTimeout();
}
