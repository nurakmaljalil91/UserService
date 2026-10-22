#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Skills.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Skills.Queries;

/// <summary>
/// Handles retrieval of a skill by identifier.
/// </summary>
public class GetSkillByIdQueryHandler : IRequestHandler<GetSkillByIdQuery, BaseResponse<SkillDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSkillByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public GetSkillByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the skill lookup request.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The skill response.</returns>
    public async Task<BaseResponse<SkillDto>> Handle(GetSkillByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var skill = await _context.Skills
            .FirstOrDefaultAsync(s => s.Id == request.Id && s.UserId == userId, cancellationToken);

        if (skill == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.Skill), request.Id.ToString());
        }

        return BaseResponse<SkillDto>.Ok(new SkillDto(skill), "Skill retrieved.");
    }
}
