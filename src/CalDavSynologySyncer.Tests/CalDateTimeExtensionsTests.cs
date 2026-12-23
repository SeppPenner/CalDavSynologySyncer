// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CalDateTimeExtensionsTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="CalDateTimeExtensions" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace CalDavSynologySyncer.Tests;

/// <summary>
/// A class to test the <see cref="CalDateTimeExtensions"/> class. The service compares and logs the dates of the
/// events with the extension, the expected values are the ones <c>AsDateTimeOffset</c> of Ical.Net 4 returned.
/// Floating values depend on the time zone of the machine, these tests calculate the expected offset with
/// <see cref="TimeZoneInfo.Local"/>.
/// </summary>
[TestClass]
public class CalDateTimeExtensionsTests
{
    /// <summary>
    /// Checks whether a date time without a time zone is taken as local time of the machine. <see cref="CalDateTime.AsUtc"/>
    /// of Ical.Net 5 would take it as UTC.
    /// </summary>
    [TestMethod]
    public void AFloatingDateTimeIsLocalTime()
    {
        var value = new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Unspecified);

        var result = new CalDateTime(value).ToDateTimeOffset();

        Assert.AreEqual(value, result.DateTime);
        Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(value), result.Offset);
    }

    /// <summary>
    /// Checks whether a date is the local midnight of that day.
    /// </summary>
    [TestMethod]
    public void ADateIsLocalMidnight()
    {
        var midnight = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Unspecified);

        var result = new CalDateTime(2024, 1, 15).ToDateTimeOffset();

        Assert.AreEqual(midnight, result.DateTime);
        Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(midnight), result.Offset);
    }

    /// <summary>
    /// Checks whether a UTC value keeps its time and gets the offset zero.
    /// </summary>
    [TestMethod]
    public void AUtcValueHasTheOffsetZero()
    {
        var result = TestDataProvider.LoadEvent("DTSTART:20240115T090000Z").DtStart.ToDateTimeOffset();

        Assert.AreEqual(new DateTimeOffset(2024, 1, 15, 9, 0, 0, TimeSpan.Zero), result);
        Assert.AreEqual(TimeSpan.Zero, result.Offset);
    }

    /// <summary>
    /// Checks whether a value with a time zone gets the offset of its time zone, in winter and in summer, independent
    /// of the time zone of the machine.
    /// </summary>
    [TestMethod]
    public void AValueWithATimeZoneHasTheOffsetOfItsTimeZone()
    {
        var winter = new CalDateTime(2024, 1, 15, 10, 0, 0, "Europe/Berlin").ToDateTimeOffset();
        var summer = new CalDateTime(2024, 7, 15, 10, 0, 0, "Europe/Berlin").ToDateTimeOffset();
        var newYork = new CalDateTime(2024, 1, 15, 10, 0, 0, "America/New_York").ToDateTimeOffset();

        Assert.AreEqual(new DateTimeOffset(2024, 1, 15, 10, 0, 0, TimeSpan.FromHours(1)), winter);
        Assert.AreEqual(TimeSpan.FromHours(1), winter.Offset);
        Assert.AreEqual(TimeSpan.FromHours(2), summer.Offset);
        Assert.AreEqual(TimeSpan.FromHours(-5), newYork.Offset);
        Assert.AreEqual(new DateTime(2024, 1, 15, 10, 0, 0), newYork.DateTime);
    }

    /// <summary>
    /// Checks whether a Windows time zone id is resolved like an IANA one.
    /// </summary>
    [TestMethod]
    public void AWindowsTimeZoneIdIsResolved()
    {
        var windows = new CalDateTime(2024, 1, 15, 10, 0, 0, "W. Europe Standard Time").ToDateTimeOffset();
        var iana = new CalDateTime(2024, 1, 15, 10, 0, 0, "Europe/Berlin").ToDateTimeOffset();

        Assert.AreEqual(iana, windows);
        Assert.AreEqual(iana.Offset, windows.Offset);
    }

    /// <summary>
    /// Checks whether a time that does not exist because the clock is put forward is moved forward by the gap, like
    /// Ical.Net 4 did.
    /// </summary>
    [TestMethod]
    public void ATimeInTheGapIsMovedForward()
    {
        var result = new CalDateTime(2024, 3, 31, 2, 30, 0, "Europe/Berlin").ToDateTimeOffset();

        Assert.AreEqual(new DateTime(2024, 3, 31, 3, 30, 0), result.DateTime);
        Assert.AreEqual(TimeSpan.FromHours(2), result.Offset);
    }

    /// <summary>
    /// Checks whether a time that exists twice because the clock is put back gets the earlier offset.
    /// </summary>
    [TestMethod]
    public void AnAmbiguousTimeGetsTheEarlierOffset()
    {
        var result = new CalDateTime(2024, 10, 27, 2, 30, 0, "Europe/Berlin").ToDateTimeOffset();

        Assert.AreEqual(new DateTime(2024, 10, 27, 2, 30, 0), result.DateTime);
        Assert.AreEqual(TimeSpan.FromHours(2), result.Offset);
    }

    /// <summary>
    /// Checks whether an unknown time zone falls back to the time zone of the machine instead of throwing, like
    /// Ical.Net 4 did. <see cref="CalDateTime.AsUtc"/> of Ical.Net 5 throws here.
    /// </summary>
    [TestMethod]
    public void AnUnknownTimeZoneFallsBackToTheLocalTimeZone()
    {
        var value = new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Unspecified);
        var calDateTime = new CalDateTime(value, "My Custom Zone");

        var result = calDateTime.ToDateTimeOffset();

        Assert.AreEqual(value, result.DateTime);
        Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(value), result.Offset);
        Assert.ThrowsExactly<ArgumentException>(() => calDateTime.AsUtc);
    }

    /// <summary>
    /// Checks whether a date with a time zone, as some ICS files have it, counts as local date. Ical.Net 5 drops the
    /// time zone of a date as RFC 5545 demands, Ical.Net 4 used the midnight of that time zone. Both are the same as
    /// long as the machine runs in that time zone, which the Docker images do for Europe/Berlin.
    /// </summary>
    [TestMethod]
    public void ADateWithATimeZoneIsALocalDate()
    {
        var calendarEvent = TestDataProvider.LoadEvent("DTSTART;TZID=America/New_York;VALUE=DATE:20240115");
        var midnight = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Unspecified);

        var result = calendarEvent.DtStart.ToDateTimeOffset();

        Assert.IsTrue(calendarEvent.DtStart.IsFloating);
        Assert.AreEqual(midnight, result.DateTime);
        Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(midnight), result.Offset);
    }

    /// <summary>
    /// Checks whether a missing value throws. The service relies on it in the rule for the entries with a star, an
    /// event without start ends the cycle there like it did with Ical.Net 4.
    /// </summary>
    [TestMethod]
    public void AMissingValueThrows()
    {
        CalDateTime? value = null;

        var exception = Assert.ThrowsExactly<ArgumentNullException>(() => value.ToDateTimeOffset());

        Assert.AreEqual("value", exception.ParamName);
    }
}
