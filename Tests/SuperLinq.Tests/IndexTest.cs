namespace SuperLinq.Tests;

[Obsolete("References `Index` which is obsolete in net9+")]
public sealed class IndexTest
{
	[Fact]
	public void IndexIsLazy()
	{
		_ = SuperEnumerable.Index(new BreakingSequence<object>());
		_ = new BreakingSequence<object>().Index(0);
	}

	private const string One = "one";
	private const string Two = "two";
	private const string Three = "three";

	public static IEnumerable<object[]> GetSequences() =>
		Seq(One, Two, Three)
			.GetAllSequences()
			.Select(x => new object[] { x });

	[Theory]
	[MemberData(nameof(GetSequences))]
	public void IndexSequence(IDisposableEnumerable<string> seq)
	{
		using (seq)
		{
			var result = SuperEnumerable.Index(seq);
			result.AssertSequenceEqual(
				(0, One),
				(1, Two),
				(2, Three));
		}
	}

	[Theory]
	[MemberData(nameof(GetSequences))]
	public void IndexSequenceStartIndex(IDisposableEnumerable<string> seq)
	{
		using (seq)
		{
			var result = seq.Index(10);
			result.AssertSequenceEqual(
				(10, One),
				(11, Two),
				(12, Three));
		}
	}

	[Fact]
	public void IndexCollectionBehavior()
	{
		using var seq = Enumerable.Range(0, 10_000).AsBreakingCollection();

		var result = seq.Index(10_000);
		result.AssertCollectionErrorChecking(10_000);
	}

	[Fact]
	public void IndexListBehavior()
	{
		using var seq = Enumerable.Range(0, 10_000).AsBreakingList();

		var result = seq.Index(10_000);
		result.AssertCollectionErrorChecking(10_000);
		result.AssertListElementChecking(10_000);

		Assert.Equal((10_200, 200), result.ElementAt(200));
		Assert.Equal((11_200, 1_200), result.ElementAt(1_200));
#if !NO_INDEX
		Assert.Equal((18_800, 8_800), result.ElementAt(^1_200));
#endif
	}

	[Fact]
	public void IndexEnumeratorsAdvanceIndependently()
	{
		AssertIndependent(SuperEnumerable.From(() => One, () => Two));
		AssertIndependent(new LinkedList<string>([One, Two]));
		string[] list = [One, Two];
		AssertIndependent(list);

		static void AssertIndependent(IEnumerable<string> source)
		{
			var result = source.Index(10);
			using var first = result.GetEnumerator();
			Assert.True(first.MoveNext());
			Assert.True(first.MoveNext());

			using var second = result.GetEnumerator();
			Assert.True(second.MoveNext());
			Assert.Equal((11, Two), first.Current);
			Assert.Equal((10, One), second.Current);
			Assert.False(first.MoveNext());
			Assert.True(second.MoveNext());
			Assert.Equal((11, Two), second.Current);
		}
	}

	[Fact]
	public void IndexDisposesTheSourceWhenEnumerationStopsEarly()
	{
		using var source = new[] { One, Two }.AsTestingCollection();
		var result = source.Index(10);
		using (var enumerator = result.GetEnumerator())
		{
			Assert.Equal(0, source.MoveNextCallCount);
			Assert.True(enumerator.MoveNext());
		}

		Assert.True(source.IsDisposed);
	}

	[Fact]
	public void IndexDisposesTheSourceWhenEnumerationThrows()
	{
		using var source = SeqExceptionAt(2).AsTestingSequence();
		using var enumerator = source.Index(10).GetEnumerator();

		Assert.True(enumerator.MoveNext());
		_ = Assert.Throws<TestException>(() => enumerator.MoveNext());
		Assert.True(source.IsDisposed);
		Assert.False(enumerator.MoveNext());
	}
}
