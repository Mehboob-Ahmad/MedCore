using System;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MedicHp.Application.Features.Admin.Commands.UpdateDemoRequestStatus;

public class UpdateDemoRequestStatusCommandHandler : IRequestHandler<UpdateDemoRequestStatusCommand, bool>
{
    private readonly IGenericRepository<DemoRequest> _demoRequestRepository;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateDemoRequestStatusCommandHandler> _logger;

    public UpdateDemoRequestStatusCommandHandler(
        IGenericRepository<DemoRequest> demoRequestRepository,
        IEmailService emailService,
        IUnitOfWork unitOfWork,
        ILogger<UpdateDemoRequestStatusCommandHandler> logger)
    {
        _demoRequestRepository = demoRequestRepository;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateDemoRequestStatusCommand request, CancellationToken cancellationToken)
    {
        var demoRequest = await _demoRequestRepository.GetByIdAsync(request.RequestId, cancellationToken);
        if (demoRequest == null)
            throw new NotFoundException(nameof(DemoRequest), request.RequestId);

        demoRequest.Status = request.Status;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            demoRequest.Notes = request.Notes.Trim();
        }
        demoRequest.UpdatedAt = DateTime.UtcNow;

        await _demoRequestRepository.UpdateAsync(demoRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Dispatch notification email asynchronously without blocking or rolling back DB status
        var targetEmail = demoRequest.Email;
        var applicantName = demoRequest.FullName;
        var status = request.Status;
        var notes = request.Notes;

        _ = Task.Run(async () =>
        {
            try
            {
                if (status == DemoRequestStatus.Approved)
                {
                    await _emailService.SendDemoRequestApprovedEmailAsync(
                        targetEmail,
                        applicantName,
                        "test.medichp@gmail.com",
                        "demo123");
                }
                else if (status == DemoRequestStatus.Rejected)
                {
                    await _emailService.SendDemoRequestRejectedEmailAsync(
                        targetEmail,
                        applicantName,
                        notes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send demo status email for DemoRequest {RequestId}", demoRequest.Id);
            }
        });

        return true;
    }
}
