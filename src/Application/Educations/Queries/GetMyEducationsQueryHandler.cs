#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.Educations.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Educations.Queries;

/// <summary>
/// Handles retrieval of all education records owned by the current user.
/// </summary>
public class GetMyEducationsQueryHandler : IRequestHandler<GetMyEducationsQuery, BaseResponse<IEnumerable<EducationDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyEducationsQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public GetMyEducationsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the education records lookup request for the current user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of education records owned by the current user.</returns>
    public async Task<BaseResponse<IEnumerable<EducationDto>>> Handle(GetMyEducationsQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var educations = await _context.Educations
            .Where(e => e.UserId == userId)
            .Select(e => new EducationDto(e))
            .ToListAsync(cancellationToken);

        return BaseResponse<IEnumerable<EducationDto>>.Ok(educations, $"Successfully retrieved {educations.Count} education records.");
    }
}
