#nullable enable
using Application.Skills.Commands;

namespace Application.UnitTests.Skills;

/// <summary>
/// Unit tests for <see cref="CreateSkillCommandValidator"/> and <see cref="UpdateSkillCommandValidator"/>.
/// </summary>
public class SkillCommandValidatorTests
{
    private readonly CreateSkillCommandValidator _createValidator = new();
    private readonly UpdateSkillCommandValidator _updateValidator = new();

    /// <summary>
    /// Ensures zero, positive and missing years of experience are accepted.
    /// </summary>
    /// <param name="years">The years of experience.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(null)]
    public void Validate_WhenYearsNotNegative_IsValid(int? years)
    {
        Assert.True(_createValidator.Validate(new CreateSkillCommand { Name = "Angular", YearsOfExperience = years }).IsValid);
        Assert.True(_updateValidator.Validate(new UpdateSkillCommand { Id = Guid.NewGuid(), YearsOfExperience = years }).IsValid);
    }

    /// <summary>
    /// Ensures negative years of experience are rejected.
    /// </summary>
    [Fact]
    public void Validate_WhenYearsNegative_IsInvalid()
    {
        Assert.False(_createValidator.Validate(new CreateSkillCommand { Name = "Angular", YearsOfExperience = -1 }).IsValid);
        Assert.False(_updateValidator.Validate(new UpdateSkillCommand { Id = Guid.NewGuid(), YearsOfExperience = -1 }).IsValid);
    }
}
