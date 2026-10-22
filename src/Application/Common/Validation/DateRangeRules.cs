#nullable enable
using Application.Common.Exceptions;
using FluentValidation.Results;
using NodaTime;
using NodaTime.Text;

namespace Application.Common.Validation;

/// <summary>
/// Shared rules for records that span a start and an optional end date.
/// </summary>
public static class DateRangeRules
{
    /// <summary>
    /// The message reported when an end date falls before its start date.
    /// </summary>
    public const string EndBeforeStartMessage = "End date must not be earlier than start date.";

    private static readonly LocalDatePattern DatePattern = LocalDatePattern.CreateWithInvariantCulture("yyyy-MM-dd");

    /// <summary>
    /// Determines whether two <c>yyyy-MM-dd</c> date strings form a valid range.
    /// Missing or unparseable values are left to the field-level format rules and are treated as valid here.
    /// </summary>
    /// <param name="startDate">The start date string.</param>
    /// <param name="endDate">The end date string.</param>
    /// <returns><c>true</c> unless both dates parse and the end date is before the start date.</returns>
    public static bool IsEndOnOrAfterStart(string? startDate, string? endDate)
    {
        if (string.IsNullOrWhiteSpace(startDate) || string.IsNullOrWhiteSpace(endDate))
        {
            return true;
        }

        var start = DatePattern.Parse(startDate);
        var end = DatePattern.Parse(endDate);

        return !start.Success || !end.Success || end.Value >= start.Value;
    }

    /// <summary>
    /// Throws a <see cref="ValidationException"/> when both dates are set and the end date is before the start date.
    /// </summary>
    /// <param name="startDate">The start date.</param>
    /// <param name="endDate">The end date.</param>
    public static void EnsureEndOnOrAfterStart(LocalDate? startDate, LocalDate? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
        {
            throw new ValidationException(new[] { new ValidationFailure("EndDate", EndBeforeStartMessage) });
        }
    }
}
