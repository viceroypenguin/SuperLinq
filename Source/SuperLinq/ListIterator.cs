using System.Diagnostics.CodeAnalysis;

namespace SuperLinq;

public partial class SuperEnumerable
{
	[ExcludeFromCodeCoverage]
	private abstract class ListIterator<T> : CollectionIterator<T>, IList<T>, IReadOnlyList<T>
	{
		public void Insert(int index, T item) =>
			ThrowHelper.ThrowNotSupportedException();

		public void RemoveAt(int index) =>
			ThrowHelper.ThrowNotSupportedException();

		public T this[int index]
		{
			get => ElementAt(index);
			set => ThrowHelper.ThrowNotSupportedException();
		}

		protected abstract T ElementAt(int index);

		public virtual int IndexOf(T item)
		{
			var index = 0;
			foreach (var candidate in this)
			{
				if (EqualityComparer<T>.Default.Equals(item, candidate))
					return index;
				index++;
			}

			return -1;
		}
	}

	// List operators with an independent projection for each index can enumerate directly.
	private abstract class IndexedListIterator<T> : ListIterator<T>
	{
		private int _nextIndex;
		private int _count;

		private protected override Iterator<T> Clone()
		{
			var clone = (IndexedListIterator<T>)base.Clone();
			clone._nextIndex = 0;
			clone._count = 0;
			return clone;
		}

		private protected sealed override bool MoveNextCore()
		{
			if (_nextIndex == 0)
				_count = Count;

			if (_nextIndex >= _count)
				return false;

			_current = ElementAtCore(_nextIndex++, _count);
			return true;
		}

		protected sealed override IEnumerable<T> GetEnumerable()
		{
			var count = Count;
			for (var index = 0; index < count; index++)
				yield return ElementAtCore(index, count);
		}

		protected sealed override T ElementAt(int index)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(index);
			var count = Count;
			ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);

			return ElementAtCore(index, count);
		}

		protected abstract T ElementAtCore(int index, int count);
	}
}
