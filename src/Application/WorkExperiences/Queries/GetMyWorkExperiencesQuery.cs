#nullable enable
using System.Collections.Generic;
using Application.WorkExperiences.Models;
using Domain.Common;
using Mediator;

namespace Application.WorkExperiences.Queries;

/// <summary>
/// Query to retrieve all work experience records owned by the current user.
/// </summary>
public class GetMyWorkExperiencesQuery : IRequest<BaseResponse<IEnumerable<WorkExperienceDto>>>
{
}
