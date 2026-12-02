using System;
using System.Collections.Generic;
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

namespace MedicHp.Application.Features.Consultations.Queries.GetPatientConsultationHistory;

public class GetPatientConsultationHistoryQueryHandler : IRequestHandler<GetPatientConsultationHistoryQuery, List<ConsultationDto>>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IPatientAccessService _patientAccessService;

    public GetPatientConsultationHistoryQueryHandler(
        IGenericRepository<Consultation> consultationRepository,
        IPatientAccessService patientAccessService)
    {
        _consultationRepository = consultationRepository;
        _patientAccessService = patientAccessService;
    }

    public async Task<List<ConsultationDto>> Handle(GetPatientConsultationHistoryQuery request, CancellationToken cancellationToken)
    {
        var restrictToOwnOnly = false;

        if (!request.IsAdmin)
        {
            if (request.IsDoctor)
            {
                await _patientAccessService.EnsureDoctorAccessToPatientAsync(
                    request.UserId, request.PatientId, cancellationToken);

                var consent = await _patientAccessService.HasDataSharingConsentAsync(
                    request.PatientId, cancellationToken);
                if (!consent)
                {
                    restrictToOwnOnly = true;
                }
            }
            else if (request.UserId != request.PatientId)
            {
                throw new ForbiddenAccessException("You can only view your own consultation history.");
            }
        }

        var query = _consultationRepository.GetQueryable().AsNoTracking()
            .Include(c => c.Doctor)
                .ThenInclude(d => d.DoctorProfile)
            .Include(c => c.Patient)
            .Include(c => c.Prescriptions.Where(p => !p.IsDeleted && !p.IsSuperseded))
                .ThenInclude(p => p.Items.Where(i => !i.IsDeleted))
            .Include(c => c.Addenda.Where(a => !a.IsDeleted))
                .ThenInclude(a => a.AddedByDoctor)
            .Where(c => c.PatientId == request.PatientId);

        if (restrictToOwnOnly)
        {
            query = query.Where(c => c.DoctorId == request.UserId);
        }

        var consultations = await query
            .OrderByDescending(c => c.ConsultationDate)
            .ThenByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return consultations
            .Select(c => ConsultationDto.FromEntity(c, request.UserId, request.IsDoctor))
            .ToList();
    }
}
