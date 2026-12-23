// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CalendarEventHelper.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that contains helper methods to compare and copy the values of calendar events.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace CalDavSynologySyncer.Helpers;

/// <summary>
/// A class that contains helper methods to compare and copy the values of calendar events. The update check of the
/// service was written against Ical.Net 4, whose data types compared their values. Ical.Net 5 dropped the value
/// equality of attachments, attendees and recurrence rules, no longer calculates a missing end or duration of an
/// event, compares dates differently and has no usable setters for some properties anymore. The methods here keep
/// the behaviour of Ical.Net 4, so an unchanged event is still not written again and a changed one still is.
/// </summary>
public static class CalendarEventHelper
{
    /// <summary>
    /// Checks whether two lists of attachments are equal in the way Ical.Net 4 compared them: same order, same uri,
    /// same encoding and, if the attachment of the first list carries inline data, the same data.
    /// </summary>
    /// <param name="first">The first list.</param>
    /// <param name="second">The second list.</param>
    /// <returns>A value indicating whether the lists are equal or not.</returns>
    public static bool AttachmentsAreEqual(IList<Attachment> first, IList<Attachment> second)
    {
        return SequenceIsEqual(first, second, AttachmentIsEqual);
    }

    /// <summary>
    /// Checks whether two lists of attendees are equal in the way Ical.Net 4 compared them: same order and per
    /// attendee the same address, common name, type, participation status (the three ignoring the case), role, RSVP,
    /// sent by, members and delegates. Other parameters are not compared.
    /// </summary>
    /// <param name="first">The first list.</param>
    /// <param name="second">The second list.</param>
    /// <returns>A value indicating whether the lists are equal or not.</returns>
    public static bool AttendeesAreEqual(IList<Attendee> first, IList<Attendee> second)
    {
        return SequenceIsEqual(first, second, AttendeeIsEqual);
    }

    /// <summary>
    /// Copies a property from one event to another. The target shares the values of the source afterwards, like it
    /// did with the setters of Ical.Net 4, and every line of the property is taken over. The setters of Ical.Net 5
    /// are no replacement: there is none for <c>EXDATE</c> and <c>RDATE</c>, the ones for <c>RRULE</c> and
    /// <c>EXRULE</c> are obsolete, <c>DTEND</c> and <c>DURATION</c> refuse a value while the other one is set, and
    /// the ones for attachments and attendees copy the values in a way that writes parameters into the property of
    /// the source, which would change the event that is uploaded afterwards.
    /// </summary>
    /// <param name="source">The event to copy from.</param>
    /// <param name="target">The event to copy to.</param>
    /// <param name="propertyName">The name of the property.</param>
    public static void CopyProperty(CalendarEvent source, CalendarEvent target, string propertyName)
    {
        target.Properties.Remove(propertyName);

        foreach (var sourceProperty in source.Properties.AllOf(propertyName).ToList())
        {
            var targetProperty = new CalendarProperty(propertyName);

            foreach (var value in sourceProperty.Values)
            {
                targetProperty.AddValue(value);
            }

            target.Properties.Add(targetProperty);
        }
    }

    /// <summary>
    /// Gets the duration of an event the way Ical.Net 4 read it. Ical.Net 4 read the duration as
    /// <see cref="TimeSpan"/>, so one day equals 24 hours, and calculated a missing one out of the start and the end
    /// when it loaded the event. An event without duration and without start or end has a duration of zero.
    /// </summary>
    /// <param name="calendarEvent">The calendar event.</param>
    /// <returns>The duration as <see cref="TimeSpan"/>.</returns>
    public static TimeSpan GetDuration(CalendarEvent calendarEvent)
    {
        var duration = ToTimeSpan(calendarEvent.Duration);

        if (duration != TimeSpan.Zero || calendarEvent.DtStart is null || calendarEvent.DtEnd is null)
        {
            return duration;
        }

        return calendarEvent.DtEnd.ToDateTimeOffset() - calendarEvent.DtStart.ToDateTimeOffset();
    }

