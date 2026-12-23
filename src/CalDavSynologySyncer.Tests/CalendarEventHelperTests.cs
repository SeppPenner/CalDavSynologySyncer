// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CalendarEventHelperTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="CalendarEventHelper" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace CalDavSynologySyncer.Tests;

/// <summary>
/// A class to test the <see cref="CalendarEventHelper"/> class. The service decides with these methods whether an
/// event has to be written again. Every comparison is done between two events that were loaded separately, like the
/// event of the ICS file and the one of the Synology calendar, and the expected results are the ones of Ical.Net 4.
/// </summary>
[TestClass]
public class CalendarEventHelperTests
{
    /// <summary>
    /// The attendee used in the tests.
    /// </summary>
    private const string Attendee = "ATTENDEE;CN=Max Muster;ROLE=REQ-PARTICIPANT;PARTSTAT=ACCEPTED;RSVP=TRUE:mailto:max@example.com";

    /// <summary>
    /// The recurrence rule used in the tests.
    /// </summary>
    private const string RecurrenceRule = "RRULE:FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20240630T220000Z";

    /// <summary>
    /// The start used in the tests.
    /// </summary>
    private const string Start = "DTSTART;TZID=Europe/Berlin:20240115T100000";

    /// <summary>
    /// Checks whether equal attachments are equal although Ical.Net 5 compares attachments by reference, and whether
    /// the format type is ignored like in Ical.Net 4.
    /// </summary>
    [TestMethod]
    public void EqualAttachmentsAreEqual()
    {
        var first = TestDataProvider.LoadEvent("ATTACH;FMTTYPE=application/pdf:https://example.com/doc.pdf");
        var second = TestDataProvider.LoadEvent("ATTACH;FMTTYPE=application/pdf:https://example.com/doc.pdf");
        var otherType = TestDataProvider.LoadEvent("ATTACH;FMTTYPE=text/plain:https://example.com/doc.pdf");
        var inline = TestDataProvider.LoadEvent("ATTACH;ENCODING=BASE64;VALUE=BINARY:SGVsbG8=");
        var sameInline = TestDataProvider.LoadEvent("ATTACH;ENCODING=BASE64;VALUE=BINARY:SGVsbG8=");

        Assert.IsTrue(CalendarEventHelper.AttachmentsAreEqual(first.Attachments, second.Attachments));
        Assert.IsTrue(CalendarEventHelper.AttachmentsAreEqual(first.Attachments, otherType.Attachments));
        Assert.IsTrue(CalendarEventHelper.AttachmentsAreEqual(inline.Attachments, sameInline.Attachments));
        Assert.IsFalse(first.Attachments.SequenceEqual(second.Attachments));
    }

    /// <summary>
    /// Checks whether attachments with another uri, other data, the other kind or a different count are different.
    /// </summary>
    [TestMethod]
    public void DifferentAttachmentsAreDifferent()
    {
        var first = TestDataProvider.LoadEvent("ATTACH:https://example.com/doc.pdf");

        Assert.IsFalse(CalendarEventHelper.AttachmentsAreEqual(first.Attachments, TestDataProvider.LoadEvent("ATTACH:https://example.com/other.pdf").Attachments));
        Assert.IsFalse(CalendarEventHelper.AttachmentsAreEqual(first.Attachments, TestDataProvider.LoadEvent("ATTACH;ENCODING=BASE64;VALUE=BINARY:SGVsbG8=").Attachments));
        Assert.IsFalse(CalendarEventHelper.AttachmentsAreEqual(first.Attachments, TestDataProvider.LoadEvent().Attachments));
        Assert.IsFalse(CalendarEventHelper.AttachmentsAreEqual(
            TestDataProvider.LoadEvent("ATTACH;ENCODING=BASE64;VALUE=BINARY:SGVsbG8=").Attachments,
            TestDataProvider.LoadEvent("ATTACH;ENCODING=BASE64;VALUE=BINARY:SGFsbG8=").Attachments));
    }

