namespace SuperLinq;

public static partial class SuperEnumerable
{
	/// <summary>
	///     Projects all subsets of a sequence in order of increasing size, starting with the empty subset.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="sequence"/>.</typeparam>
	/// <typeparam name="TResult">The type of the projected results.</typeparam>
	/// <param name="sequence">The sequence from which to produce subsets.</param>
	/// <param name="resultSelector">A function to apply to each subset.</param>
	/// <returns>The results of applying <paramref name="resultSelector"/> to each subset.</returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="sequence"/> or <paramref name="resultSelector"/> is <see langword="null"/>.
	/// </exception>
	/// <remarks>
	///     Each enumeration reads the source once on the first request and reuses one buffer for all subset sizes.
	///     The span is valid only during the call to <paramref name="resultSelector"/>.
	/// </remarks>
	public static IEnumerable<TResult> Subsets<TSource, TResult>(
		this IEnumerable<TSource> sequence,
		ReadOnlySpanFunc<TSource, TResult> resultSelector)
	{
		ArgumentNullException.ThrowIfNull(sequence);
		ArgumentNullException.ThrowIfNull(resultSelector);

		return SubsetsImpl(sequence, null, resultSelector);
	}

	/// <summary>
	///     Projects all subsets of a given size in lexicographic order of their source positions.
	/// </summary>
	/// <typeparam name="TSource">The type of the elements of <paramref name="sequence"/>.</typeparam>
	/// <typeparam name="TResult">The type of the projected results.</typeparam>
	/// <param name="sequence">The sequence from which to produce subsets.</param>
	/// <param name="subsetSize">The number of elements in each subset.</param>
	/// <param name="resultSelector">A function to apply to each subset.</param>
	/// <returns>The results of applying <paramref name="resultSelector"/> to each subset.</returns>
	/// <exception cref="ArgumentNullException">
	///     <paramref name="sequence"/> or <paramref name="resultSelector"/> is <see langword="null"/>.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException">
	///     <paramref name="subsetSize"/> is negative or exceeds the number of elements in the sequence.
	/// </exception>
	/// <remarks>
	///     Each enumeration reads the source once on the first request and reuses one buffer for all subsets.
	///     The span is valid only during the call to <paramref name="resultSelector"/>.
	///     A size of zero projects the empty subset once without enumerating the source.
	/// </remarks>
	public static IEnumerable<TResult> Subsets<TSource, TResult>(
		this IEnumerable<TSource> sequence,
		int subsetSize,
		ReadOnlySpanFunc<TSource, TResult> resultSelector)
	{
		ArgumentNullException.ThrowIfNull(sequence);
		ArgumentNullException.ThrowIfNull(resultSelector);
		ValidateSubsetSize(sequence, subsetSize);

		return SubsetsImpl(sequence, subsetSize, resultSelector);
	}

	private static IEnumerable<TResult> SubsetsImpl<TSource, TResult>(
		IEnumerable<TSource> sequence,
		int? subsetSize,
		ReadOnlySpanFunc<TSource, TResult> resultSelector)
	{
		if (subsetSize == 0)
		{
			yield return resultSelector([]);
			yield break;
		}

		var set = sequence.ToList();
		if (subsetSize is null)
			yield return resultSelector([]);

		var maxSize = subsetSize ?? set.Count;
		ArgumentOutOfRangeException.ThrowIfGreaterThan(maxSize, set.Count, nameof(subsetSize));

		var buffer = new TSource[maxSize];
		for (var size = subsetSize ?? 1; size <= maxSize; size++)
		{
			foreach (var subset in GenerateSubsets(set, size, buffer))
				yield return resultSelector(new ReadOnlySpan<TSource>(subset, 0, size));
		}
	}
}
