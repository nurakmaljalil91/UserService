#nullable enable
using Application.Addresses.Models;
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Queries;

/// <summary>
/// Handles retrieval of an address by identifier.
/// </summary>
public class GetAddressByIdQueryHandler : IRequestHandler<GetAddressByIdQuery, BaseResponse<AddressDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAddressByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public GetAddressByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the address lookup request.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The address response.</returns>
    public async Task<BaseResponse<AddressDto>> Handle(GetAddressByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var address = await _context.Addresses
            .FirstOrDefaultAsync(a => a.Id == request.Id && a.UserId == userId, cancellationToken);

        if (address == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.Address), request.Id.ToString());
        }

        return BaseResponse<AddressDto>.Ok(new AddressDto(address), "Address retrieved.");
    }
}
