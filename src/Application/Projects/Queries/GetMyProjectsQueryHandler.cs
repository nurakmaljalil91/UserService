#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.Projects.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Projects.Queries;

/// <summary>
/// Handles retrieval of all projects owned by the current user.
/// </summary>
public class GetMyProjectsQueryHandler : IRequestHandler<GetMyProjectsQuery, BaseResponse<IEnumerable<ProjectDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyProjectsQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public GetMyProjectsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the projects lookup request for the current user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of projects owned by the current user.</returns>
    public async Task<BaseResponse<IEnumerable<ProjectDto>>> Handle(GetMyProjectsQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var projects = await _context.Projects
            .Where(p => p.UserId == userId)
            .Select(p => new ProjectDto(p))
            .ToListAsync(cancellationToken);

        return BaseResponse<IEnumerable<ProjectDto>>.Ok(projects, $"Successfully retrieved {projects.Count} projects.");
    }
}
