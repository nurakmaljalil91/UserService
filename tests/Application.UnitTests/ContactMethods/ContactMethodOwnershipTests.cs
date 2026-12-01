#nullable enable
using Application.Common.Exceptions;
using Application.ContactMethods.Commands;
using Application.ContactMethods.Queries;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.ContactMethods;

/// <summary>
/// Unit tests ensuring contact methods are scoped to the user who owns them.
/// </summary>
public class ContactMethodOwnershipTests
{
    /// <summary>
    /// Ensures a created record is owned by the current user.
    /// </summary>
    [Fact]
    public async Task Create_AssignsCurrentUserAsOwner()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var handler = new CreateContactMethodCommandHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new CreateContactMethodCommand { Type = "email", Value = "owner@example.com" }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(owner.Id, (await context.ContactMethods.SingleAsync()).UserId);
    }

    /// <summary>
    /// Ensures create is rejected when there is no current user.
    /// </summary>
    [Fact]
    public async Task Create_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreateContactMethodCommandHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new CreateContactMethodCommand { Type = "email", Value = "owner@example.com" }, CancellationToken.None));
        Assert.Empty(await context.ContactMethods.ToListAsync());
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
        var handler = new GetContactMethodsQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetContactMethodsQuery(), CancellationToken.None);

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
        var handler = new GetMyContactMethodsQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetMyContactMethodsQuery(), CancellationToken.None);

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
        var handler = new GetMyContactMethodsQueryHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new GetMyContactMethodsQuery(), CancellationToken.None));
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
        var handler = new GetContactMethodByIdQueryHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetContactMethodByIdQuery { Id = record.Id }, CancellationToken.None));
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
        var handler = new GetContactMethodByIdQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetContactMethodByIdQuery { Id = record.Id }, CancellationToken.None);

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
        var handler = new UpdateContactMethodCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateContactMethodCommand { Id = record.Id, Value = "Hijacked" }, CancellationToken.None));

        var stored = await context.ContactMethods.AsNoTracking().SingleAsync(x => x.Id == record.Id);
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
        var handler = new DeleteContactMethodCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteContactMethodCommand { Id = record.Id }, CancellationToken.None));
        Assert.True(await context.ContactMethods.AnyAsync(x => x.Id == record.Id));
    }

    private static async Task<ContactMethod> AddRecordAsync(TestApplicationDbContext context, Guid userId)
    {
        var record = new ContactMethod { Id = Guid.NewGuid(), UserId = userId, Type = "email", Value = "Original", NormalizedValue = "ORIGINAL" };
        context.ContactMethods.Add(record);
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
