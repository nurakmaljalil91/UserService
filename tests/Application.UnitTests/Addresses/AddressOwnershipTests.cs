#nullable enable
using Application.Common.Exceptions;
using Application.Addresses.Commands;
using Application.Addresses.Queries;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.Addresses;

/// <summary>
/// Unit tests ensuring addresses are scoped to the user who owns them.
/// </summary>
public class AddressOwnershipTests
{
    /// <summary>
    /// Ensures a created record is owned by the current user.
    /// </summary>
    [Fact]
    public async Task Create_AssignsCurrentUserAsOwner()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var handler = new CreateAddressCommandHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new CreateAddressCommand { Line1 = "1 Owner Street", City = "Kuala Lumpur" }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(owner.Id, (await context.Addresses.SingleAsync()).UserId);
    }

    /// <summary>
    /// Ensures create is rejected when there is no current user.
    /// </summary>
    [Fact]
    public async Task Create_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreateAddressCommandHandler(context, new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new CreateAddressCommand { Line1 = "1 Owner Street", City = "Kuala Lumpur" }, CancellationToken.None));
        Assert.Empty(await context.Addresses.ToListAsync());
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
        var handler = new GetMyAddressesQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetMyAddressesQuery(), CancellationToken.None);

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
        var handler = new GetAddressByIdQueryHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetAddressByIdQuery { Id = record.Id }, CancellationToken.None));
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
        var handler = new GetAddressByIdQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetAddressByIdQuery { Id = record.Id }, CancellationToken.None);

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
        var handler = new UpdateAddressCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateAddressCommand { Id = record.Id, City = "Hijacked" }, CancellationToken.None));

        var stored = await context.Addresses.AsNoTracking().SingleAsync(x => x.Id == record.Id);
        Assert.Equal("Original", stored.City);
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
        var handler = new DeleteAddressCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteAddressCommand { Id = record.Id }, CancellationToken.None));
        Assert.True(await context.Addresses.AnyAsync(x => x.Id == record.Id));
    }

    private static async Task<Address> AddRecordAsync(TestApplicationDbContext context, Guid userId)
    {
        var record = new Address { Id = Guid.NewGuid(), UserId = userId, Line1 = "1 Owner Street", City = "Original" };
        context.Addresses.Add(record);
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
