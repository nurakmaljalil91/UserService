#nullable enable
using Application.Languages.Models;
using Application.Common.Models;
using Domain.Common;
using Mediator;

namespace Application.Languages.Queries;

/// <summary>
/// Represents a paginated request to retrieve the current user's languages.
/// </summary>
public class GetMyLanguagesQuery : PaginatedRequest, IRequest<BaseResponse<PaginatedEnumerable<LanguageDto>>>
{
}
