#nullable enable
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Commands;

/// <summary>
/// Handles the deletion of an address by its identifier.
/// </summary>
public class DeleteAddressCommandHandler : IRequestHandler<DeleteAddressCommand, BaseResponse<string>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteAddressCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public DeleteAddressCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the address deletion request.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A confirmation message response.</returns>
    public async Task<BaseResponse<string>> Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var address = await _context.Addresses.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userId, cancellationToken);
        if (address == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.Address), request.Id.ToString());
        }

        _context.Addresses.Remove(address);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<string>.Ok($"Address with id {request.Id} deleted successfully.");
    }
}
