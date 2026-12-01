#nullable enable
using Application.Common.Exceptions;
using Application.Languages.Commands;
using Application.Languages.Queries;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.Languages;

/// <summary>
/// Unit tests ensuring languages are scoped to the user who owns them.
/// </summary>
public class LanguageOwnershipTests
{
    /// <summary>
    /// Ensures a created record is owned by the current user.
    /// </summary>
    [Fact]
    public async Task Create_AssignsCurrentUserAsOwner()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var handler = new CreateLanguageCommandHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new CreateLanguageCommand { Name = "Malay", Level = "Native" }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(owner.Id, (await context.Languages.SingleAsync()).UserId);
    }

    /// <summary>
    /// Ensures create is rejected when there is no current user.
    /// </summary>
    [Fact]
    public async Task Create_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreateLanguageCommandHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new CreateLanguageCommand { Name = "Malay", Level = "Native" }, CancellationToken.None));
        Assert.Empty(await context.Languages.ToListAsync());
    }

    /// <summary>
    /// Ensures the list contains only the current user's records.
    /// </summary>
    [Fact]
    public async Task List_ReturnsOnlyCurrentUserRecords()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var mine = await AddRecordAsync(context, owner.Id);
        await AddRecordAsync(context, other.Id);
        var handler = new GetLanguagesQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetLanguagesQuery(), CancellationToken.None);

        Assert.Equal(1, result.Data!.TotalCount);
        Assert.Equal(mine.Id, Assert.Single(result.Data.Items!).Id);
    }

    /// <summary>
    /// Ensures the me route returns only the current user's records.
    /// </summary>
    [Fact]
    public async Task GetMy_ReturnsOnlyCurrentUserRecords()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var mine = await AddRecordAsync(context, owner.Id);
        await AddRecordAsync(context, other.Id);
        var handler = new GetMyLanguagesQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetMyLanguagesQuery(), CancellationToken.None);

        Assert.Equal(1, result.Data!.TotalCount);
        Assert.Equal(mine.Id, Assert.Single(result.Data.Items!).Id);
    }

    /// <summary>
    /// Ensures the me route rejects a missing current user.
    /// </summary>
    [Fact]
    public async Task GetMy_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new GetMyLanguagesQueryHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new GetMyLanguagesQuery(), CancellationToken.None));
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
        var handler = new GetLanguageByIdQueryHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetLanguageByIdQuery { Id = record.Id }, CancellationToken.None));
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
        var handler = new GetLanguageByIdQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetLanguageByIdQuery { Id = record.Id }, CancellationToken.None);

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
        var handler = new UpdateLanguageCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateLanguageCommand { Id = record.Id, Name = "Hijacked" }, CancellationToken.None));

        var stored = await context.Languages.AsNoTracking().SingleAsync(x => x.Id == record.Id);
        Assert.Equal("Original", stored.Name);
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
        var handler = new DeleteLanguageCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteLanguageCommand { Id = record.Id }, CancellationToken.None));
        Assert.True(await context.Languages.AnyAsync(x => x.Id == record.Id));
    }

    private static async Task<Language> AddRecordAsync(TestApplicationDbContext context, Guid userId)
    {
        var record = new Language { Id = Guid.NewGuid(), UserId = userId, Name = "Original", Level = "Native" };
        context.Languages.Add(record);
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
