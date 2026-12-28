namespace SuperLinq;

public static partial class SuperEnumerable
{
	/// <summary>
	///     Returns the first element of a value-type sequence, or <see langword="null"/> if it is empty.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <returns>The first element of <paramref name="source"/>, or <see langword="null"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
	public static TSource? FirstOrNull<TSource>(this IEnumerable<TSource> source)
		where TSource : struct
	{
		return ElementAtOrNull(source, 0);
	}

	/// <summary>
	///     Returns the first element of a value-type sequence that matches a predicate, or <see langword="null"/>.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <param name="predicate">A function that determines whether an element matches.</param>
	/// <returns>The first matching element, or <see langword="null"/> if there are no matches.</returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="source"/> or <paramref name="predicate"/> is <see langword="null"/>.
	/// </exception>
	public static TSource? FirstOrNull<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(predicate);

		foreach (var item in source)
		{
			if (predicate(item))
				return item;
		}

		return null;
	}

	/// <summary>
	///     Returns the last element of a value-type sequence, or <see langword="null"/> if it is empty.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <returns>The last element of <paramref name="source"/>, or <see langword="null"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
	public static TSource? LastOrNull<TSource>(this IEnumerable<TSource> source)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);

		if (source is IList<TSource> list)
		{
			var count = list.Count;
			return count == 0 ? null : list[count - 1];
		}

		TSource? result = null;
		foreach (var item in source)
			result = item;

		return result;
	}

	/// <summary>
	///     Returns the last element of a value-type sequence that matches a predicate, or <see langword="null"/>.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <param name="predicate">A function that determines whether an element matches.</param>
	/// <returns>The last matching element, or <see langword="null"/> if there are no matches.</returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="source"/> or <paramref name="predicate"/> is <see langword="null"/>.
	/// </exception>
	public static TSource? LastOrNull<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(predicate);

		if (source is IList<TSource> list)
		{
			for (var i = list.Count - 1; i >= 0; i--)
			{
				var item = list[i];
				if (predicate(item))
					return item;
			}

			return null;
		}

		TSource? result = null;
		foreach (var item in source)
		{
			if (predicate(item))
				result = item;
		}

		return result;
	}

	/// <summary>
	///     Returns the only element of a value-type sequence, or <see langword="null"/> if it is empty.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <returns>The single element of <paramref name="source"/>, or <see langword="null"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="source"/> has more than one element.</exception>
	public static TSource? SingleOrNull<TSource>(this IEnumerable<TSource> source)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);

		if (source is IList<TSource> list)
		{
			return list.Count switch
			{
				0 => null,
				1 => list[0],
				_ => ThrowHelper.ThrowInvalidOperationException<TSource?>("Sequence contains more than one element."),
			};
		}

		using var enumerator = source.GetEnumerator();
		if (!enumerator.MoveNext())
			return null;

		var first = enumerator.Current;
		if (enumerator.MoveNext())
			ThrowHelper.ThrowInvalidOperationException("Sequence contains more than one element.");

		return first;
	}

	/// <summary>
	///     Returns the only element of a value-type sequence that matches a predicate, or <see langword="null"/>.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <param name="predicate">A function that determines whether an element matches.</param>
	/// <returns>The single matching element, or <see langword="null"/> if there are no matches.</returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="source"/> or <paramref name="predicate"/> is <see langword="null"/>.
	/// </exception>
	/// <exception cref="InvalidOperationException">More than one element matches <paramref name="predicate"/>.</exception>
	public static TSource? SingleOrNull<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(predicate);

		TSource? result = null;
		foreach (var item in source)
		{
			if (!predicate(item))
				continue;

			if (result.HasValue)
				ThrowHelper.ThrowInvalidOperationException("Sequence contains more than one matching element.");

			result = item;
		}

		return result;
	}

	/// <summary>
	///     Returns the element of a value-type sequence at an index, or <see langword="null"/> if it is out of range.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <param name="index">The zero-based index of the element to retrieve.</param>
	/// <returns>The element at <paramref name="index"/>, or <see langword="null"/> if the index is out of range.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
	public static TSource? ElementAtOrNull<TSource>(this IEnumerable<TSource> source, int index)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);

		if (index < 0)
			return null;

		if (source is IList<TSource> list)
			return index < list.Count ? list[index] : null;

		using var enumerator = source.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if (index-- == 0)
				return enumerator.Current;
		}

		return null;
	}

#if !NO_INDEX
	/// <summary>
	///     Returns the element of a value-type sequence at an index, or <see langword="null"/> if it is out of range.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="source"/>.</typeparam>
	/// <param name="source">The sequence to retrieve an element from.</param>
	/// <param name="index">The index of the element to retrieve, from the start or the end of the sequence.</param>
	/// <returns>The element at <paramref name="index"/>, or <see langword="null"/> if the index is out of range.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
	public static TSource? ElementAtOrNull<TSource>(this IEnumerable<TSource> source, Index index)
		where TSource : struct
	{
		ArgumentNullException.ThrowIfNull(source);

		if (!index.IsFromEnd)
			return ElementAtOrNull(source, index.Value);

		if (index.Value == 0)
			return null;

		if (source.TryGetCollectionCount() is int count)
			return ElementAtOrNull(source, index.GetOffset(count));

		return TryGetElementFromEnd(source, index.Value, out var item) ? item : null;
	}
#endif
}
