namespace SuperLinq;

public partial class SuperEnumerable
{
	/// <summary>
	///		Returns a single-element sequence containing the item provided.
	/// </summary>
	/// <typeparam name="T">
	///		The type of the item.
	/// </typeparam>
	/// <param name="item">
	///		The item to return in a sequence.
	/// </param>
	/// <returns>
	///		A sequence containing only <paramref name="item"/>.
	/// </returns>
	public static IEnumerable<T> Return<T>(T item) =>
		new SingleElementList<T>(item);

	private sealed class SingleElementList<T>(
		T item
	) : Iterator<T>, IList<T>, IReadOnlyList<T>
	{
		private bool _returned;

		public int Count => 1;
		public bool IsReadOnly => true;

		public T this[int index]
		{
			get => index == 0 ? item : ThrowHelper.ThrowArgumentOutOfRangeException<T>(nameof(index));
			set => throw ReadOnlyException();
		}

		private protected override Iterator<T> Clone() => new SingleElementList<T>(item);

		private protected override bool MoveNextCore()
		{
			if (_returned)
				return false;

			_returned = true;
			_current = item;
			return true;
		}

		public int IndexOf(T item) => Contains(item) ? 0 : -1;
		public bool Contains(T item1) => EqualityComparer<T>.Default.Equals(item, item1);

		public void CopyTo(T[] array, int arrayIndex) => array[arrayIndex] = item;

		// Following methods are unsupported as this is a read-only list.

		public void Add(T item) => throw ReadOnlyException();
		public void Clear() => throw ReadOnlyException();
		public bool Remove(T item) => throw ReadOnlyException();
		public void Insert(int index, T item) => throw ReadOnlyException();
		public void RemoveAt(int index) => throw ReadOnlyException();

		private static NotSupportedException ReadOnlyException() =>
			new("Single element list is immutable.");
	}
}
