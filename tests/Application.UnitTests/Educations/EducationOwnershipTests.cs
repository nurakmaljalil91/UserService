#nullable enable
using Application.Common.Exceptions;
using Application.UnitTests.TestInfrastructure;
using Application.Educations.Commands;
using Application.Educations.Queries;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace Application.UnitTests.Educations;

/// <summary>
/// Unit tests ensuring education records are scoped to the user who owns them.
/// </summary>
public class EducationOwnershipTests
{
    /// <summary>
    /// Ensures a created record is owned by the current user.
    /// </summary>
    [Fact]
    public async Task Create_AssignsCurrentUserAsOwner()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var handler = new CreateEducationCommandHandler(context, new TestClockService(), new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new CreateEducationCommand { Institution = "Cerxos Academy", StartDate = "2016-09-01" }, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(owner.Id, (await context.Educations.SingleAsync()).UserId);
        Assert.Equal(owner.Id, result.Data?.UserId);
    }

    /// <summary>
    /// Ensures create is rejected when there is no current user.
    /// </summary>
    [Fact]
    public async Task Create_WithoutCurrentUser_ThrowsUnauthorized()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreateEducationCommandHandler(context, new TestClockService(), new TestUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new CreateEducationCommand { Institution = "Cerxos Academy", StartDate = "2016-09-01" }, CancellationToken.None));
        Assert.Empty(await context.Educations.ToListAsync());
    }

    /// <summary>
    /// Ensures the list contains only the current user's records.
    /// </summary>
    [Fact]
    public async Task GetMy_ReturnsOnlyCurrentUserRecords()
    {
        await using var context = TestDbContextFactory.Create();
        var owner = await AddUserAsync(context);
        var other = await AddUserAsync(context);
        var mine = await AddRecordAsync(context, owner.Id);
        await AddRecordAsync(context, other.Id);
        var handler = new GetMyEducationsQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetMyEducationsQuery(), CancellationToken.None);

        var item = Assert.Single(result.Data!);
        Assert.Equal(mine.Id, item.Id);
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
        var handler = new GetEducationByIdQueryHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetEducationByIdQuery { Id = record.Id }, CancellationToken.None));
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
        var handler = new GetEducationByIdQueryHandler(context, new TestUser { UserId = owner.Id });

        var result = await handler.Handle(new GetEducationByIdQuery { Id = record.Id }, CancellationToken.None);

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
        var handler = new UpdateEducationCommandHandler(context, new TestClockService(), new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateEducationCommand { Id = record.Id, Institution = "Hijacked" }, CancellationToken.None));

        var stored = await context.Educations.AsNoTracking().SingleAsync(x => x.Id == record.Id);
        Assert.Equal("Owner University", stored.Institution);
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
        var handler = new DeleteEducationCommandHandler(context, new TestUser { UserId = other.Id });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteEducationCommand { Id = record.Id }, CancellationToken.None));
        Assert.True(await context.Educations.AnyAsync(x => x.Id == record.Id));
    }

    private static async Task<Education> AddRecordAsync(TestApplicationDbContext context, Guid userId)
    {
        var record = new Education { Id = Guid.NewGuid(), UserId = userId, Institution = "Owner University", StartDate = new LocalDate(2015, 9, 1) };
        context.Educations.Add(record);
        await context.SaveChangesAsync();
        return record;
    }

    private static async Task<User> AddUserAsync(TestApplicationDbContext context)
    {
        var unique = Guid.NewGuid().ToString("N");
        var user = new User
        {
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