    /// <summary>
    /// Gets the end of an event the way Ical.Net 4 read it. Ical.Net 4 calculated a missing end out of the start and
    /// the duration when it loaded the event, Ical.Net 5 leaves it empty. The duration is added on the clock, in the
    /// time zone of the start.
    /// </summary>
    /// <param name="calendarEvent">The calendar event.</param>
    /// <returns>The end as <see cref="CalDateTime"/> or <c>null</c> if the event has none.</returns>
    public static CalDateTime? GetEnd(CalendarEvent calendarEvent)
    {
        if (calendarEvent.DtEnd is not null)
        {
            return calendarEvent.DtEnd;
        }

        var duration = ToTimeSpan(calendarEvent.Duration);

        if (calendarEvent.DtStart is null || duration == TimeSpan.Zero)
        {
            return null;
        }

        return AddOnTheClock(calendarEvent.DtStart, duration);
    }

    /// <summary>
    /// Checks whether the date lists of a property, <c>EXDATE</c> or <c>RDATE</c>, of two events are equal in the way
    /// Ical.Net 4 compared them. Every line of the property is one list, the lists are compared in their order and
    /// the dates inside of a list in any order. Two dates are equal if they have the same value and the same time
    /// zone.
    /// </summary>
    /// <param name="first">The first event.</param>
    /// <param name="second">The second event.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>A value indicating whether the date lists are equal or not.</returns>
    public static bool PeriodListsAreEqual(CalendarEvent first, CalendarEvent second, string propertyName)
    {
        // Ical.Net keeps every line as a list of periods, the type of these lists is internal, the interface is not.
        var firstLists = first.Properties.GetMany<IList<Period>>(propertyName);
        var secondLists = second.Properties.GetMany<IList<Period>>(propertyName);
        return SequenceIsEqual(firstLists, secondLists, PeriodListIsEqual);
    }

    /// <summary>
    /// Checks whether the recurrence rules of a property, <c>RRULE</c> or <c>EXRULE</c>, of two events are equal in
    /// the way Ical.Net 4 compared them: same order and per rule the same frequency, interval, until, count, first day
    /// of the week and the same lists of the by parts in the same order.
    /// </summary>
    /// <param name="first">The first event.</param>
    /// <param name="second">The second event.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>A value indicating whether the recurrence rules are equal or not.</returns>
    public static bool RecurrencePatternsAreEqual(CalendarEvent first, CalendarEvent second, string propertyName)
    {
        // The obsolete properties RecurrenceRules and ExceptionRules of Ical.Net 5 read the values the same way.
        var firstPatterns = first.Properties.GetMany<RecurrencePattern>(propertyName);
        var secondPatterns = second.Properties.GetMany<RecurrencePattern>(propertyName);
        return SequenceIsEqual(firstPatterns, secondPatterns, RecurrencePatternIsEqual);
    }

    /// <summary>
    /// Adds a time span to a calendar date time on the clock, the way Ical.Net 4 did it. The time zone and whether the
    /// value has a time are kept.
    /// </summary>
    /// <param name="value">The calendar date time.</param>
    /// <param name="timeSpan">The time span.</param>
    /// <returns>The new <see cref="CalDateTime"/>.</returns>
    private static CalDateTime AddOnTheClock(CalDateTime value, TimeSpan timeSpan)
    {
        return new CalDateTime(value.Value.Add(timeSpan), value.TzId, value.HasTime);
    }

    /// <summary>
    /// Checks whether two attachments are equal in the way Ical.Net 4 compared them.
    /// </summary>
    /// <param name="first">The first attachment.</param>
    /// <param name="second">The second attachment.</param>
    /// <returns>A value indicating whether the attachments are equal or not.</returns>
    private static bool AttachmentIsEqual(Attachment first, Attachment second)
    {
        if (first.GetType() != second.GetType())
        {
            return false;
        }

        var uriAndEncodingAreEqual = Equals(first.Uri, second.Uri) && first.ValueEncoding.Equals(second.ValueEncoding);

        // Ical.Net 4 only looked at the data of the second attachment if the first one had data. If only the first one
        // had data, Ical.Net 4 threw, here that counts as a difference.
        if (first.Data is null)
        {
            return uriAndEncodingAreEqual;
        }

        return uriAndEncodingAreEqual && second.Data is not null && first.Data.SequenceEqual(second.Data);
    }

