#nullable enable
using Application.Common.Extensions;
using Application.UnitTests.TestInfrastructure;

namespace Application.UnitTests.Common;

/// <summary>
/// Unit tests for <see cref="UserExtensions"/>.
/// </summary>
public class UserExtensionsTests
{
    /// <summary>
    /// Ensures the caller's identifier is returned when present.
    /// </summary>
    [Fact]
    public void RequireUserId_WithCurrentUser_ReturnsId()
    {
        var userId = Guid.NewGuid();

        Assert.Equal(userId, new TestUser { UserId = userId }.RequireUserId());
    }

    /// <summary>
    /// Ensures a missing caller is rejected as unauthorized.
    /// </summary>
    [Fact]
    public void RequireUserId_WithoutCurrentUser_ThrowsUnauthorized()
    {
        Assert.Throws<UnauthorizedAccessException>(() => new TestUser().RequireUserId());
    }
}
