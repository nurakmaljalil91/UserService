#nullable enable
using System.Collections.Generic;
using Application.Projects.Models;
using Domain.Common;
using Mediator;

namespace Application.Projects.Queries;

/// <summary>
/// Query to retrieve all projects owned by the current user.
/// </summary>
public class GetMyProjectsQuery : IRequest<BaseResponse<IEnumerable<ProjectDto>>>
{
}
