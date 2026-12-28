namespace SuperLinq.Tests;

public sealed class MoveTest
{
	[Fact]
	public void MoveWithNegativeFromIndex()
	{
		_ = Assert.Throws<ArgumentOutOfRangeException>(() =>
			new[] { 1 }.Move(-1, 0, 0));
	}

	[Fact]
	public void MoveWithNegativeCount()
	{
		_ = Assert.Throws<ArgumentOutOfRangeException>(() =>
			new[] { 1 }.Move(0, -1, 0));
	}

	[Fact]
	public void MoveWithNegativeToIndex()
	{
		_ = Assert.Throws<ArgumentOutOfRangeException>(() =>
			new[] { 1 }.Move(0, 0, -1));
	}

	[Fact]
	public void MoveIsLazy()
	{
		_ = new BreakingSequence<int>().Move(0, 0, 0);
	}

	[Theory, MemberData(nameof(MoveSource))]
	public void Move(int length, int fromIndex, int count, int toIndex)
	{
		var source = Enumerable.Range(0, length);

		using var test = source.AsTestingSequence();

		var result = test.Move(fromIndex, count, toIndex);

		var slice = source.Skip(fromIndex).Take(count);
		var exclude = source.Take(fromIndex).Concat(source.Skip(fromIndex + count));
		var expectations = exclude.Take(toIndex).Concat(slice).Concat(exclude.Skip(toIndex));
		result.AssertSequenceEqual(expectations);
	}

	public static IEnumerable<object[]> MoveSource()
	{
		const int Length = 10;
		return
			from index in Enumerable.Range(0, Length)
			from count in Enumerable.Range(0, Length + 1)
			from tcd in new object[][]
			{
				[Length, index, count, Math.Max(0, index - 1),],
				[Length, index, count, index + 1,],
			}
			select tcd;
	}

	[Theory, MemberData(nameof(MoveWithSequenceShorterThanToIndexSource))]
	public void MoveWithSequenceShorterThanToIndex(int length, int fromIndex, int count, int toIndex)
	{
		var source = Enumerable.Range(0, length);

		using var test = source.AsTestingSequence();

		var result = test.Move(fromIndex, count, toIndex);

		var expectations = source.Take(fromIndex)
			.Concat(source.Skip(fromIndex + count))
			.Concat(source.Skip(fromIndex).Take(count));
		Assert.Equal(expectations, result);
	}

	public static IEnumerable<object[]> MoveWithSequenceShorterThanToIndexSource() =>
		Enumerable.Range(10, 10 + 5)
				  .Select(toIndex => new object[] { 10, 5, 2, toIndex });

	[Fact]
	public void MoveIsRepeatable()
	{
		using var source = Enumerable.Range(0, 10).AsTestingSequence(maxEnumerations: 2);

		var result = source.Move(0, 5, 10);
		var array1 = result.ToArray();
		var array2 = result.ToArray();
		Assert.Equal(array1, array2);
	}

	[Fact]
	public void MoveWithFromIndexEqualsToIndex()
	{
		using var source = Enumerable.Range(0, 10).AsTestingSequence();

		var result = source.Move(5, 999, 5);
		result.AssertSequenceEqual(Enumerable.Range(0, 10));
	}

	[Fact]
	public void MoveWithCountEqualsZero()
	{
		using var source = Enumerable.Range(0, 10).AsTestingSequence();

		var result = source.Move(5, 0, 999);
		result.AssertSequenceEqual(Enumerable.Range(0, 10));
	}

#if !NO_INDEX
	[Fact]
	public void MoveRangeIsLazy()
	{
		_ = new BreakingSequence<int>().Move(^5..^2, ^1);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(5)]
	[InlineData(10)]
	public void MoveRangeMatchesRemoveAndInsert(int length)
	{
		var source = Enumerable.Range(0, length).ToArray();
		var indexes = Enumerable.Range(0, length + 2)
			.Append(int.MaxValue)
			.SelectMany(i => new[] { new Index(i), new Index(i, fromEnd: true) })
			.ToArray();

		foreach (var start in indexes)
		{
			foreach (var end in indexes)
			{
				foreach (var destination in indexes)
				{
					var from = Math.Clamp(start.GetOffset(length), 0, length);
					var until = Math.Clamp(end.GetOffset(length), from, length);
					var count = until - from;
					var to = Math.Clamp(destination.GetOffset(length), 0, length);
					if (destination.IsFromEnd && to > from)
						to -= Math.Min(to - from, count);

					var expected = source.ToList();
					expected.RemoveRange(from, count);
					expected.InsertRange(Math.Min(to, expected.Count), source.Skip(from).Take(count));

					using var sequence = source.AsTestingSequence();
					var range = new Range(start, end);
					Assert.Equal(expected, source.Move(range, destination));
					Assert.Equal(expected, sequence.Move(range, destination));
				}
			}
		}
	}

	[Fact]
	public void MoveRangeUsesTheCurrentCollectionCount()
	{
		var source = new List<int> { 1, 2, 3 };
		var result = source.Move(^2..^1, 0);
		result.AssertSequenceEqual(2, 1, 3);

		using (var enumerator = result.GetEnumerator())
		{
			source.Add(4);
			Assert.True(enumerator.MoveNext());
			Assert.Equal(3, enumerator.Current);
		}

		result.AssertSequenceEqual(3, 1, 2, 4);
	}

	[Fact]
	public void MoveFixedRangeToFromEndDestinationStreamsBeforeSourceEnds()
	{
		using var source = Enumerable.Range(0, 10).AsTestingSequence();
		var result = source.Move(3..4, ^3);

		result.Take(4).AssertSequenceEqual(0, 1, 2, 4);
		Assert.Equal(8, source.MoveNextCallCount);
		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void MoveFixedRangeInsertsBeforeTheOriginalFromEndDestination()
	{
		var source = Enumerable.Range(0, 10).ToArray();
		using var sequence = source.AsTestingSequence();

		source.Move(3..4, ^3).AssertSequenceEqual(0, 1, 2, 4, 5, 6, 3, 7, 8, 9);
		sequence.Move(3..4, ^3).AssertSequenceEqual(0, 1, 2, 4, 5, 6, 3, 7, 8, 9);
	}

	[Fact]
	public void MoveWithAllFromEndIndexesStreamsTheUnaffectedPrefix()
	{
		using var source = Enumerable.Range(0, 10).AsTestingSequence();
		var result = source.Move(^5..^2, ^1);

		result.Take(3).AssertSequenceEqual(0, 1, 2);
		Assert.Equal(8, source.MoveNextCallCount);
	}
#endif
}
