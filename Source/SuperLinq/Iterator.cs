// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Linq/src/System/Linq/Iterator.cs.

using System.Collections;

namespace SuperLinq;

public static partial class SuperEnumerable
{
	/// <summary>
	///     A base class for enumerable operations that also serve as their own enumerators.
	/// </summary>
	/// <remarks>
	///     The operation's inputs stay immutable. Each enumeration has its own mutable state.
	/// </remarks>
	private abstract class Iterator<T> : IEnumerable<T>, IEnumerator<T>
	{
		private readonly int _threadId = Environment.CurrentManagedThreadId;

		private protected int _state;
		private protected T _current = default!;

		public T Current => _current;

		object? IEnumerator.Current => Current;

		private protected abstract Iterator<T> Clone();

		public abstract bool MoveNext();

		public virtual void Dispose()
		{
			_current = default!;
			_state = -1;
		}

		public IEnumerator<T> GetEnumerator()
		{
			// Only the first enumeration on the creating thread can reuse this instance.
			var enumerator = _state == 0 && _threadId == Environment.CurrentManagedThreadId
				? this
				: Clone();
			enumerator._state = 1;
			return enumerator;
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		void IEnumerator.Reset() => ThrowHelper.ThrowNotSupportedException();
	}
}

// The MIT License
// Copyright (c) .NET Foundation and Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
