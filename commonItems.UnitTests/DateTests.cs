using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace commonItems.UnitTests;

[Collection("Sequential")]
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class DateTests {
	private const int DecimalPlaces = 4;

	[Fact]
	public void DateDefaultsToFirstJanuaryFirst() {
		var date = new Date();
		Assert.Equal("1.1.1", date.ToString());
	}

	[Fact]
	public void DateCanBeCopyConstructed() {
		var baseDate = new Date(500, 1, 1);
		var copyDate = new Date(baseDate);
		Assert.Equal("500.1.1", copyDate.ToString());
	}

	[Fact]
	public void DefaultDateEqualsOneJanuaryFirst() {
		var date = new Date();
		Assert.Equal("1.1.1", date.ToString());
	}

	[Fact]
	public void DateCanBeInput() {
		var date = new Date(2020, 4, 25);
		Assert.Equal("2020.4.25", date.ToString());
	}

	[Fact]
	public void DateCanBeInputFromString() {
		var date = new Date("2020.4.25");
		Assert.Equal("2020.4.25", date.ToString());
	}

	[Fact]
	public void DateLogsBadInitializationFromEmptyString() {
		var output = new StringWriter();
		Console.SetOut(output);
		_ = new Date("");
		Assert.Contains("[WARN] Problem constructing date: at least a year should be provided!", output.ToString());
	}

	[Fact]
	public void DateLogsBadInitializationFromBadString() {
		var output = new StringWriter();
		Console.SetOut(output);
		_ = new Date("2020.january.32");
		Assert.Contains(
			"[WARN] Problem constructing date from string \"2020.january.32\": The input string 'january' was not in a correct format.",
			output.ToString());
	}

	[Fact]
	public void DatesCanBeEqual() {
		var testDate = new Date(2020, 4, 25);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.Equal(testDate, testDateTwo);
	}

	[Fact]
	public void DatesCanBeUnequalFromDay() {
		var testDate = new Date(2020, 4, 25);
		var testDateTwo = new Date(2020, 4, 24);
		Assert.NotEqual(testDate, testDateTwo);
	}

	[Fact]
	public void DatesCanBeUnequalFromMonth() {
		var testDate = new Date(2020, 4, 25);
		var testDateTwo = new Date(2020, 3, 25);
		Assert.NotEqual(testDate, testDateTwo);
	}

	[Fact]
	public void DatesCanBeUnequalFromYear() {
		var testDate = new Date(2019, 4, 25);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.NotEqual(testDate, testDateTwo);
	}

	[Fact]
	public void DatesCanBeLessThanFromDay() {
		var testDate = new Date(2019, 4, 24);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate < testDateTwo);
	}

	[Fact]
	public void DatesCanBeLessThanFromMonth() {
		var testDate = new Date(2020, 3, 26);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate < testDateTwo);
	}

	[Fact]
	public void DatesCanBeLessThanFromYear() {
		var testDate = new Date(2019, 5, 26);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate < testDateTwo);
	}

	[Fact]
	public void DatesCanBeGreaterThanFromDay() {
		var testDate = new Date(2020, 4, 26);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate > testDateTwo);
	}

	[Fact]
	public void DatesCanBeGreaterThanFromMonth() {
		var testDate = new Date(2020, 5, 24);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate > testDateTwo);
	}

	[Fact]
	public void DatesCanBeGreaterThanFromYear() {
		var testDate = new Date(2021, 3, 26);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate > testDateTwo);
	}

	[Fact]
	public void DatesCanBeLessThanOrEqualsFromLessThan() {
		var testDate = new Date(2020, 4, 24);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate <= testDateTwo);
	}

	[Fact]
	public void DatesCanBeLessThanOrEqualsFromEqualsThan() {
		var testDate = new Date(2020, 4, 25);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate <= testDateTwo);
	}

	[Fact]
	public void DatesCanBeGreaterThanOrEqualsFromGreaterThan() {
		var testDate = new Date(2020, 4, 26);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate >= testDateTwo);
	}

	[Fact]
	public void DatesCanBeGreaterThanOrEqualsFromEquals() {
		var testDate = new Date(2020, 4, 25);
		var testDateTwo = new Date(2020, 4, 25);
		Assert.True(testDate >= testDateTwo);
	}

	[Fact]
	public void DiffInYearsHandlesExactYears() {
		var date1 = new Date(2020, 4, 25);
		var date2 = new Date(2019, 4, 25);
		Assert.Equal(1.0d, date1.DiffInYears(date2));
	}

	[Fact]
	public void DiffInYearsHandlesPartialYears() {
		var date1 = new Date(2020, 4, 25);
		var date2 = new Date(2020, 1, 25);
		Assert.Equal(0.246575, date1.DiffInYears(date2), DecimalPlaces);
	}

	[Fact]
	public void DiffInYearsHandlesWrapAround() {
		var date1 = new Date(2020, 4, 25);
		var date2 = new Date(2019, 8, 25);
		Assert.Equal(0.665753, date1.DiffInYears(date2), DecimalPlaces);
	}

	[Fact]
	public void DiffInYearsHandlesNegative() {
		var date1 = new Date(2020, 1, 25);
		var date2 = new Date(2020, 4, 25);
		Assert.Equal(-0.246575, date1.DiffInYears(date2), DecimalPlaces);
	}

	[Fact]
	public void MonthsCanBeIncreased() {
		var date = new Date(2020, 4, 25).ChangeByMonths(4);
		Assert.Equal("2020.8.25", date.ToString());
	}

	[Fact]
	public void MonthsCanBeIncreasedAndWrapAround() {
		var date = new Date(2020, 4, 25).ChangeByMonths(9);
		Assert.Equal("2021.1.25", date.ToString());
	}

	[Fact]
	public void YearsCanBeIncreased() {
		var date = new Date(2020, 4, 25).ChangeByYears(4);
		Assert.Equal("2024.4.25", date.ToString());
	}

	[Fact]
	public void YearsCanBeDecreased() {
		var date = new Date(2020, 4, 25).ChangeByYears(-4);
		Assert.Equal("2016.4.25", date.ToString());
	}

	[Fact]
	public void DayCanBeIncreasedWithoutChangingMonth() {
		var date = new Date(500, 1, 5).ChangeByDays(6);
		Assert.Equal("500.1.11", date.ToString());
	}

	[Fact]
	public void DayCanBeIncreasedWithChangingMonth() {
		var date = new Date(500, 1, 30).ChangeByDays(28 + 6);
		Assert.Equal("500.3.5", date.ToString());
	}

	[Fact]
	public void DayCanBeIncreasedWithChangingYear() {
		var date = new Date(500, 12, 31).ChangeByDays(2);
		Assert.Equal("501.1.2", date.ToString());
	}

	[Fact]
	public void DayCanBeDecreasedWithoutChangingMonth() {
		var date = new Date(500, 1, 29).ChangeByDays(-9);
		Assert.Equal("500.1.20", date.ToString());
	}

	[Fact]
	public void DayCanBeDecreasedWithChangingMonth() {
		var date = new Date(500, 2, 5).ChangeByDays(-7);
		Assert.Equal("500.1.29", date.ToString());
	}

	[Fact]
	public void MonthChangesWhenDateIsDecreasedByOneDayOnTheFirstDayOfAMonth() {
		var date = new Date(500, 2, 1).ChangeByDays(-1);
		Assert.Equal("500.1.31", date.ToString());
	}

	[Fact]
	public void DayCanBeDecreasedWithChangingYear() {
		var date = new Date(501, 2, 5).ChangeByDays(-31 - 7);
		Assert.Equal("500.12.29", date.ToString());
	}

	[Theory]
	[InlineData("450.10.1", "-304.10.1")] // Imperator start date
	[InlineData("954.3.1", "201.3.1")]
	[InlineData("1306.3.1", "553.3.1")]
	[InlineData("753.1.1", "-1.1.1")]
	public void AUCCanBeConvertedToAD(string aucDateString, string expectedADDate) {
		var date = new Date(aucDateString, AUC: true);
		Assert.Equal(expectedADDate, date.ToString());
	}

	[Fact]
	public void YearAboveShortMaxThrows() {
		Assert.Throws<ArgumentOutOfRangeException>(() => new Date(short.MaxValue + 1, 1, 1));
	}

	[Fact]
	public void YearBelowShortMinThrows() {
		Assert.Throws<ArgumentOutOfRangeException>(() => new Date(short.MinValue - 1, 1, 1));
	}

	[Fact]
	public void OutOfRangeYearFromStringThrows() {
		Assert.Throws<ArgumentOutOfRangeException>(() => new Date("40000.1.1"));
	}

	[Fact]
	public void SeparateComponentsCanBeGotten() {
		var testDate = new Date("450.10.7");

		Assert.Equal(450, testDate.Year);
		Assert.Equal(10, testDate.Month);
		Assert.Equal(7, testDate.Day);
	}

	[Fact]
	public void NegativeYearComponentsCanBeGotten() {
		var testDate = new Date("-450.10.7");

		Assert.Equal(-450, testDate.Year);
		Assert.Equal(10, testDate.Month);
		Assert.Equal(7, testDate.Day);
	}

	private sealed class DescendingComparer<T> : IComparer<T> where T : IComparable<T> {
		public int Compare(T? x, T? y) {
			if (y is null) {
				return -1;
			}

			return y.CompareTo(x);
		}
	}

	[Fact]
	public void DateCanBeUsedByIComparer() {
		var dates = new SortedSet<Date>(new DescendingComparer<Date>()) {
			// should keep dates in descending order
			new(1000, 1, 1),
			new(1000, 2, 3),
			new(1000, 2, 1),
			new(900, 1, 1),
			new(5000, 1, 1),
			new(4, 1, 1),
		};
		Assert.Collection(dates,
			item => Assert.Equal(new(5000, 1, 1), item),
			item => Assert.Equal(new(1000, 2, 3), item),
			item => Assert.Equal(new(1000, 2, 1), item),
			item => Assert.Equal(new(1000, 1, 1), item),
			item => Assert.Equal(new(900, 1, 1), item),
			item => Assert.Equal(new(4, 1, 1), item)
		);
	}

	[Fact]
	public void StringCanBeImplicitlyConvertedToDate() {
		Date date = "800.4.5";
		Assert.Equal(800, date.Year);
		Assert.Equal(4, date.Month);
		Assert.Equal(5, date.Day);
	}

	[Theory]
	[InlineData(1, 1, 1, "1.1.1")]
	[InlineData(1, 12, 31, "1.12.31")]
	[InlineData(9999, 1, 1, "9999.1.1")]
	public void DateCanBeConstructedFromDateTimeOffset(int year, int month, int day, string expectedDateStr) {
		var dateTime = new DateTime(year, month, day);
		var dateTimeOffset = new DateTimeOffset(dateTime, offset: TimeSpan.Zero);
		var constructedPDXDate = new Date(dateTimeOffset);

		Date expectedPDXDate = expectedDateStr;
		Assert.Equal(expectedPDXDate, constructedPDXDate);
		Assert.Equal(year, constructedPDXDate.Year);
		Assert.Equal(month, constructedPDXDate.Month);
		Assert.Equal(day, constructedPDXDate.Day);
	}

	[Theory]
	[InlineData("1.1.1", 1, 1, 1)]
	[InlineData("1.12.31", 1, 12, 31)]
	[InlineData("9999.1.1", 9999, 1, 1)]
	public void DateCanBeConvertedToDateTimeOffset(string dateStr, int expectedYear, int expectedMonth,
		int expectedDay) {
		Date pdxDate = dateStr;
		var dateTimeOffset = pdxDate.ToDateTimeOffset();

		Assert.Equal(expectedYear, dateTimeOffset.Year);
		Assert.Equal(expectedMonth, dateTimeOffset.Month);
		Assert.Equal(expectedDay, dateTimeOffset.Day);
	}

	[Theory]
	[InlineData("1450.10.", 1450, 10, 1)]
	[InlineData("1450.10", 1450, 10, 1)]
	[InlineData("1450.", 1450, 1, 1)]
	[InlineData("1450", 1450, 1, 1)]
	public void IncompleteDateElementsDefaultTo1(string dateStr, int expectedYear, int expectedMonth, int expectedDay) {
		Date pdxDate = dateStr;
		Assert.Equal(expectedYear, pdxDate.Year);
		Assert.Equal(expectedMonth, pdxDate.Month);
		Assert.Equal(expectedDay, pdxDate.Day);
	}

	[Fact]
	public void MonthIsClampedIfGreaterThan12() {
		Date pdxDate = "1450.13.1"; // constructed from string
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(12, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);

		pdxDate = new Date(1450, 13, 1); // constructed from components
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(12, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);
	}

	[Fact]
	public void MonthIsClampedIfLessThan1() {
		Date pdxDate = "1450.0.1"; // constructed from string
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(1, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);

		pdxDate = "1450.-1.1";
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(1, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);

		pdxDate = new Date(1450, 0, 1); // constructed from components
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(1, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);
	}

	[Fact]
	public void DayIsClampedIfGreaterThan31() {
		Date pdxDate = "1450.10.32"; // constructed from string
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(10, pdxDate.Month);
		Assert.Equal(31, pdxDate.Day);

		pdxDate = new Date(1450, 10, 32); // constructed from components
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(10, pdxDate.Month);
		Assert.Equal(31, pdxDate.Day);
	}

	[Fact]
	public void DayIsClampedIfLessThan1() {
		Date pdxDate = "1450.10.0"; // constructed from string
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(10, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);

		pdxDate = "1450.10.-1";
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(10, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);

		pdxDate = new Date(1450, 10, 0); // constructed from components
		Assert.Equal(1450, pdxDate.Year);
		Assert.Equal(10, pdxDate.Month);
		Assert.Equal(1, pdxDate.Day);
	}

	[Fact]
	public void DateUses4BytesOfMemory() {
		Assert.Equal(4, System.Runtime.InteropServices.Marshal.SizeOf<Date>());
	}

	[Fact]
	public void EqualsObjectReturnsTrueForEqualDate() {
		object date = new Date(2020, 4, 25);
		object other = new Date(2020, 4, 25);
		Assert.True(date.Equals(other));
	}

	[Fact]
	public void EqualsObjectReturnsFalseForDifferentDate() {
		object date = new Date(2020, 4, 25);
		object other = new Date(2020, 4, 24);
		Assert.False(date.Equals(other));
	}

	[Fact]
	public void EqualsObjectReturnsFalseForNullAndWrongType() {
		var date = new Date(2020, 4, 25);
		Assert.False(date.Equals((object?)null));
		Assert.False(date.Equals((object)"2020.4.25"));
	}

	[Fact]
	public void GetHashCodeReflectsComponents() {
		var date = new Date(2020, 4, 25);
		var other = new Date(2020, 4, 25);
		Assert.Equal(date.GetHashCode(), other.GetHashCode());

		var different = new Date(2020, 4, 26);
		Assert.NotEqual(date.GetHashCode(), different.GetHashCode());
	}

	[Fact]
	public void EqualityOperatorsReturnCorrectValues() {
		var date = new Date(2020, 4, 25);
		Assert.True(date == new Date(2020, 4, 25));
		Assert.False(date == new Date(2020, 4, 26));
		Assert.False(date != new Date(2020, 4, 25));
		Assert.True(date != new Date(2020, 4, 26));
	}

	[Fact]
	public void LessThanFromSameYearSameMonthDifferentDay() {
		var date = new Date(2020, 4, 24);
		var date2 = new Date(2020, 4, 25);
		Assert.True(date < date2);
		Assert.True(date2 > date);
	}

	[Fact]
	public void LessThanFalseForEqualDates() {
		var date = new Date(2020, 4, 25);
		var other = new Date(2020, 4, 25);
		Assert.False(date < other);
		Assert.False(date > other);
		Assert.False(other < date);
		Assert.False(other > date);
	}

	[Fact]
	public void LessThanFalseForLaterSameMonthDifferentDay() {
		var earlier = new Date(2020, 4, 25);
		var later = new Date(2020, 4, 26);
		Assert.False(later < earlier);
		Assert.False(earlier > later);
	}

	[Fact]
	public void LessThanFalseWhenLhsYearIsGreater() {
		var lateYear = new Date(2021, 5, 1);
		var earlyYear = new Date(2020, 4, 25);
		Assert.False(lateYear < earlyYear);
		Assert.False(earlyYear > lateYear);
	}

	[Fact]
	public void DiffInYearsHandlesDefaultDateWithInvalidMonth() {
		// default(Date) has Month = 0, so CalculateDayInYear falls back to returning Day.
		Date date = default;
		double diff = date.DiffInYears(new Date());
		Assert.True(double.IsFinite(diff));
		Assert.Equal(0, date.Month);
	}

	[Fact]
	public void ChangeByDaysZeroDoesNotChangeDate() {
		var date = new Date(500, 4, 25).ChangeByDays(0);
		Assert.Equal("500.4.25", date.ToString());
	}

	[Fact]
	public void AUCBoolConstructorConvertsToAD() {
		// 753 AUC is year -1 AD.
		var date = new Date(753, 1, 1, AUC: true);
		Assert.Equal("-1.1.1", date.ToString());
	}

	[Fact]
	public void DateWithWhitespaceSegmentsUsesSlowPath() {
		// Fast path rejects segments with spaces; slow path int.Parse accepts surrounding whitespace.
		var date = new Date("1450. 10. 2");
		Assert.Equal(1450, date.Year);
		Assert.Equal(10, date.Month);
		Assert.Equal(2, date.Day);
	}

	[Fact]
	public void DateWithSignOnlySegmentLogsWarning() {
		var output = new StringWriter();
		Console.SetOut(output);
		// Fast path fails on the "-" segment; slow path parses year 2020, then
		// int.Parse("-") throws, so the date keeps the year that was already assigned.
		var date = new Date("2020.-.1");
		Assert.Equal(2020, date.Year);
		Assert.Equal(1, date.Month);
		Assert.Equal(1, date.Day);
		Assert.Contains("[WARN] Problem constructing date from string", output.ToString());
	}

	[Fact]
	public void DateWithOverflowingYearSegmentLogsWarning() {
		var output = new StringWriter();
		Console.SetOut(output);
		var date = new Date("99999999999999.1.1");
		Assert.Equal(1, date.Year); // slow path throws OverflowException, defaults to year 1
		Assert.Contains("[WARN] Problem constructing date from string", output.ToString());
	}

	[Fact]
	public void TrailingDotAfterDayIsIgnored() {
		Assert.Equal("1450.10.7", new Date("1450.10.7.").ToString());
	}

	[Fact]
	public void ElementsAfterDayAreIgnored() {
		Assert.Equal("1450.10.7", new Date("1450.10.7.3").ToString());
		Assert.Equal("1450.10.7", new Date("1450.10.7.3.2.").ToString());
	}

	[Fact]
	public void EmptyMonthKeepsParsedYearAndLogsWarning() {
		var output = new StringWriter();
		Console.SetOut(output);

		var date = new Date("1450..7");

		Assert.Equal("1450.1.1", date.ToString());
		Assert.Contains("[WARN] Problem constructing date from string \"1450..7\":", output.ToString());
	}

	[Fact]
	public void DoubleTrailingDotCountsAsEmptyMonth() {
		var output = new StringWriter();
		Console.SetOut(output);

		var date = new Date("1450..");

		Assert.Equal("1450.1.1", date.ToString());
		Assert.Contains("[WARN] Problem constructing date from string \"1450..\":", output.ToString());
	}

	[Fact]
	public void LeadingWhitespaceInElementsIsSkipped() {
		Assert.Equal("5.6.7", new Date(" 5. 6. 7").ToString());
	}

	[Fact]
	public void LeadingPlusSignInElementsIsAccepted() {
		Assert.Equal("5.6.7", new Date("+5.+6.+7").ToString());
		Assert.Equal("5.1.1", new Date("+5").ToString());
	}

	[Fact]
	public void OverflowingMonthKeepsParsedYearAndLogsWarning() {
		var output = new StringWriter();
		Console.SetOut(output);

		var date = new Date("1450.99999999999.7");

		Assert.Equal("1450.1.1", date.ToString());
		Assert.Contains("[WARN] Problem constructing date from string \"1450.99999999999.7\":", output.ToString());
	}
}