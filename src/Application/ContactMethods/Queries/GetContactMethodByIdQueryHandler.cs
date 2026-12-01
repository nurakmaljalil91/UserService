#nullable enable
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.ContactMethods.Models;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.ContactMethods.Queries;

/// <summary>
/// Handles retrieval of a contact method by identifier.
/// </summary>
public class GetContactMethodByIdQueryHandler : IRequestHandler<GetContactMethodByIdQuery, BaseResponse<ContactMethodDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetContactMethodByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public GetContactMethodByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the contact method lookup request.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The contact method response.</returns>
    public async Task<BaseResponse<ContactMethodDto>> Handle(GetContactMethodByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var contactMethod = await _context.ContactMethods
            .FirstOrDefaultAsync(c => c.Id == request.Id && c.UserId == userId, cancellationToken);

        if (contactMethod == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.ContactMethod), request.Id.ToString());
        }

        return BaseResponse<ContactMethodDto>.Ok(new ContactMethodDto(contactMethod), "Contact method retrieved.");
    }
}
