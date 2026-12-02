using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Common.Interfaces;
using MedicHp.Application.Features.Consultations.DTOs;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Queries.GetConsultationDetails;

public class GetConsultationDetailsQueryHandler : IRequestHandler<GetConsultationDetailsQuery, ConsultationDto?>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IPatientAccessService _patientAccessService;

    public GetConsultationDetailsQueryHandler(
        IGenericRepository<Consultation> consultationRepository,
        IPatientAccessService patientAccessService)
    {
        _consultationRepository = consultationRepository;
        _patientAccessService = patientAccessService;
    }

    public async Task<ConsultationDto?> Handle(GetConsultationDetailsQuery request, CancellationToken cancellationToken)
    {
        var consultation = await _consultationRepository.GetQueryable().AsNoTracking()
            .Include(c => c.Doctor)
                .ThenInclude(d => d.DoctorProfile)
            .Include(c => c.Patient)
            .Include(c => c.Prescriptions.Where(p => !p.IsDeleted && !p.IsSuperseded))
                .ThenInclude(p => p.Items.Where(i => !i.IsDeleted).OrderBy(i => i.SortOrder))
            .Include(c => c.Addenda.Where(a => !a.IsDeleted))
                .ThenInclude(a => a.AddedByDoctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.ConsultationId, cancellationToken);

        if (consultation == null)
            return null;

        if (!request.IsAdmin && consultation.DoctorId != request.UserId && consultation.PatientId != request.UserId)
        {
            if (request.IsDoctor)
            {
                await _patientAccessService.EnsureDoctorAccessToPatientAsync(
                    request.UserId, consultation.PatientId, cancellationToken);

                var consent = await _patientAccessService.HasDataSharingConsentAsync(
                    consultation.PatientId, cancellationToken);
                if (!consent)
                {
                    throw new ForbiddenAccessException("This patient has disabled cross-doctor history sharing.");
                }
            }
            else
            {
                throw new ForbiddenAccessException("You are not authorized to view this consultation.");
            }
        }

        return ConsultationDto.FromEntity(consultation, request.UserId, request.IsDoctor);
    }
}
