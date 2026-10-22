#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.Skills.Models;
using Domain.Common;
using Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Skills.Commands;

/// <summary>
/// Handles creation of a new skill.
/// </summary>
public class CreateSkillCommandHandler : IRequestHandler<CreateSkillCommand, BaseResponse<SkillDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateSkillCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public CreateSkillCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the creation of a new skill.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The created skill response.</returns>
    public async Task<BaseResponse<SkillDto>> Handle(CreateSkillCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var userExists = await _context.Users.AnyAsync(u => u.Id == userId, cancellationToken);
        if (!userExists)
        {
            return BaseResponse<SkillDto>.Fail("User does not exist.");
        }

        var skill = new Skill
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Proficiency = request.Proficiency?.Trim(),
            YearsOfExperience = request.YearsOfExperience
        };

        _context.Skills.Add(skill);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<SkillDto>.Ok(new SkillDto(skill), $"Created skill with id {skill.Id}");
    }
}
