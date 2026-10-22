#nullable enable
using Application.Common.Exceptions;
using Application.Common.Validation;
using Application.UnitTests.TestInfrastructure;
using Application.Projects.Commands;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace Application.UnitTests.Projects;

/// <summary>
/// Unit tests ensuring a project end date is never earlier than its start date.
/// </summary>
public class ProjectDateRangeTests
{
    private readonly CreateProjectCommandValidator _validator = new();

    /// <summary>
    /// Ensures create is rejected when the end date is before the start date.
    /// </summary>
    [Fact]
    public void CreateValidator_WhenEndBeforeStart_IsInvalid()
    {
        var result = _validator.Validate(new CreateProjectCommand
        {
            Title = "Cerxos",
            StartDate = "2024-05-01",
            EndDate = "2024-04-30"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == DateRangeRules.EndBeforeStartMessage);
    }

    /// <summary>
    /// Ensures a same-day range and an open-ended range are accepted.
    /// </summary>
    /// <param name="endDate">The end date.</param>
    [Theory]
    [InlineData("2024-05-01")]
    [InlineData(null)]
    [InlineData("")]
    public void CreateValidator_WhenEndOnOrAfterStartOrMissing_IsValid(string? endDate)
    {
        var result = _validator.Validate(new CreateProjectCommand
        {
            Title = "Cerxos",
            StartDate = "2024-05-01",
            EndDate = endDate
        });

        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Ensures an update that moves the start date past the stored end date is rejected and not saved.
    /// </summary>
    [Fact]
    public async Task Update_WhenStartMovesPastStoredEnd_ThrowsAndLeavesRecordUnchanged()
    {
        await using var context = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var record = new Project
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Cerxos",
            StartDate = new LocalDate(2018, 9, 1),
            EndDate = new LocalDate(2022, 6, 30)
        };
        context.Projects.Add(record);
        await context.SaveChangesAsync();
        var handler = new UpdateProjectCommandHandler(context, new TestClockService(), new TestUser { UserId = userId });

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new UpdateProjectCommand { Id = record.Id, StartDate = "2023-01-01" }, CancellationToken.None));

        var stored = await context.Projects.AsNoTracking().SingleAsync();
        Assert.Equal(new LocalDate(2018, 9, 1), stored.StartDate);
    }

    /// <summary>
    /// Ensures an update that ends on the start day is accepted.
    /// </summary>
    [Fact]
    public async Task Update_WhenEndEqualsStart_Succeeds()
    {
        await using var context = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var record = new Project
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Cerxos",
            StartDate = new LocalDate(2024, 5, 1)
        };
        context.Projects.Add(record);
        await context.SaveChangesAsync();
        var handler = new UpdateProjectCommandHandler(context, new TestClockService(), new TestUser { UserId = userId });

        var result = await handler.Handle(new UpdateProjectCommand { Id = record.Id, EndDate = "2024-05-01" }, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("2024-05-01", result.Data?.EndDate);
    }
}