    /// <summary>
    /// Checks whether two attendees are equal in the way Ical.Net 4 compared them. Both versions read the directory
    /// entry out of the <c>SENT-BY</c> parameter, so <c>DIR</c> is not compared.
    /// </summary>
    /// <param name="first">The first attendee.</param>
    /// <param name="second">The second attendee.</param>
    /// <returns>A value indicating whether the attendees are equal or not.</returns>
    private static bool AttendeeIsEqual(Attendee first, Attendee second)
    {
        return first.GetType() == second.GetType()
            && Equals(first.SentBy, second.SentBy)
            && string.Equals(first.CommonName, second.CommonName, StringComparison.OrdinalIgnoreCase)
            && Equals(first.DirectoryEntry, second.DirectoryEntry)
            && string.Equals(first.Type, second.Type, StringComparison.OrdinalIgnoreCase)
            && string.Equals(first.Role, second.Role, StringComparison.Ordinal)
            && string.Equals(first.ParticipationStatus, second.ParticipationStatus, StringComparison.OrdinalIgnoreCase)
            && first.Rsvp == second.Rsvp
            && Equals(first.Value, second.Value)
            && first.Members.SequenceEqual(second.Members)
            && first.DelegatedTo.SequenceEqual(second.DelegatedTo)
            && first.DelegatedFrom.SequenceEqual(second.DelegatedFrom);
    }

