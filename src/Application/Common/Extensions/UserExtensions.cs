#nullable enable
using Application.Common.Interfaces;

namespace Application.Common.Extensions;

/// <summary>
/// Provides helpers for resolving the authenticated caller from <see cref="IUser"/>.
/// </summary>
public static class UserExtensions
{
    /// <summary>
    /// Gets the authenticated caller's user identifier.
    /// </summary>
    /// <param name="user">The current user.</param>
    /// <returns>The caller's user identifier.</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when there is no authenticated caller.</exception>
    public static Guid RequireUserId(this IUser user)
        => user.UserId ?? throw new UnauthorizedAccessException();
}
