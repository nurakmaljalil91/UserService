#nullable enable
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.UserPreferences.Commands;

/// <summary>
/// Handles the deletion of a user preference by its identifier.
/// </summary>
public class DeleteUserPreferenceCommandHandler : IRequestHandler<DeleteUserPreferenceCommand, BaseResponse<string>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteUserPreferenceCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public DeleteUserPreferenceCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the user preference deletion request.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A confirmation message response.</returns>
    public async Task<BaseResponse<string>> Handle(DeleteUserPreferenceCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var preference = await _context.UserPreferences.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userId, cancellationToken);
        if (preference == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.UserPreference), request.Id.ToString());
        }

        _context.UserPreferences.Remove(preference);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<string>.Ok($"User preference with id {request.Id} deleted successfully.");
    }
}
