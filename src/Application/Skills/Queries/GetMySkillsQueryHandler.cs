#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.Skills.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Skills.Queries;

/// <summary>
/// Handles retrieval of all skills owned by the current user.
/// </summary>
public class GetMySkillsQueryHandler : IRequestHandler<GetMySkillsQuery, BaseResponse<IEnumerable<SkillDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMySkillsQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public GetMySkillsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the skills lookup request for the current user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of skills owned by the current user.</returns>
    public async Task<BaseResponse<IEnumerable<SkillDto>>> Handle(GetMySkillsQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var skills = await _context.Skills
            .Where(s => s.UserId == userId)
            .Select(s => new SkillDto(s))
            .ToListAsync(cancellationToken);

        return BaseResponse<IEnumerable<SkillDto>>.Ok(skills, $"Successfully retrieved {skills.Count} skills.");
    }
}
