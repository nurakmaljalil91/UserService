#nullable enable
using System.Collections.Generic;
using Application.Educations.Models;
using Domain.Common;
using Mediator;

namespace Application.Educations.Queries;

/// <summary>
/// Query to retrieve all education records owned by the current user.
/// </summary>
public class GetMyEducationsQuery : IRequest<BaseResponse<IEnumerable<EducationDto>>>
{
}
