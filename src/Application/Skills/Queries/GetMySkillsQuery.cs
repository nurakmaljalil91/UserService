#nullable enable
using System.Collections.Generic;
using Application.Skills.Models;
using Domain.Common;
using Mediator;

namespace Application.Skills.Queries;

/// <summary>
/// Query to retrieve all skills owned by the current user.
/// </summary>
public class GetMySkillsQuery : IRequest<BaseResponse<IEnumerable<SkillDto>>>
{
}
