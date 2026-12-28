namespace SuperLinq;

public static partial class SuperEnumerable
{
	/// <summary>
	///	    Returns a sequence with a range of elements in the source sequence moved to a new offset.
	/// </summary>
	/// <typeparam name="T">
	///	    Type of the source sequence.
	/// </typeparam>
	/// <param name="source">
	///	    The source sequence.
	/// </param>
	/// <param name="fromIndex">
	///	    The zero-based index identifying the first element in the range of elements to move.
	/// </param>
	/// <param name="count">
	///	    The count of items to move.
	/// </param>
	/// <param name="toIndex">
	///	    The index where the specified range will be moved.
	/// </param>
	/// <returns>
	///	    A sequence with the specified range moved to the new position.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///	    <paramref name="source"/> is <see langword="null"/>.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException">
	///	    <paramref name="fromIndex"/>, <paramref name="count"/>, or <paramref name="toIndex"/> is less than <c>0</c>.
	/// </exception>
	/// <remarks>
	///	    This operator uses deferred execution and streams its results.
	/// </remarks>
	public static IEnumerable<T> Move<T>(this IEnumerable<T> source, int fromIndex, int count, int toIndex)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentOutOfRangeException.ThrowIfNegative(fromIndex);
		ArgumentOutOfRangeException.ThrowIfNegative(count);
		ArgumentOutOfRangeException.ThrowIfNegative(toIndex);

		return
			toIndex == fromIndex || count == 0
				? source :
			toIndex < fromIndex
				 ? Core(source, toIndex, fromIndex - toIndex, count)
				 : Core(source, fromIndex, count, toIndex - fromIndex);

		static IEnumerable<T> Core(IEnumerable<T> source, int bufferStartIndex, int bufferSize, int bufferYieldIndex)
		{
			var hasMore = true;
			bool MoveNext(IEnumerator<T> e) => hasMore && (hasMore = e.MoveNext());

			using var e = source.GetEnumerator();

			for (var i = 0; i < bufferStartIndex && MoveNext(e); i++)
				yield return e.Current;

			var buffer = new List<T>();
			for (var i = 0; i < bufferSize && MoveNext(e); i++)
				buffer.Add(e.Current);

			for (var i = 0; i < bufferYieldIndex && MoveNext(e); i++)
				yield return e.Current;

			foreach (var item in buffer)
				yield return item;

			while (MoveNext(e))
				yield return e.Current;
		}
	}

