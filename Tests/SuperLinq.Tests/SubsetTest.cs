namespace SuperLinq.Tests;

/// <summary>
/// Tests of the Subset() family of extension methods.
/// </summary>
public sealed class SubsetTest
{
	/// <summary>
	/// Verify that Subsets() behaves in a lazy manner.
	/// </summary>
	[Fact]
	public void TestSubsetsIsLazy()
	{
		_ = new BreakingSequence<int>().Subsets();
		_ = new BreakingSequence<int>().Subsets(5);
	}

	/// <summary>
	/// Verify that negative subset sizes result in an exception.
	/// </summary>
	[Fact]
	public void TestNegativeSubsetSize()
	{
		_ = Assert.Throws<ArgumentOutOfRangeException>(() =>
			new BreakingSequence<int>().Subsets(-5));
	}

	public static IEnumerable<object?[]> GetSubsetSequences() =>
		Enumerable.Range(1, 10)
			.GetCollectionSequences()
			.Select(x => new object?[] { x });

	/// <summary>
	/// Verify that requesting subsets larger than the original sequence length result in an exception.
	/// </summary>
	[Theory]
	[MemberData(nameof(GetSubsetSequences))]
	public void TestSubsetLargerThanSequence(IDisposableEnumerable<int> seq)
	{
		using (seq)
		{
			_ = Assert.Throws<ArgumentOutOfRangeException>(() =>
				seq
					.Subsets(15)
					.Consume());
		}
	}

	/// <summary>
	/// Verify that the only subset of an empty sequence is the empty sequence.
	/// </summary>
	[Fact]
	public void TestEmptySequenceSubsets()
	{
		using var sequence = TestingSequence.Of<int>();

		var result = sequence.Subsets();
		result.Single().AssertSequenceEqual();
	}

	[Fact]
	public void TestSizeZeroSubsets()
	{
		using var sequence = TestingSequence.Of(1, 2, 3);

		var result = sequence.Subsets(0);
		result.Single().AssertSequenceEqual();
	}

	/// <summary>
	/// Verify that subsets are returned in increasing size, starting with the empty set.
	/// </summary>
	[Theory]
	[MemberData(nameof(GetSubsetSequences))]
	public void TestSubsetsInIncreasingOrder(IDisposableEnumerable<int> seq)
	{
		using (seq)
		{
			var result = seq.Subsets();

			var prevSubsetCount = -1;
			foreach (var subset in result)
			{
				Assert.True(subset.Count >= prevSubsetCount);
				prevSubsetCount = subset.Count;
			}
		}
	}

	/// <summary>
	/// Verify that the number of subsets returned is correct, but don't verify the subset contents.
	/// </summary>
	[Theory]
	[MemberData(nameof(GetSubsetSequences))]
	public void TestAllSubsetsExpectedCount(IDisposableEnumerable<int> seq)
	{
		using (seq)
		{
			var result = seq.Subsets().Count();
			Assert.Equal(Math.Pow(2, 10), result);
		}
	}

	/// <summary>
	/// Verify that the complete subset results for a known set are correct.
	/// </summary>
	[Fact]
	public void TestAllSubsetsExpectedResults()
	{
		using var sequence = Enumerable.Range(1, 4).AsTestingSequence();

		var result = sequence.Subsets();
		var expectedSubsets = new int[][]
		{
			[],
			[1], [2], [3], [4],
			[1,2], [1,3], [1,4], [2,3], [2,4], [3,4],
			[1,2,3], [1,2,4], [1,3,4], [2,3,4],
			[1,2,3,4],
		};

		foreach (var (actual, expected) in result.Zip(expectedSubsets))
			expected.AssertSequenceEqual(actual);
	}

	public static IEnumerable<object[]> SubsetSizes() =>
		Enumerable.Range(1, 20)
			.SelectMany(size =>
				Enumerable.Range(1, 20)
					.GetCollectionSequences()
					.Select(seq => new object[]
					{
						seq,
						size,
					}));

	/// <summary>
	/// Verify that the number of subsets for a given subset-size is correct.
	/// </summary>
	[Theory]
	[MemberData(nameof(SubsetSizes))]
	public void TestKSubsetExpectedCount(IDisposableEnumerable<int> seq, int subsetSize)
	{
		using (seq)
		{
			var result = seq.Subsets(subsetSize).Count();

			// number of subsets of a given size is defined by the binomial coefficient: c! / ((c-s)!*s!)
			var expected = Combinatorics.Binomial(20, subsetSize);
			Assert.Equal(expected, result);
		}
	}