    /// <summary>
    /// Checks whether equal attendees are equal although Ical.Net 5 compares attendees by reference, and whether the
    /// case of the common name and parameters that Ical.Net 4 did not compare are ignored.
    /// </summary>
    [TestMethod]
    public void EqualAttendeesAreEqual()
    {
        var first = TestDataProvider.LoadEvent(Attendee);
        var second = TestDataProvider.LoadEvent(Attendee);
        var upperCaseName = TestDataProvider.LoadEvent("ATTENDEE;CN=MAX MUSTER;ROLE=REQ-PARTICIPANT;PARTSTAT=accepted;RSVP=TRUE:mailto:max@example.com");
        var moreParameters = TestDataProvider.LoadEvent("ATTENDEE;CN=Max Muster;ROLE=REQ-PARTICIPANT;PARTSTAT=ACCEPTED;RSVP=TRUE;X-NUM-GUESTS=0;SCHEDULE-STATUS=1.1:mailto:max@example.com");

        Assert.IsTrue(CalendarEventHelper.AttendeesAreEqual(first.Attendees, second.Attendees));
        Assert.IsTrue(CalendarEventHelper.AttendeesAreEqual(first.Attendees, upperCaseName.Attendees));
        Assert.IsTrue(CalendarEventHelper.AttendeesAreEqual(first.Attendees, moreParameters.Attendees));
        Assert.IsFalse(first.Attendees.SequenceEqual(second.Attendees));
    }