#if !NO_INDEX
	/// <summary>
	///     Returns a sequence with the specified range of elements moved to a new position.
	/// </summary>
	/// <typeparam name="T">
	///     The type of the elements in the source sequence.
	/// </typeparam>
	/// <param name="source">
	///     The source sequence.
	/// </param>
	/// <param name="range">
	///     The range of elements to move, including its start and excluding its end.
	/// </param>
	/// <param name="to">
	///     A from-start index is the position of the moved range in the result. A from-end index identifies a position
	///     in the original sequence, and the range is inserted before that position. Use <c>^0</c> to append the range.
	/// </param>
	/// <returns>
	///     The source elements with the selected range moved to its destination.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="source"/> is <see langword="null"/>.
	/// </exception>
	/// <remarks>
	///     Range boundaries are limited to the sequence bounds. An empty range or a from-end destination within the
	///     range leaves the sequence in its original order. This operator uses deferred execution and may buffer
	///     elements to resolve indexes measured from the end.
	/// </remarks>
	public static IEnumerable<T> Move<T>(this IEnumerable<T> source, Range range, Index to)
	{
		ArgumentNullException.ThrowIfNull(source);

		var (start, end) = (range.Start, range.End);
		if (start.Equals(to) || start.Equals(System.Index.End) || end.Equals(System.Index.Start))
			return source;

		if (start.IsFromEnd == end.IsFromEnd
			&& (start.IsFromEnd ? start.Value <= end.Value : start.Value >= end.Value))
		{
			return source;
		}

		if (!start.IsFromEnd && !end.IsFromEnd && !to.IsFromEnd)
			return source.Move(start.Value, end.Value - start.Value, to.Value);

		return MoveFromEnd(source, range, to);
	}

	private static IEnumerable<T> MoveFromEnd<T>(IEnumerable<T> source, Range range, Index to)
	{
		if (source is ICollection<T> or System.Collections.ICollection)
			return MoveWithCount(source, range, to);

		// LINQ iterators can also supply a count. Check for it inside the selected iterator.
		return (range.Start.IsFromEnd, range.End.IsFromEnd, to.IsFromEnd) switch
		{
			(false, false, true) => MoveFixedRangeToEnd(source, range, to),
			(false, true, false) when to.Value < range.Start.Value => MoveRangeEarlier(source, range, to),
			(false, true, false) when range.End.Value == 0 => source,
			_ => MoveWithBufferedSuffix(source, range, to),
		};
	}

	private static IEnumerable<T> MoveWithCount<T>(IEnumerable<T> source, Range range, Index to)
	{
		var count = source.GetCollectionCount();
		foreach (var item in MoveWithKnownCount(source, range, to, count, prefixLength: 0))
			yield return item;
	}

	private static IEnumerable<T> MoveWithKnownCount<T>(IEnumerable<T> source, Range range, Index to, int count, long prefixLength)
	{
		var start = Resolve(range.Start);
		var end = Resolve(range.End);
		if (end <= start)
			return source;

		var destination = Resolve(to);
		if (to.IsFromEnd && destination > start)
			destination = Math.Max(start, destination - (end - start));

		return source.Move(start, end - start, destination);

		int Resolve(Index index) => index.IsFromEnd
			? Math.Max(0, count - index.Value)
			: (int)Math.Clamp(index.Value - prefixLength, 0, count);
	}

	private static IEnumerable<T> MoveFixedRangeToEnd<T>(IEnumerable<T> source, Range range, Index to)
	{
		if (source.TryGetCollectionCount() is int count)
		{
			foreach (var item in MoveWithKnownCount(source, range, to, count, prefixLength: 0))
				yield return item;

			yield break;
		}

		var tail = new Queue<T>();
		var moved = new List<T>();
		var index = 0;
		foreach (var item in source)
		{
			tail.Enqueue(item);
			if (tail.Count <= to.Value)
				continue;

			// The dequeued item is before the destination for every possible remaining source length.
			var next = tail.Dequeue();
			if (index >= range.Start.Value && index < range.End.Value)
				moved.Add(next);
			else
				yield return next;

			if (index < range.End.Value)
				index++;
		}

		foreach (var item in moved)
			yield return item;

		// If the source ended early, some or all of the range may still be in the tail.
		foreach (var item in MoveWithKnownCount(tail, range, System.Index.Start, tail.Count, index))
			yield return item;
	}

	private static IEnumerable<T> MoveRangeEarlier<T>(IEnumerable<T> source, Range range, Index to)
	{
		if (source.TryGetCollectionCount() is int count)
		{
			foreach (var item in MoveWithKnownCount(source, range, to, count, prefixLength: 0))
				yield return item;

			yield break;
		}

		var between = new List<T>();
		var tail = new Queue<T>();
		var index = 0;
		foreach (var item in source)
		{
			if (index < range.Start.Value)
			{
				if (index < to.Value)
					yield return item;
				else
					between.Add(item);

				index++;
				continue;
			}

			tail.Enqueue(item);
			if (tail.Count > range.End.Value)
				yield return tail.Dequeue();
		}

		foreach (var item in between)
			yield return item;

		foreach (var item in tail)
			yield return item;
	}

	private static IEnumerable<T> MoveWithBufferedSuffix<T>(IEnumerable<T> source, Range range, Index to)
	{
		if (source.TryGetCollectionCount() is int count)
		{
			foreach (var item in MoveWithKnownCount(source, range, to, count, prefixLength: 0))
				yield return item;

			yield break;
		}

		var (start, end) = (range.Start, range.End);
		var prefixLimit = Math.Min(start.IsFromEnd ? long.MaxValue : start.Value, to.IsFromEnd ? long.MaxValue : to.Value);
		var lookahead = Math.Max(start.IsFromEnd ? start.Value : 0, to.IsFromEnd ? to.Value : 0);
		var noMoveLength = (start.IsFromEnd, end.IsFromEnd, to.IsFromEnd) switch
		{
			(true, false, _) => (long)start.Value + end.Value,
			(false, true, true) when to.Value >= end.Value => (long)start.Value + to.Value,
			_ => long.MaxValue,
		};

		var buffer = new Queue<T>();
		var prefixLength = 0L;
		using var enumerator = source.GetEnumerator();
		while (enumerator.MoveNext())
		{
			buffer.Enqueue(enumerator.Current);
			if (prefixLength + buffer.Count >= noMoveLength)
			{
				// A longer source now leaves the range empty or puts the destination inside it.
				foreach (var item in buffer)
					yield return item;

				while (enumerator.MoveNext())
					yield return enumerator.Current;

				yield break;
			}

			// Items known to precede both the range and the destination can be yielded immediately.
			if (prefixLength < prefixLimit && buffer.Count > lookahead)
			{
				prefixLength++;
				yield return buffer.Dequeue();
			}
		}

		foreach (var item in MoveWithKnownCount(buffer, range, to, buffer.Count, prefixLength))
			yield return item;
	}
#endif
}
