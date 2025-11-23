using System;

namespace Illumina.RunCopyService.Utility;

public class TimedActivity : IDisposable
{
	private readonly Action<long> _action;

	private DateTime _startTime;

	public TimedActivity(Action<long> action)
	{
		_startTime = DateTime.Now;
		_action = action;
	}

	public long GetMicroSeconds()
	{
		return (long)((DateTime.Now - _startTime).TotalMilliseconds * 1000.0);
	}

	public long GetMilliSeconds()
	{
		return GetMicroSeconds() / 1000;
	}

	public void Dispose()
	{
		if (_action != null)
		{
			_action(GetMilliSeconds());
		}
	}

	public void Restart()
	{
		_startTime = DateTime.Now;
	}
}
