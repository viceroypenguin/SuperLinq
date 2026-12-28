namespace SuperLinq.Tests;

public sealed class OrNullTest
{
	[Fact]
	public void EmptySequenceReturnsNull()
	{
		var empty = Array.Empty<int>();
		Assert.Null(empty.FirstOrNull());
		Assert.Null(empty.LastOrNull());
		Assert.Null(empty.SingleOrNull());
		Assert.Null(empty.ElementAtOrNull(0));
	}

	[Fact]
	public void DefaultValueIsAnElement()
	{
		var zero = new[] { 0 };
		Assert.Equal(0, zero.FirstOrNull());
		Assert.Equal(0, zero.LastOrNull());
		Assert.Equal(0, zero.SingleOrNull());
		Assert.Equal(0, zero.ElementAtOrNull(0));
		Assert.Null(zero.ElementAtOrNull(1));
	}

	[Fact]
	public void PredicatesFindFirstLastAndSingleMatches()
	{
		var source = new[] { 1, 0, 2, 3 };
		Assert.Equal(0, source.FirstOrNull(x => x % 2 == 0));
		Assert.Equal(2, source.LastOrNull(x => x % 2 == 0));
		Assert.Equal(0, source.SingleOrNull(x => x == 0));
		Assert.Null(source.FirstOrNull(x => x < 0));
		Assert.Null(source.LastOrNull(x => x < 0));
		Assert.Null(source.SingleOrNull(x => x < 0));
	}

	[Fact]
	public void SingleOrNullThrowsWhenMultipleElementsMatch()
	{
		var list = new[] { 0, 1, 0 };
		_ = Assert.Throws<InvalidOperationException>(() => list.SingleOrNull());
		_ = Assert.Throws<InvalidOperationException>(() => list.SingleOrNull(x => x == 0));

		using var source = TestingSequence.Of(0, 1, 2);
		_ = Assert.Throws<InvalidOperationException>(() => source.SingleOrNull());
		Assert.Equal(2, source.MoveNextCallCount);
		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void FirstOrNullStopsAtTheFirstMatch()
	{
		using var source = TestingSequence.Of(1, 0, 2);
		Assert.Equal(0, source.FirstOrNull(x => x % 2 == 0));
		Assert.Equal(2, source.MoveNextCallCount);
		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void LastOrNullTracksTheLastMatchInAStreamingSource()
	{
		using var source = TestingSequence.Of(1, 2, 0, 3);
		Assert.Equal(0, source.LastOrNull(x => x % 2 == 0));
		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void ElementAtOrNullStopsAtTheRequestedIndex()
	{
		using var source = TestingSequence.Of(1, 0, 2);
		Assert.Equal(0, source.ElementAtOrNull(1));
		Assert.Equal(2, source.MoveNextCallCount);
		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void OutOfRangeIndexesCanReturnNullWithoutEnumeration()
	{
		var source = new BreakingSequence<int>();
		Assert.Null(source.ElementAtOrNull(-1));
#if !NO_INDEX
		Assert.Null(source.ElementAtOrNull(^0));
#endif
	}

#if !NO_INDEX
	[Fact]
	public void ElementAtOrNullSupportsFromEndIndexes()
	{
		using var list = new[] { 1, 0, 2 }.AsBreakingList();
		Assert.Equal(0, list.ElementAtOrNull(^2));
		Assert.Null(list.ElementAtOrNull(^4));
		Assert.Equal(0, list.ElementAtOrNull(new Index(1)));

		using var source = TestingSequence.Of(1, 0, 2);
		Assert.Equal(0, source.ElementAtOrNull(^2));
		Assert.True(source.IsDisposed);
	}
#endif
}
