#nullable enable
using Application.Common.Exceptions;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.UserPreferences.Models;
using Domain.Common;
using FluentValidation.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.UserPreferences.Commands;

/// <summary>
/// Handles updating a user preference.
/// </summary>
public class UpdateUserPreferenceCommandHandler : IRequestHandler<UpdateUserPreferenceCommand, BaseResponse<UserPreferenceDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateUserPreferenceCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current user accessor.</param>
    public UpdateUserPreferenceCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the user preference update request.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The updated user preference response.</returns>
    public async Task<BaseResponse<UserPreferenceDto>> Handle(UpdateUserPreferenceCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.RequireUserId();
        var preference = await _context.UserPreferences.FirstOrDefaultAsync(p => p.Id == request.Id && p.UserId == userId, cancellationToken);
        if (preference == null)
        {
            throw new NotFoundException(nameof(Domain.Entities.UserPreference), request.Id.ToString());
        }

        if (request.Key != null)
        {
            var key = request.Key.Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                return BaseResponse<UserPreferenceDto>.Fail("Preference key is required.");
            }

            var exists = await _context.UserPreferences.AnyAsync(
                p => p.Id != preference.Id && p.UserId == preference.UserId && p.Key == key,
                cancellationToken);

            if (exists)
            {
                return BaseResponse<UserPreferenceDto>.Fail("User preference key already exists.");
            }

            preference.Key = key;
        }

        if (request.Value != null)
        {
            preference.Value = request.Value.Trim();
        }

        if (TimeZonePreference.IsTimeZoneKey(preference.Key) && !TimeZonePreference.IsValidValue(preference.Value))
        {
            throw new ValidationException(
                [new ValidationFailure(nameof(UpdateUserPreferenceCommand.Value), TimeZonePreference.InvalidValueMessage)]);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<UserPreferenceDto>.Ok(new UserPreferenceDto(preference), "User preference updated.");
    }
}
