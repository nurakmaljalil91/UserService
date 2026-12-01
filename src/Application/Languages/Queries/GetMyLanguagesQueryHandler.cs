#nullable enable
using Application.Languages.Models;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Languages.Queries;

/// <summary>
/// Handles retrieval of the current user's languages with optional filtering and sorting.
/// </summary>
public class GetMyLanguagesQueryHandler : IRequestHandler<GetMyLanguagesQuery, BaseResponse<PaginatedEnumerable<LanguageDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyLanguagesQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public GetMyLanguagesQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the languages query request for the current user.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A paginated languages response.</returns>
    public async Task<BaseResponse<PaginatedEnumerable<LanguageDto>>> Handle(
        GetMyLanguagesQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();

        var query = _context.Languages
            .Where(language => language.UserId == userId)
            .ApplyFilters(request.Filter)
            .ApplySorting(request.SortBy, request.Descending);

        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.Total <= 0 ? 10 : request.Total;

        var totalCount = await query.CountAsync(cancellationToken);

        var result = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(language => new LanguageDto(language))
            .ToListAsync(cancellationToken);

        var paginatedResult = new PaginatedEnumerable<LanguageDto>(result, totalCount, page, pageSize);

        return BaseResponse<PaginatedEnumerable<LanguageDto>>.Ok(
            paginatedResult,
            $"Successfully retrieved {paginatedResult.Items?.Count() ?? 0} languages.");
    }
}
