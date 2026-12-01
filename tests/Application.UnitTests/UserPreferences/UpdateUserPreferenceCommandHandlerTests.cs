#nullable enable
using Application.Common.Exceptions;
using Application.UserPreferences.Commands;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.UserPreferences;

/// <summary>
/// Unit tests for <see cref="UpdateUserPreferenceCommandHandler"/>.
/// </summary>
public class UpdateUserPreferenceCommandHandlerTests
{
    /// <summary>
    /// Ensures the handler throws when the user preference does not exist.
    /// </summary>
    [Fact]
    public async Task Handle_WhenPreferenceMissing_ThrowsNotFoundException()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = Guid.NewGuid() });

        var command = new UpdateUserPreferenceCommand
        {
            Id = Guid.NewGuid(),
            Key = "ui.theme"
        };

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    /// <summary>
    /// Ensures the handler returns a failure response when the key already exists for the user.
    /// </summary>
    [Fact]
    public async Task Handle_WhenKeyExists_ReturnsFailure()
    {
        await using var context = TestDbContextFactory.Create();
        var user = CreateUser();
        var existing = new UserPreference { UserId = user.Id, Key = "ui.theme", Value = "dark" };
        var duplicate = new UserPreference { UserId = user.Id, Key = "ui.locale", Value = "en" };
        context.Users.Add(user);
        context.UserPreferences.AddRange(existing, duplicate);
        await context.SaveChangesAsync();

        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = user.Id });

        var result = await handler.Handle(new UpdateUserPreferenceCommand
        {
            Id = existing.Id,
            Key = "ui.locale"
        }, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("User preference key already exists.", result.Message);
    }

    /// <summary>
    /// Ensures the handler updates the user preference when the request is valid.
    /// </summary>
    [Fact]
    public async Task Handle_UpdatesUserPreference_WhenValid()
    {
        await using var context = TestDbContextFactory.Create();
        var user = CreateUser();
        var preference = new UserPreference { UserId = user.Id, Key = "ui.theme", Value = "dark" };
        context.Users.Add(user);
        context.UserPreferences.Add(preference);
        await context.SaveChangesAsync();

        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = user.Id });

        var result = await handler.Handle(new UpdateUserPreferenceCommand
        {
            Id = preference.Id,
            Key = "ui.locale",
            Value = " en-US "
        }, CancellationToken.None);

        Assert.True(result.Success);

        var updated = await context.UserPreferences.SingleAsync(p => p.Id == preference.Id);
        Assert.Equal("ui.locale", updated.Key);
        Assert.Equal("en-US", updated.Value);
    }

    /// <summary>
    /// Ensures the handler rejects an invalid value for an existing time zone preference.
    /// </summary>
    [Fact]
    public async Task Handle_WhenTimeZoneValueInvalid_ThrowsValidationException()
    {
        await using var context = TestDbContextFactory.Create();
        var user = CreateUser();
        var preference = new UserPreference { UserId = user.Id, Key = "timezone", Value = "Asia/Kuala_Lumpur" };
        context.Users.Add(user);
        context.UserPreferences.Add(preference);
        await context.SaveChangesAsync();

        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = user.Id });

        var exception = await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new UpdateUserPreferenceCommand
        {
            Id = preference.Id,
            Value = "UTC+7"
        }, CancellationToken.None));

        Assert.True(exception.Errors.ContainsKey(nameof(UpdateUserPreferenceCommand.Value)));
    }

    /// <summary>
    /// Ensures the handler rejects renaming a preference to the time zone key when its value is not a time zone.
    /// </summary>
    [Fact]
    public async Task Handle_WhenRenamedToTimeZoneWithInvalidValue_ThrowsValidationException()
    {
        await using var context = TestDbContextFactory.Create();
        var user = CreateUser();
        var preference = new UserPreference { UserId = user.Id, Key = "ui.theme", Value = "dark" };
        context.Users.Add(user);
        context.UserPreferences.Add(preference);
        await context.SaveChangesAsync();

        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = user.Id });

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new UpdateUserPreferenceCommand
        {
            Id = preference.Id,
            Key = "timezone"
        }, CancellationToken.None));
    }

    /// <summary>
    /// Ensures the handler accepts a valid IANA time zone value.
    /// </summary>
    [Fact]
    public async Task Handle_WhenTimeZoneValueValid_UpdatesPreference()
    {
        await using var context = TestDbContextFactory.Create();
        var user = CreateUser();
        var preference = new UserPreference { UserId = user.Id, Key = "timezone", Value = "UTC" };
        context.Users.Add(user);
        context.UserPreferences.Add(preference);
        await context.SaveChangesAsync();

        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = user.Id });

        var result = await handler.Handle(new UpdateUserPreferenceCommand
        {
            Id = preference.Id,
            Value = "Asia/Singapore"
        }, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("Asia/Singapore", (await context.UserPreferences.SingleAsync(p => p.Id == preference.Id)).Value);
    }

    /// <summary>
    /// Creates a valid user entity for test scenarios.
    /// </summary>
    /// <returns>A configured <see cref="User"/> entity.</returns>
    private static User CreateUser()
    {
        var unique = Guid.NewGuid().ToString("N");
        return new User
        {
            Id = Guid.NewGuid(),
            Username = $"user-{unique}",
            NormalizedUsername = $"USER-{unique}".ToUpperInvariant(),
            Email = $"user-{unique}@example.com",
            NormalizedEmail = $"USER-{unique}@EXAMPLE.COM",
            PasswordHash = "hashed",
            EmailConfirm = false,
            PhoneNumberConfirm = false,
            TwoFactorEnabled = false,
            AccessFailedCount = 0,
            IsLocked = false,
            IsDeleted = false
        };
    }
}