    /// <summary>
    /// Checks whether two calendar date times are equal in the way Ical.Net 4 compared them: same value and same time
    /// zone, ignoring the case. Unlike Ical.Net 5, Ical.Net 4 did not compare whether the value has a time.
    /// </summary>
    /// <param name="first">The first calendar date time.</param>
    /// <param name="second">The second calendar date time.</param>
    /// <returns>A value indicating whether the calendar date times are equal or not.</returns>
    private static bool CalDateTimeIsEqual(CalDateTime? first, CalDateTime? second)
    {
        if (first is null || second is null)
        {
            return first is null && second is null;
        }

        return first.Value == second.Value && string.Equals(first.TzId, second.TzId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the duration of a period the way Ical.Net 4 stored it: the given duration, the distance between start
    /// and end or zero for a single date.
    /// </summary>
    /// <param name="period">The period.</param>
    /// <returns>The duration as <see cref="TimeSpan"/>.</returns>
    private static TimeSpan GetPeriodDuration(Period period)
    {
        if (period.Duration is not null)
        {
            return period.Duration.Value.ToTimeSpanUnspecified();
        }

        return period.EndTime is null ? TimeSpan.Zero : period.EndTime.ToDateTimeOffset() - period.StartTime.ToDateTimeOffset();
    }

    /// <summary>
    /// Gets the end of a period the way Ical.Net 4 stored it: the given end, the start plus the duration on the clock
    /// or <c>null</c> for a single date.
    /// </summary>
    /// <param name="period">The period.</param>
    /// <returns>The end as <see cref="CalDateTime"/> or <c>null</c> if the period has none.</returns>
    private static CalDateTime? GetPeriodEnd(Period period)
    {
        if (period.EndTime is not null)
        {
            return period.EndTime;
        }

        var duration = ToTimeSpan(period.Duration);

        if (duration == TimeSpan.Zero)
        {
            return null;
        }

        return AddOnTheClock(period.StartTime, duration);
    }

    /// <summary>
    /// Checks whether two periods are equal in the way Ical.Net 4 compared them: same start, same end and same
    /// duration.
    /// </summary>
    /// <param name="first">The first period.</param>
    /// <param name="second">The second period.</param>
    /// <returns>A value indicating whether the periods are equal or not.</returns>
    private static bool PeriodIsEqual(Period first, Period second)
    {
        return first.GetType() == second.GetType()
            && CalDateTimeIsEqual(first.StartTime, second.StartTime)
            && CalDateTimeIsEqual(GetPeriodEnd(first), GetPeriodEnd(second))
            && GetPeriodDuration(first) == GetPeriodDuration(second);
    }

    /// <summary>
    /// Checks whether two lists of periods are equal in the way Ical.Net 4 compared them. The periods are sorted by
    /// their start first, so the order inside of the list does not matter.
    /// </summary>
    /// <param name="first">The first list.</param>
    /// <param name="second">The second list.</param>
    /// <returns>A value indicating whether the lists are equal or not.</returns>
    private static bool PeriodListIsEqual(IList<Period> first, IList<Period> second)
    {
        return SequenceIsEqual(SortByStart(first), SortByStart(second), PeriodIsEqual);
    }

    /// <summary>
    /// Checks whether two recurrence patterns are equal in the way Ical.Net 4 compared them. Ical.Net 4 also compared
    /// the restriction type and the evaluation mode, both came from the calendar and are the same for every loaded
    /// calendar, Ical.Net 5 does not have them anymore.
    /// </summary>
    /// <param name="first">The first recurrence pattern.</param>
    /// <param name="second">The second recurrence pattern.</param>
    /// <returns>A value indicating whether the recurrence patterns are equal or not.</returns>
    private static bool RecurrencePatternIsEqual(RecurrencePattern first, RecurrencePattern second)
    {
        // Ical.Net 4 kept the until as the value of the date time without its time zone and used the minimum value
        // if there was none.
        var firstUntil = first.Until?.Value ?? DateTime.MinValue;
        var secondUntil = second.Until?.Value ?? DateTime.MinValue;

        return first.GetType() == second.GetType()
            && first.Interval == second.Interval
            && first.Frequency == second.Frequency
            && firstUntil == secondUntil
            && first.Count == second.Count
            && first.FirstDayOfWeek == second.FirstDayOfWeek
            && first.BySecond.SequenceEqual(second.BySecond)
            && first.ByMinute.SequenceEqual(second.ByMinute)
            && first.ByHour.SequenceEqual(second.ByHour)
            && first.ByDay.SequenceEqual(second.ByDay)
            && first.ByMonthDay.SequenceEqual(second.ByMonthDay)
            && first.ByYearDay.SequenceEqual(second.ByYearDay)
            && first.ByWeekNo.SequenceEqual(second.ByWeekNo)
            && first.ByMonth.SequenceEqual(second.ByMonth)
            && first.BySetPosition.SequenceEqual(second.BySetPosition);
    }

    /// <summary>
    /// Checks whether two sequences have the same length and pairwise equal elements, in the way
    /// <see cref="Enumerable.SequenceEqual{TSource}(IEnumerable{TSource}, IEnumerable{TSource})"/> compared the values
    /// with their Equals method in Ical.Net 4.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="first">The first sequence.</param>
    /// <param name="second">The second sequence.</param>
    /// <param name="isEqual">The function that compares two elements that are not <c>null</c>.</param>
    /// <returns>A value indicating whether the sequences are equal or not.</returns>
    private static bool SequenceIsEqual<T>(IEnumerable<T> first, IEnumerable<T> second, Func<T, T, bool> isEqual) where T : class
    {
        var firstList = first.ToList();
        var secondList = second.ToList();

        if (firstList.Count != secondList.Count)
        {
            return false;
        }

        for (var index = 0; index < firstList.Count; index++)
        {
            var firstElement = firstList[index];
            var secondElement = secondList[index];

            if (ReferenceEquals(firstElement, secondElement))
            {
                continue;
            }

            if (firstElement is null || secondElement is null || !isEqual(firstElement, secondElement))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Sorts periods by their start. Periods that start at the same moment are sorted by their time zone and their
    /// value, so equal lists end up in the same order.
    /// </summary>
    /// <param name="periods">The periods.</param>
    /// <returns>The sorted periods as <see cref="IEnumerable{T}"/> of <see cref="Period"/>.</returns>
    private static IEnumerable<Period> SortByStart(IEnumerable<Period> periods)
    {
        return periods
            .OrderBy(p => p.StartTime.ToDateTimeOffset())
            .ThenBy(p => p.StartTime.TzId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.StartTime.Value);
    }

    /// <summary>
    /// Converts a duration into a <see cref="TimeSpan"/> the way Ical.Net 4 read it, a missing duration is zero.
    /// </summary>
    /// <param name="duration">The duration.</param>
    /// <returns>The duration as <see cref="TimeSpan"/>.</returns>
    private static TimeSpan ToTimeSpan(Duration? duration)
    {
        return duration?.ToTimeSpanUnspecified() ?? TimeSpan.Zero;
    }
}