    /// <summary>
    /// Checks whether attendees with another address, participation status, role (the case counts here), RSVP, order
    /// or count are different.
    /// </summary>
    [TestMethod]
    public void DifferentAttendeesAreDifferent()
    {
        var first = TestDataProvider.LoadEvent(Attendee);
        var eva = "ATTENDEE;CN=Eva:mailto:eva@example.com";

        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(first.Attendees, TestDataProvider.LoadEvent("ATTENDEE;CN=Max Muster;ROLE=REQ-PARTICIPANT;PARTSTAT=ACCEPTED;RSVP=TRUE:mailto:moritz@example.com").Attendees));
        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(first.Attendees, TestDataProvider.LoadEvent("ATTENDEE;CN=Max Muster;ROLE=REQ-PARTICIPANT;PARTSTAT=DECLINED;RSVP=TRUE:mailto:max@example.com").Attendees));
        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(first.Attendees, TestDataProvider.LoadEvent("ATTENDEE;CN=Max Muster;ROLE=req-participant;PARTSTAT=ACCEPTED;RSVP=TRUE:mailto:max@example.com").Attendees));
        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(first.Attendees, TestDataProvider.LoadEvent("ATTENDEE;CN=Max Muster;ROLE=REQ-PARTICIPANT;PARTSTAT=ACCEPTED:mailto:max@example.com").Attendees));
        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(
            TestDataProvider.LoadEvent(Attendee, eva).Attendees,
            TestDataProvider.LoadEvent(eva, Attendee).Attendees));
        Assert.IsFalse(CalendarEventHelper.AttendeesAreEqual(first.Attendees, TestDataProvider.LoadEvent().Attendees));
    }

    /// <summary>
    /// Checks whether the end of an event without end is calculated out of the start and the duration on the clock,
    /// also over the switch to summer time, and whether an event without end and duration has no end.
    /// </summary>
    [TestMethod]
    public void TheEndIsCalculatedOutOfTheDuration()
    {
        var withEnd = TestDataProvider.LoadEvent(Start, "DTEND;TZID=Europe/Berlin:20240115T110000");
        var withDuration = TestDataProvider.LoadEvent(Start, "DURATION:PT1H");
        var overSummerTime = TestDataProvider.LoadEvent("DTSTART;TZID=Europe/Berlin:20240330T120000", "DURATION:P1D");
        var allDay = TestDataProvider.LoadEvent("DTSTART;VALUE=DATE:20240115", "DURATION:P1D");

        Assert.AreEqual(withEnd.DtEnd, CalendarEventHelper.GetEnd(withEnd));
        Assert.IsNull(withDuration.DtEnd);
        Assert.AreEqual(new CalDateTime(2024, 1, 15, 11, 0, 0, "Europe/Berlin"), CalendarEventHelper.GetEnd(withDuration));
        Assert.AreEqual(new CalDateTime(2024, 3, 31, 12, 0, 0, "Europe/Berlin"), CalendarEventHelper.GetEnd(overSummerTime));
        Assert.AreEqual(new CalDateTime(2024, 1, 16), CalendarEventHelper.GetEnd(allDay));
        Assert.IsNull(CalendarEventHelper.GetEnd(TestDataProvider.LoadEvent(Start)));
        Assert.IsNull(CalendarEventHelper.GetEnd(TestDataProvider.LoadEvent(Start, "DURATION:PT0S")));
    }

    /// <summary>
    /// Checks whether the duration is the given one, read as time span, or the exact time between start and end, and
    /// zero without both.
    /// </summary>
    [TestMethod]
    public void TheDurationIsReadLikeIcalNet4()
    {
        var oneDay = TestDataProvider.LoadEvent(Start, "DURATION:P1D");
        var twentyFourHours = TestDataProvider.LoadEvent(Start, "DURATION:PT24H");
        var withEnd = TestDataProvider.LoadEvent(Start, "DTEND;TZID=Europe/Berlin:20240115T113000");
        var overSummerTime = TestDataProvider.LoadEvent("DTSTART;TZID=Europe/Berlin:20240331T000000", "DTEND;TZID=Europe/Berlin:20240401T000000");

        Assert.AreEqual(TimeSpan.FromDays(1), CalendarEventHelper.GetDuration(oneDay));
        Assert.AreEqual(CalendarEventHelper.GetDuration(oneDay), CalendarEventHelper.GetDuration(twentyFourHours));
        Assert.AreEqual(TimeSpan.FromMinutes(90), CalendarEventHelper.GetDuration(withEnd));
        Assert.AreEqual(TimeSpan.FromHours(23), CalendarEventHelper.GetDuration(overSummerTime));
        Assert.AreEqual(TimeSpan.Zero, CalendarEventHelper.GetDuration(TestDataProvider.LoadEvent(Start)));
    }

    /// <summary>
    /// Checks whether an event with an end and one with the same duration have the same end and duration, so the
    /// service does not write an event again because the server answered with the other form.
    /// </summary>
    [TestMethod]
    public void EndAndDurationOfTheSameEventAreEqual()
    {
        var withEnd = TestDataProvider.LoadEvent(Start, "DTEND;TZID=Europe/Berlin:20240115T110000");
        var withDuration = TestDataProvider.LoadEvent(Start, "DURATION:PT1H");

        Assert.AreEqual(CalendarEventHelper.GetEnd(withEnd)?.ToDateTimeOffset(), CalendarEventHelper.GetEnd(withDuration)?.ToDateTimeOffset());
        Assert.AreEqual(CalendarEventHelper.GetDuration(withEnd), CalendarEventHelper.GetDuration(withDuration));
    }

    /// <summary>
    /// Checks whether exception dates are equal if every line holds the same dates, in any order, and whether a date
    /// equals the midnight of that day, Ical.Net 4 did not compare whether a value has a time.
    /// </summary>
    [TestMethod]
    public void EqualExceptionDatesAreEqual()
    {
        var first = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000,20240122T100000");
        var second = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000,20240122T100000");
        var otherOrder = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240122T100000,20240117T100000");
        var date = TestDataProvider.LoadEvent("DTSTART;VALUE=DATE:20240115", "RRULE:FREQ=DAILY;COUNT=5", "EXDATE;VALUE=DATE:20240116");
        var midnight = TestDataProvider.LoadEvent("DTSTART;VALUE=DATE:20240115", "RRULE:FREQ=DAILY;COUNT=5", "EXDATE:20240116T000000");

        Assert.IsTrue(CalendarEventHelper.PeriodListsAreEqual(first, second, "EXDATE"));
        Assert.IsTrue(CalendarEventHelper.PeriodListsAreEqual(first, otherOrder, "EXDATE"));
        Assert.IsTrue(CalendarEventHelper.PeriodListsAreEqual(date, midnight, "EXDATE"));
    }

    /// <summary>
    /// Checks whether exception dates are different if a date is different, the time zone is different although the
    /// moment is the same, the dates are split into more lines or a line is missing.
    /// </summary>
    [TestMethod]
    public void DifferentExceptionDatesAreDifferent()
    {
        var first = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000,20240122T100000");

        Assert.IsFalse(CalendarEventHelper.PeriodListsAreEqual(first, TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000,20240129T100000"), "EXDATE"));
        Assert.IsFalse(CalendarEventHelper.PeriodListsAreEqual(first, TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE:20240117T090000Z,20240122T090000Z"), "EXDATE"));
        Assert.IsFalse(CalendarEventHelper.PeriodListsAreEqual(first, TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000", "EXDATE;TZID=Europe/Berlin:20240122T100000"), "EXDATE"));
        Assert.IsFalse(CalendarEventHelper.PeriodListsAreEqual(first, TestDataProvider.LoadEvent(Start, RecurrenceRule), "EXDATE"));
    }

    /// <summary>
    /// Checks whether a recurrence period given with its end equals the same period given with its duration, and
    /// whether another end is different.
    /// </summary>
    [TestMethod]
    public void RecurrencePeriodsAreComparedByStartEndAndDuration()
    {
        var withEnd = TestDataProvider.LoadEvent(Start, "RDATE;VALUE=PERIOD:20240201T090000Z/20240201T100000Z");
        var withDuration = TestDataProvider.LoadEvent(Start, "RDATE;VALUE=PERIOD:20240201T090000Z/PT1H");
        var longer = TestDataProvider.LoadEvent(Start, "RDATE;VALUE=PERIOD:20240201T090000Z/20240201T110000Z");

        Assert.IsTrue(CalendarEventHelper.PeriodListsAreEqual(withEnd, withDuration, "RDATE"));
        Assert.IsFalse(CalendarEventHelper.PeriodListsAreEqual(withEnd, longer, "RDATE"));
    }

    /// <summary>
    /// Checks whether equal recurrence rules are equal although Ical.Net 5 compares them by reference, also with the
    /// default interval or the default first day of the week written out.
    /// </summary>
    [TestMethod]
    public void EqualRecurrenceRulesAreEqual()
    {
        var first = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXRULE:FREQ=MONTHLY;BYMONTHDAY=1");
        var second = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXRULE:FREQ=MONTHLY;BYMONTHDAY=1");
        var defaults = TestDataProvider.LoadEvent(Start, "RRULE:FREQ=WEEKLY;INTERVAL=1;WKST=MO;BYDAY=MO,WE;UNTIL=20240630T220000Z");

        Assert.IsTrue(CalendarEventHelper.RecurrencePatternsAreEqual(first, second, "RRULE"));
        Assert.IsTrue(CalendarEventHelper.RecurrencePatternsAreEqual(first, second, "EXRULE"));
        Assert.IsTrue(CalendarEventHelper.RecurrencePatternsAreEqual(first, defaults, "RRULE"));
        Assert.IsFalse(Equals(first.RecurrenceRule, second.RecurrenceRule));
    }

    /// <summary>
    /// Checks whether recurrence rules with another until, count, order of the days or a missing rule are different.
    /// </summary>
    [TestMethod]
    public void DifferentRecurrenceRulesAreDifferent()
    {
        var first = TestDataProvider.LoadEvent(Start, RecurrenceRule);

        Assert.IsFalse(CalendarEventHelper.RecurrencePatternsAreEqual(first, TestDataProvider.LoadEvent(Start, "RRULE:FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20240701T220000Z"), "RRULE"));
        Assert.IsFalse(CalendarEventHelper.RecurrencePatternsAreEqual(first, TestDataProvider.LoadEvent(Start, "RRULE:FREQ=WEEKLY;BYDAY=WE,MO;UNTIL=20240630T220000Z"), "RRULE"));
        Assert.IsFalse(CalendarEventHelper.RecurrencePatternsAreEqual(first, TestDataProvider.LoadEvent(Start, "RRULE:FREQ=WEEKLY;BYDAY=MO,WE;COUNT=10"), "RRULE"));
        Assert.IsFalse(CalendarEventHelper.RecurrencePatternsAreEqual(first, TestDataProvider.LoadEvent(Start), "RRULE"));
    }

    /// <summary>
    /// Checks whether copying attendees and attachments leaves the source untouched. The setters of Ical.Net 5 write
    /// parameters such as <c>RSVP=FALSE</c> or an empty <c>FMTTYPE</c> into the source, which is the event the service
    /// uploads afterwards.
    /// </summary>
    [TestMethod]
    public void CopyingAttendeesAndAttachmentsLeavesTheSourceUntouched()
    {
        var sourceCalendar = TestDataProvider.LoadCalendar(Start, "ATTENDEE;CN=Eva:mailto:eva@example.com", "ATTACH:https://example.com/doc.pdf");
        var source = sourceCalendar.Events.Single();
        var target = TestDataProvider.LoadEvent(Start, Attendee);
        var serializer = new CalendarSerializer();
        var before = serializer.SerializeToString(sourceCalendar);

        CalendarEventHelper.CopyProperty(source, target, "ATTENDEE");
        CalendarEventHelper.CopyProperty(source, target, "ATTACH");

        Assert.AreEqual(before, serializer.SerializeToString(sourceCalendar));
        Assert.IsTrue(CalendarEventHelper.AttendeesAreEqual(source.Attendees, target.Attendees));
        Assert.IsTrue(CalendarEventHelper.AttachmentsAreEqual(source.Attachments, target.Attachments));
        Assert.AreEqual("Eva", target.Attendees.Single().CommonName);
    }

    /// <summary>
    /// Checks whether the end can be copied to an event that has a duration and the other way round. The setters of
    /// Ical.Net 5 throw there.
    /// </summary>
    [TestMethod]
    public void EndAndDurationCanBeCopiedOverEachOther()
    {
        var withEnd = TestDataProvider.LoadEvent(Start, "DTEND;TZID=Europe/Berlin:20240115T120000");
        var withDuration = TestDataProvider.LoadEvent(Start, "DURATION:PT1H");

        CalendarEventHelper.CopyProperty(withEnd, withDuration, "DTEND");
        CalendarEventHelper.CopyProperty(withEnd, withDuration, "DURATION");

        Assert.AreEqual(withEnd.DtEnd, withDuration.DtEnd);
        Assert.IsNull(withDuration.Duration);
        Assert.AreEqual(CalendarEventHelper.GetDuration(withEnd), CalendarEventHelper.GetDuration(withDuration));
        var setterTarget = TestDataProvider.LoadEvent(Start, "DURATION:PT1H");
        Assert.ThrowsExactly<InvalidOperationException>(() => { setterTarget.DtEnd = withEnd.DtEnd; });
    }

    /// <summary>
    /// Checks whether every line of a property is copied and a property the source does not have is removed from the
    /// target.
    /// </summary>
    [TestMethod]
    public void EveryLineIsCopiedAndAMissingPropertyIsRemoved()
    {
        var source = TestDataProvider.LoadEvent(Start, "EXDATE;TZID=Europe/Berlin:20240117T100000", "EXDATE;TZID=Europe/Berlin:20240122T100000");
        var target = TestDataProvider.LoadEvent(Start, RecurrenceRule, "EXDATE;TZID=Europe/Berlin:20240117T100000,20240122T100000");

        CalendarEventHelper.CopyProperty(source, target, "EXDATE");
        CalendarEventHelper.CopyProperty(source, target, "RRULE");

        Assert.IsTrue(CalendarEventHelper.PeriodListsAreEqual(source, target, "EXDATE"));
        Assert.AreEqual(2, target.Properties.AllOf("EXDATE").Count());
        Assert.IsNull(target.RecurrenceRule);
        Assert.IsTrue(CalendarEventHelper.RecurrencePatternsAreEqual(source, target, "RRULE"));
    }
}
