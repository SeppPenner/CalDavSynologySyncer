// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CalDateTimeExtensions.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that contains extension methods for the CalDateTime type.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace CalDavSynologySyncer.Extensions;

/// <summary>
/// A class that contains extension methods for the CalDateTime type.
/// </summary>
public static class CalDateTimeExtensions
{
    /// <summary>
    /// Converts the <see cref="CalDateTime"/> into a <see cref="DateTimeOffset"/> the way the property
    /// <c>AsDateTimeOffset</c> of Ical.Net 4 did, Ical.Net 5 removed it. A floating value, which is a date time
    /// without a time zone or a date, is taken as local time of the machine. A value with a time zone gets the
    /// offset of that time zone, a time that does not exist there is moved forward and an unknown time zone falls
    /// back to the time zone of the machine. <see cref="CalDateTime.AsUtc"/> of Ical.Net 5 is no replacement, it
    /// takes a floating value as UTC and throws on an unknown time zone.
    /// </summary>
    /// <param name="value">The calendar date time.</param>
    /// <returns>The <see cref="DateTimeOffset"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the value is <c>null</c>.</exception>
    public static DateTimeOffset ToDateTimeOffset([NotNull] this CalDateTime? value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.IsFloating)
        {
            // The value is of the kind unspecified, so the constructor applies the offset of the local time zone.
            return new DateTimeOffset(value.Value);
        }

        var zone = DefaultTimeZoneResolver.GetZone(value.TzId) ?? DateTimeZoneProviders.Tzdb.GetSystemDefault();
        return LocalDateTime.FromDateTime(value.Value).InZoneLeniently(zone).ToDateTimeOffset();
    }
}
