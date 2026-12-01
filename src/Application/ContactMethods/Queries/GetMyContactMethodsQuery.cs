#nullable enable
using Application.ContactMethods.Models;
using Application.Common.Models;
using Domain.Common;
using Mediator;

namespace Application.ContactMethods.Queries;

/// <summary>
/// Represents a paginated request to retrieve the current user's contact methods.
/// </summary>
public class GetMyContactMethodsQuery : PaginatedRequest, IRequest<BaseResponse<PaginatedEnumerable<ContactMethodDto>>>
{
}