	/// <summary>
	/// Verify that k-subsets of a given set are in the correct order and contain the correct elements.
	/// </summary>
	[Fact]
	public void TestKSubsetExpectedResult()
	{
		using var sequence = Enumerable.Range(1, 6).AsTestingSequence();

		var result = sequence.Subsets(4);

		var expectedSubsets = new int[][]
		{
			[1,2,3,4,],
			[1,2,3,5,],
			[1,2,3,6,],
			[1,2,4,5,],
			[1,2,4,6,],
			[1,2,5,6,],
			[1,3,4,5,],
			[1,3,4,6,],
			[1,3,5,6,],
			[1,4,5,6,],
			[2,3,4,5,],
			[2,3,4,6,],
			[2,3,5,6,],
			[2,4,5,6,],
			[3,4,5,6,],
		};

		foreach (var (actual, expected) in result.Zip(expectedSubsets))
			expected.AssertSequenceEqual(actual);
	}

	[Fact]
	public void BufferedSubsetsValidateArguments()
	{
		var selector = BreakingReadOnlySpanFunc.Of<int, int>();
		var source = new BreakingSequence<int>();

		_ = Assert.Throws<ArgumentNullException>("sequence", () => SuperEnumerable.Subsets(null!, selector));
		_ = Assert.Throws<ArgumentNullException>("sequence", () => SuperEnumerable.Subsets(null!, 1, selector));
		_ = Assert.Throws<ArgumentNullException>("resultSelector", () => source.Subsets<int, int>(null!));
		_ = Assert.Throws<ArgumentNullException>("resultSelector", () => source.Subsets<int, int>(1, null!));
		_ = Assert.Throws<ArgumentOutOfRangeException>("subsetSize", () => source.Subsets(-1, selector));
		_ = Assert.Throws<ArgumentOutOfRangeException>("subsetSize", () => Array.Empty<int>().Subsets(1, selector));

		using var unknownLength = TestingSequence.Of(1, 2);
		var query = unknownLength.Subsets(3, selector);
		_ = Assert.Throws<ArgumentOutOfRangeException>("subsetSize", () => query.Consume());
	}

	[Fact]
	public void BufferedSubsetsProjectTheEmptySubsetOnce()
	{
		Array.Empty<int>().Subsets(s => s.Length).AssertSequenceEqual(0);
		new BreakingSequence<int>().Subsets(0, s => s.Length).AssertSequenceEqual(0);
	}

	[Fact]
	public void BufferedSubsetsProjectInSourceOrderWithinEachSize()
	{
		using var source = "cab".AsTestingSequence();
		var calls = new List<string>();
		var query = source.Subsets(s =>
		{
			calls.Add(s.ToString());
			return s.Length;
		});

		Assert.Empty(calls);
		Assert.Equal(0, source.MoveNextCallCount);
		query.AssertSequenceEqual(0, 1, 1, 1, 2, 2, 2, 3);
		calls.AssertSequenceEqual("", "c", "a", "b", "ca", "cb", "ab", "cab");
	}

	[Fact]
	public void BufferedSubsetsStopWhenTheConsumerStops()
	{
		var calls = 0;
		var query = "aba".Subsets(s =>
		{
			calls++;
			return s.ToString();
		});

		query.Take(4).AssertSequenceEqual("", "a", "b", "a");
		Assert.Equal(4, calls);
	}

	[Fact]
	public void BufferedSubsetsPropagateSelectorExceptions()
	{
		using var source = "abca".AsTestingSequence();
		var calls = 0;
		var error = new TestException();
		var query = source.Subsets(2, s => ++calls == 3 ? throw error : s.ToString());

		Assert.Equal(0, source.MoveNextCallCount);
		using var iterator = query.GetEnumerator();
		Assert.Equal(0, calls);
		Assert.True(iterator.MoveNext());
		Assert.Equal("ab", iterator.Current);
		Assert.Equal(1, calls);
		Assert.True(iterator.MoveNext());
		Assert.Equal("ac", iterator.Current);
		Assert.Same(error, Assert.Throws<TestException>(() => iterator.MoveNext()));
		Assert.Equal(3, calls);
	}

	[Fact]
	public void BufferedSubsetsCanBeRepeatedAndInterleaved()
	{
		IEnumerator<string>? pending = null;
		var query = "abc".Subsets(2, s =>
		{
			// Advancing another enumerator must not change the span being projected.
			if (pending is { } other)
			{
				pending = null;
				Assert.True(other.MoveNext());
			}

			return s.ToString();
		});

		using var first = query.GetEnumerator();
		Assert.True(first.MoveNext());
		pending = first;
		query.AssertSequenceEqual("ab", "ac", "bc");
		Assert.Equal("ac", first.Current);
		Assert.True(first.MoveNext());
		Assert.Equal("bc", first.Current);
		query.AssertSequenceEqual("ab", "ac", "bc");
	}

	[Fact]
	public void MaterializedSubsetsRemainIndependent()
	{
		var pairs = "abc".Subsets(2).ToArray();
		pairs[0][0] = 'x';
		pairs[1].AssertSequenceEqual('a', 'c');
		pairs[2].AssertSequenceEqual('b', 'c');
	}
}
