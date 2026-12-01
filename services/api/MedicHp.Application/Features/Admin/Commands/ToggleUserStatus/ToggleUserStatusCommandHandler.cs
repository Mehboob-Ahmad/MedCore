using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Core;
using MedicHp.Domain.Enums;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.Extensions.Caching.Memory;

namespace MedicHp.Application.Features.Admin.Commands.ToggleUserStatus;

public class ToggleUserStatusCommandHandler : IRequestHandler<ToggleUserStatusCommand, bool>
{
    private readonly IGenericRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;

    public ToggleUserStatusCommandHandler(
        IGenericRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        IMemoryCache cache)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<bool> Handle(ToggleUserStatusCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(User), request.UserId);

        // Support both explicit AccountStatus enum and frontend { isActive: boolean }
        var targetStatus = request.IsActive.HasValue
            ? (request.IsActive.Value ? AccountStatus.Active : AccountStatus.Frozen)
            : (request.AccountStatus ?? AccountStatus.Frozen);

        user.AccountStatus = targetStatus;
        user.SuspensionReason = targetStatus == AccountStatus.Frozen ? request.Reason : null;
        user.UpdatedAt = System.DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Immediately reflect Freeze/Unfreeze in auth validation cache
        _cache.Set($"user_status_{user.Id}", targetStatus, TimeSpan.FromSeconds(60));

        return true;
    }
}
