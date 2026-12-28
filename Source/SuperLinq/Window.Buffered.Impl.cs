namespace SuperLinq;

public static partial class SuperEnumerable
{
	private enum WindowType
	{
		Normal,
		Left,
		Right,
	}

	private static IEnumerable<TResult> WindowImpl<TSource, TResult>(
		IEnumerable<TSource> source,
		TSource[]? array,
		int size,
		WindowType type,
		ReadOnlySpanFunc<TSource, TResult> projector)
	{
		if (size > 0 && source is IList<TSource> list)
			return new BufferedWindowIterator<TSource, TResult>(list, array, size, type, projector);

		return WindowCore(source, array, size, type, projector);
	}

	private static IEnumerable<TResult> WindowCore<TSource, TResult>(
		IEnumerable<TSource> source,
		TSource[]? array,
		int size,
		WindowType type,
		ReadOnlySpanFunc<TSource, TResult> projector)
	{
		array ??= new TSource[size];
		var n = 0;

		foreach (var i in source)
		{
			if (n < size)
			{
				array[n++] = i;
				if (type == WindowType.Right || n == size)
					yield return projector(new ReadOnlySpan<TSource>(array, 0, n));
			}
			else
			{
				array.AsSpan()[1..n].CopyTo(array);
				array[n - 1] = i;

				yield return projector(new ReadOnlySpan<TSource>(array, 0, n));
			}
		}

		if (type != WindowType.Left)
			yield break;

		for (var j = n == size ? 1 : 0; j < n; j++)
			yield return projector(new ArraySegment<TSource>(array, j, n - j));
	}

	private sealed class BufferedWindowIterator<TSource, TResult>(
		IList<TSource> source,
		TSource[]? array,
		int size,
		WindowType type,
		ReadOnlySpanFunc<TSource, TResult> projector
	) : ListIterator<TResult>
	{
		public override int Count => GetWindowCount(source.Count);

		private int GetWindowCount(int sourceCount) =>
			type == WindowType.Normal ? Math.Max(0, sourceCount - size + 1) : sourceCount;

		protected override IEnumerable<TResult> GetEnumerable() =>
			WindowCore(EnumerateSource(), array, size, type, projector);

		private IEnumerable<TSource> EnumerateSource()
		{
			var count = source.Count;
			for (var i = 0; i < count; i++)
				yield return source[i];
		}

		protected override TResult ElementAt(int index)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(index);
			var sourceCount = source.Count;
			ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, GetWindowCount(sourceCount));

			var start = type == WindowType.Right ? Math.Max(0, index - size + 1) : index;
			var length = type == WindowType.Right ? index - start + 1 : Math.Min(size, sourceCount - index);
			var buffer = array ?? new TSource[length];
			for (var i = 0; i < length; i++)
				buffer[i] = source[start + i];

			return projector(new ReadOnlySpan<TSource>(buffer, 0, length));
		}
	}
}
