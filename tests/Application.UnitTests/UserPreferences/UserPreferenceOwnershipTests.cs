#nullable enable
using Application.Common.Exceptions;
using Application.UserPreferences.Commands;
using Application.UserPreferences.Queries;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.UserPreferences;

/// <summary>
/// Unit tests ensuring user preferences are scoped to the user who owns them.
/// </summary>
public class UserPreferenceOwnershipTests
{
    /// <summary>
    /// Ensures a created record is owned by the current user.
    /// </summary>
    [Fact]
    public async Task Create_AssignsCurrentUserAsOwner()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var handler = new CreateUserPreferenceCommandHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new CreateUserPreferenceCommand { Key = "theme", Value = "dark" }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(owner.Id, (await context.UserPreferences.SingleAsync()).UserId);
    }

    /// <summary>
    /// Ensures create is rejected when there is no current user.
    /// </summary>
    [Fact]
    public async Task Create_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreateUserPreferenceCommandHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new CreateUserPreferenceCommand { Key = "theme", Value = "dark" }, CancellationToken.None));
        Assert.Empty(await context.UserPreferences.ToListAsync());
    }

    /// <summary>
    /// Ensures the me query returns only the current user's records.
    /// </summary>
    [Fact]
    public async Task GetMy_ReturnsOnlyCurrentUserRecords()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var mine = await AddRecordAsync(context, owner.Id);
        await AddRecordAsync(context, other.Id);
        var handler = new GetMyUserPreferencesQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetMyUserPreferencesQuery(), CancellationToken.None);

        Assert.Equal(1, result.Data!.TotalCount);
        Assert.Equal(mine.Id, Assert.Single(result.Data.Items!).Id);
    }

    /// <summary>
    /// Ensures another user's record cannot be read.
    /// </summary>
    [Fact]
    public async Task GetById_OtherUsersRecord_ThrowsNotFound()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var record = await AddRecordAsync(context, owner.Id);
        var handler = new GetUserPreferenceByIdQueryHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetUserPreferenceByIdQuery { Id = record.Id }, CancellationToken.None));
    }

    /// <summary>
    /// Ensures the owner can read their own record.
    /// </summary>
    [Fact]
    public async Task GetById_OwnRecord_ReturnsRecord()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var record = await AddRecordAsync(context, owner.Id);
        var handler = new GetUserPreferenceByIdQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetUserPreferenceByIdQuery { Id = record.Id }, CancellationToken.None);

        Assert.Equal(record.Id, result.Data?.Id);
    }

    /// <summary>
    /// Ensures another user's record cannot be updated and stays unchanged.
    /// </summary>
    [Fact]
    public async Task Update_OtherUsersRecord_ThrowsNotFoundAndLeavesRecordUnchanged()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var record = await AddRecordAsync(context, owner.Id);
        var handler = new UpdateUserPreferenceCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateUserPreferenceCommand { Id = record.Id, Value = "Hijacked" }, CancellationToken.None));

        var stored = await context.UserPreferences.AsNoTracking().SingleAsync(x => x.Id == record.Id);
        Assert.Equal("Original", stored.Value);
    }

    /// <summary>
    /// Ensures another user's record cannot be deleted.
    /// </summary>
    [Fact]
    public async Task Delete_OtherUsersRecord_ThrowsNotFoundAndKeepsRecord()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var record = await AddRecordAsync(context, owner.Id);
        var handler = new DeleteUserPreferenceCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteUserPreferenceCommand { Id = record.Id }, CancellationToken.None));
        Assert.True(await context.UserPreferences.AnyAsync(x => x.Id == record.Id));
    }

    private static async Task<UserPreference> AddRecordAsync(TestApplicationDbContext context, Guid userId)
    {
        var record = new UserPreference { Id = Guid.NewGuid(), UserId = userId, Key = "theme", Value = "Original" };
        context.UserPreferences.Add(record);
        await context.SaveChangesAsync();
        return record;
    }

    private static async Task<User> AddUserAsync(TestApplicationDbContext context)
    {
        var unique = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = $"user-{unique}",
            NormalizedUsername = $"USER-{unique}".ToUpperInvariant(),
            Email = $"user-{unique}@example.com",
            NormalizedEmail = $"USER-{unique}@EXAMPLE.COM",
            PasswordHash = "hashed"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }
}
