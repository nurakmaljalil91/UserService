#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.WorkExperiences.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.WorkExperiences.Queries;

/// <summary>
/// Handles retrieval of all work experience records owned by the current user.
/// </summary>
public class GetMyWorkExperiencesQueryHandler : IRequestHandler<GetMyWorkExperiencesQuery, BaseResponse<IEnumerable<WorkExperienceDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyWorkExperiencesQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public GetMyWorkExperiencesQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the work experience records lookup request for the current user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of work experience records owned by the current user.</returns>
    public async Task<BaseResponse<IEnumerable<WorkExperienceDto>>> Handle(GetMyWorkExperiencesQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var workExperiences = await _context.WorkExperiences
            .Where(w => w.UserId == userId)
            .Select(w => new WorkExperienceDto(w))
            .ToListAsync(cancellationToken);

        return BaseResponse<IEnumerable<WorkExperienceDto>>.Ok(workExperiences, $"Successfully retrieved {workExperiences.Count} work experience records.");
    }
}
