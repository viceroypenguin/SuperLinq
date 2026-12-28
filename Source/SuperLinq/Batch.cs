namespace SuperLinq;

public static partial class SuperEnumerable
{
	/// <summary>
	///	    Split the elements of a sequence into chunks of size at most <paramref name="size"/>.
	/// </summary>
	/// <typeparam name="TSource">
	///	    The type of the elements of <paramref name="source"/>.
	///	</typeparam>
	/// <param name="source">
	///	    An <see cref="IEnumerable{T}"/> whose elements to chunk.
	///	</param>
	/// <param name="size">
	///	    The maximum size of each chunk.
	///	</param>
	/// <returns>
	///	    An <see cref="IEnumerable{T}"/> that contains the elements the input sequence split into chunks of size
	///     size.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///	    <paramref name="source"/> is <see langword="null"/>.
	///	</exception>
	/// <exception cref="ArgumentOutOfRangeException">
	///	    <paramref name="size"/> is below <c>1</c>.
	/// </exception>
	/// <remarks>
	/// <para>
	///	    A chunk can contain fewer elements than <paramref name="size"/>, specifically the final buffer of <paramref
	///     name="source"/>.
	/// </para>
	/// <para>
	///	    A separate array is allocated for each returned chunk. Other overloads of <c>Batch</c> are available which
	///	    do not require additional array allocations for each chunk.
	///	</para>
	/// <para>
	///	    Returned subsequences are buffered, but the overall operation is streamed.<br/>
	/// </para>
	/// </remarks>
	public static IEnumerable<IList<TSource>> Batch<TSource>(this IEnumerable<TSource> source, int size)
	{
		// yes this operator duplicates on net6+; but no name overlap, so leave alone
		ArgumentNullException.ThrowIfNull(source);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

		if (source is IList<TSource> list)
			return new BatchIterator<TSource>(list, size);

		return Core(source, size);

		static IEnumerable<IList<TSource>> Core(IEnumerable<TSource> source, int size)
		{
			TSource[]? array = null;

			if (source is ICollection<TSource> coll)
			{
				if (coll.Count == 0)
					yield break;

				if (coll.Count <= size)
				{
					array = new TSource[coll.Count];
					coll.CopyTo(array, 0);
					yield return array;
					yield break;
				}
			}

			var n = 0;
			foreach (var item in source)
			{
				(array ??= new TSource[size])[n++] = item;
				if (n != size)
					continue;

				yield return array;
				array = null;
				n = 0;
			}

			if (n != 0)
			{
				Array.Resize(ref array, n);
				yield return array;
			}
		}
	}

	private sealed class BatchIterator<T>(
		IList<T> source,
		int size
	) : IndexedListIterator<IList<T>>
	{
		public override int Count
		{
			get
			{
				var sourceCount = source.Count;
				return sourceCount == 0 ? 0 : ((sourceCount - 1) / size) + 1;
			}
		}

		protected override IList<T> ElementAtCore(int index, int count)
		{
			var start = index * size;
			var length = index == count - 1 ? Math.Min(size, source.Count - start) : size;
			var batch = new T[length];
			for (var i = 0; i < length; i++)
				batch[i] = source[start + i];

			return batch;
		}
	}
}
