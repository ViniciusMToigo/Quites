using System.Text.Json.Serialization;

namespace Quites.Domain.Expenses;

/// <summary>
/// How an expense is divided among the people taking part in it. In JSON it travels by name
/// ("Percentage"), so clients don't depend on the order of the values.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<SplitMethod>))]
public enum SplitMethod
{
    /// <summary>The same amount for everyone taking part.</summary>
    Equal,

    /// <summary>Each person's amount is given; they must add up to the expense.</summary>
    Exact,

    /// <summary>Each person's percentage is given; they must add up to 100.</summary>
    Percentage,

    /// <summary>Each person has a number of shares (a couple 2, a single person 1).</summary>
    Shares,
}
