using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Consultations.DTOs;
using MedicHp.Domain.Entities.Clinical;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Consultations.Queries.GetPatientConsultationHistory;

public class GetPatientConsultationHistoryQueryHandler : IRequestHandler<GetPatientConsultationHistoryQuery, List<ConsultationSummaryDto>>
{
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;

    public GetPatientConsultationHistoryQueryHandler(
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<Appointment> appointmentRepository)
    {
        _consultationRepository = consultationRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<List<ConsultationSummaryDto>> Handle(GetPatientConsultationHistoryQuery request, CancellationToken cancellationToken)
    {
        if (!request.IsAdmin)
        {
            if (request.IsDoctor)
            {
                var hasConsultation = await _consultationRepository.GetQueryable().AsNoTracking()
                    .AnyAsync(c => c.PatientId == request.PatientId && c.DoctorId == request.UserId, cancellationToken);
                var hasAppointment = await _appointmentRepository.GetQueryable().AsNoTracking()
                    .AnyAsync(a => a.PatientId == request.PatientId && a.DoctorId == request.UserId, cancellationToken);

                if (!hasConsultation && !hasAppointment)
                    throw new UnauthorizedAccessException("You are not authorized to view this patient's consultation history.");
            }
            else if (request.UserId != request.PatientId)
            {
                throw new UnauthorizedAccessException("You can only view your own consultation history.");
            }
        }

        var query = _consultationRepository.GetQueryable().AsNoTracking()
            .Include(c => c.Doctor)
            .Include(c => c.Patient)
            .Where(c => c.PatientId == request.PatientId);
        
        var consultations = await query
            .OrderByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return consultations.Select(c => new ConsultationSummaryDto
        {
            Id = c.Id,
            PatientId = c.PatientId,
            PatientName = $"{c.Patient.FirstName} {c.Patient.LastName}",
            DoctorId = c.DoctorId,
            DoctorName = $"Dr. {c.Doctor.FirstName} {c.Doctor.LastName}",
            ChiefComplaint = c.ChiefComplaint,
            Diagnosis = c.Diagnosis,
            VisitType = c.VisitType,
            IsFinalized = c.IsFinalized,
            CreatedAt = c.CreatedAt
        }).ToList();
    }
}
