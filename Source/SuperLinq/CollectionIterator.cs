using System.Diagnostics.CodeAnalysis;

namespace SuperLinq;

public partial class SuperEnumerable
{
	[ExcludeFromCodeCoverage]
	private abstract class CollectionIterator<T> : Iterator<T>, ICollection<T>, IReadOnlyCollection<T>
	{
		private IEnumerator<T>? _enumerator;

		public bool IsReadOnly => true;

		public void Add(T item) =>
			ThrowHelper.ThrowNotSupportedException();

		public bool Remove(T item) =>
			ThrowHelper.ThrowNotSupportedException<bool>();

		public void Clear() =>
			ThrowHelper.ThrowNotSupportedException();

		protected abstract IEnumerable<T> GetEnumerable();

		public abstract int Count { get; }

		private protected override Iterator<T> Clone()
		{
			// The derived collection holds the query inputs. Its enumerator is created for each pass.
			var clone = (CollectionIterator<T>)MemberwiseClone();
			clone._enumerator = null;
			return clone;
		}

		private protected override bool MoveNextCore()
		{
			_enumerator ??= GetEnumerable().GetEnumerator();
			if (!_enumerator.MoveNext())
				return false;

			_current = _enumerator.Current;
			return true;
		}

		private protected override void DisposeCore()
		{
			var enumerator = _enumerator;
			_enumerator = null;
			enumerator?.Dispose();
		}

		public virtual bool Contains(T item) =>
			GetEnumerable().Contains(item);

		public virtual void CopyTo(T[] array, int arrayIndex)
		{
			ArgumentNullException.ThrowIfNull(array);
			ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
			ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);

			_ = SuperEnumerable.CopyTo(GetEnumerable(), array, arrayIndex);
		}
	}
}
