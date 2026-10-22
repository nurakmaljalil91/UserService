#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Educations.Commands;

/// <summary>
/// Handles the deletion of an education record by its identifier.
/// </summary>
public class DeleteEducationCommandHandler : IRequestHandler<DeleteEducationCommand, BaseResponse<string>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteEducationCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user.</param>
    public DeleteEducationCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the education record deletion request.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A confirmation message response.</returns>
    public async Task<BaseResponse<string>> Handle(DeleteEducationCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        var education = await _context.Educations
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userId, cancellationToken);
        if (education == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.Education), request.Id.ToString());
        }

        _context.Educations.Remove(education);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<string>.Ok($"Education record with id {request.Id} deleted successfully.");
    }
}
