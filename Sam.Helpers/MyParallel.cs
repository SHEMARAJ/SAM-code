using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Sam.Helpers;

public static class MyParallel
{
	private class ForStarter
	{
		private readonly List<Task> tasks = new List<Task>();

		private readonly Action<int> action;

		public ForStarter(int start, int count, Action<int> action)
		{
			this.action = action;
			for (int i = start; i < start + count; i++)
			{
				tasks.Add(new Task(InternalAction, i));
			}
		}

		public void Start()
		{
			foreach (Task task in tasks)
			{
				task.Start();
			}
			Task.WaitAll(tasks.ToArray());
		}

		private void InternalAction(object o)
		{
			action((int)o);
		}
	}

	private class InvokeStarter
	{
		private readonly List<Task> tasks = new List<Task>();

		public InvokeStarter(params Action[] actions)
		{
			foreach (Action action in actions)
			{
				tasks.Add(new Task(action));
			}
		}

		public InvokeStarter(int n, Action action)
		{
			for (int i = 0; i < n; i++)
			{
				tasks.Add(new Task(action));
			}
		}

		public void Start()
		{
			foreach (Task task in tasks)
			{
				task.Start();
			}
			Task.WaitAll(tasks.ToArray());
		}
	}

	public static void For(int start, int count, Action<int> action)
	{
		new ForStarter(start, count, action).Start();
	}

	public static void Invoke(params Action[] actions)
	{
		new InvokeStarter(actions).Start();
	}

	public static void Invoke(bool parallel, params Action[] actions)
	{
		if (!parallel)
		{
			for (int i = 0; i < actions.Length; i++)
			{
				actions[i]();
			}
		}
		else
		{
			Invoke(actions);
		}
	}

	public static void Invoke(int n, Action action)
	{
		new InvokeStarter(n, action).Start();
	}
}
