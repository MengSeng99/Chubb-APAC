using Claims.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Notifications;

public sealed record NotificationDto(Guid Id, Guid? ClaimId, string Title, string Message, DateTime CreatedAtUtc, bool IsRead);

public sealed record GetMyNotificationsQuery : IRequest<IReadOnlyList<NotificationDto>>;

public sealed class GetMyNotificationsQueryHandler : IRequestHandler<GetMyNotificationsQuery, IReadOnlyList<NotificationDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetMyNotificationsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<NotificationDto>> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken) =>
        await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == _currentUser.UserId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(50)
            .Select(n => new NotificationDto(n.Id, n.ClaimId, n.Title, n.Message, n.CreatedAtUtc, n.IsRead))
            .ToListAsync(cancellationToken);
}
