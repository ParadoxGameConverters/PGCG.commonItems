using commonItems.Collections;
using AwesomeAssertions;
using System.Collections.Generic;
using Xunit;

namespace commonItems.UnitTests.Collections;

public sealed class ExtensionMethodsTests {
	[Fact]
	public void RemoveWhereRemovesElementsFromList() {
		var list = new List<int> {1, 2, 3, 4, 5, 6};

		list.RemoveWhere(static i => i % 2 == 0);

		list.Should().Equal(1, 3, 5);
	}

	[Fact]
	public void RemoveWhereRemovesElementsFromNonListCollection() {
		ICollection<int> collection = new HashSet<int> {1, 2, 3, 4, 5, 6};

		collection.RemoveWhere(static i => i % 2 == 0);

		collection.Should().BeEquivalentTo(new[] {1, 3, 5});
	}

	[Fact]
	public void ToOrderedSetPreservesOrderAndRemovesDuplicates() {
		IEnumerable<int> enumerable = new List<int> {3, 1, 2, 1, 3};

		var set = enumerable.ToOrderedSet();

		set.Should().Equal(3, 1, 2);
	}
}