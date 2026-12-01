using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MedicHp.Application.Common;
using MedicHp.Application.Features.Doctors.DTOs;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Messaging;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.Doctors.Queries.GetDoctorDashboard;

public class GetDoctorDashboardQueryHandler : IRequestHandler<GetDoctorDashboardQuery, DoctorDashboardDto>
{
    private readonly IGenericRepository<DoctorProfile> _doctorProfileRepository;
    private readonly IGenericRepository<Appointment> _appointmentRepository;
    private readonly IGenericRepository<Consultation> _consultationRepository;
    private readonly IGenericRepository<ChatMessage> _chatMessageRepository;

    public GetDoctorDashboardQueryHandler(
        IGenericRepository<DoctorProfile> doctorProfileRepository,
        IGenericRepository<Appointment> appointmentRepository,
        IGenericRepository<Consultation> consultationRepository,
        IGenericRepository<ChatMessage> chatMessageRepository)
    {
        _doctorProfileRepository = doctorProfileRepository;
        _appointmentRepository = appointmentRepository;
        _consultationRepository = consultationRepository;
        _chatMessageRepository = chatMessageRepository;
    }

    public async Task<DoctorDashboardDto> Handle(GetDoctorDashboardQuery request, CancellationToken cancellationToken)
    {
        var profile = await _doctorProfileRepository.GetQueryable().AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == request.UserId, cancellationToken);

        if (profile == null) return new DoctorDashboardDto();

        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var todayAppointments = await _appointmentRepository.GetQueryable().AsNoTracking()
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == request.UserId && a.ScheduledAt >= today && a.ScheduledAt < tomorrow)
            .OrderBy(a => a.ScheduledAt)
            .ToListAsync(cancellationToken);

        var pendingRequests = await _appointmentRepository.GetQueryable().AsNoTracking()
            .CountAsync(a => a.DoctorId == request.UserId && a.Status == "Pending", cancellationToken);

        var nextApt = await _appointmentRepository.GetQueryable().AsNoTracking()
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == request.UserId && a.ScheduledAt >= now && (a.Status == "Confirmed" || a.Status == "Pending"))
            .OrderBy(a => a.ScheduledAt)
            .FirstOrDefaultAsync(cancellationToken);

        var unreadMessages = await _chatMessageRepository.GetQueryable().AsNoTracking()
            .CountAsync(m => !m.IsRead && m.SenderId != request.UserId && m.Conversation.DoctorId == request.UserId, cancellationToken);

        var recentConsultations = await _consultationRepository.GetQueryable().AsNoTracking()
            .Include(c => c.Patient)
            .Where(c => c.DoctorId == request.UserId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .ToListAsync(cancellationToken);

        return new DoctorDashboardDto
        {
            TotalPatients = await _appointmentRepository.GetQueryable().AsNoTracking()
                .Where(a => a.DoctorId == request.UserId)
                .Select(a => a.PatientId)
                .Distinct()
                .CountAsync(cancellationToken),
            TodayAppointmentsCount = todayAppointments.Count,
            TotalAppointments = todayAppointments.Count,
            PendingRequests = pendingRequests,
            NewMessages = unreadMessages,
            PendingReports = 0,
            RevenueThisMonth = 0m,
            NextAppointment = nextApt != null ? new DoctorNextAppointmentDto
            {
                Id = nextApt.Id,
                PatientName = $"{nextApt.Patient?.FirstName} {nextApt.Patient?.LastName}".Trim(),
                DateTime = nextApt.ScheduledAt,
                Status = nextApt.Status,
                Notes = nextApt.BookingNote
            } : null,
            TodayAppointments = todayAppointments.Select(a => new DoctorDashboardAppointmentDto
            {
                Id = a.Id,
                PatientName = $"{a.Patient?.FirstName} {a.Patient?.LastName}",
                Time = a.ScheduledAt.ToString("HH:mm"),
                Status = a.Status
            }).ToList(),
            RecentConsultations = recentConsultations.Select(c => new DoctorDashboardConsultationDto
            {
                Id = c.Id,
                PatientName = $"{c.Patient?.FirstName} {c.Patient?.LastName}",
                Date = c.CreatedAt,
                Diagnosis = c.Diagnosis
            }).ToList()
        };
    }
}
