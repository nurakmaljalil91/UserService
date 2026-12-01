#nullable enable
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.Consents.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Consents.Queries;

/// <summary>
/// Handles retrieval of a consent by identifier.
/// </summary>
public class GetConsentByIdQueryHandler : IRequestHandler<GetConsentByIdQuery, BaseResponse<ConsentDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetConsentByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public GetConsentByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the consent lookup request.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The consent response.</returns>
    public async Task<BaseResponse<ConsentDto>> Handle(GetConsentByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var consent = await _context.Consents
            .FirstOrDefaultAsync(c => c.Id == request.Id && c.UserId == userId, cancellationToken);

        if (consent == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.Consent), request.Id.ToString());
        }

        return BaseResponse<ConsentDto>.Ok(new ConsentDto(consent), "Consent retrieved.");
    }
}
