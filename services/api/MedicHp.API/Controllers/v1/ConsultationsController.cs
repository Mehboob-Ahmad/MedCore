using System;
using System.Threading.Tasks;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Application.Features.Consultations.Commands.AddConsultationAddendum;
using MedicHp.Application.Features.Consultations.Commands.CreateConsultation;
using MedicHp.Application.Features.Consultations.Commands.DeleteConsultation;
using MedicHp.Application.Features.Consultations.Commands.FinalizeConsultation;
using MedicHp.Application.Features.Consultations.Commands.SaveConsultationDraft;
using MedicHp.Application.Features.Consultations.Commands.SavePrescription;
using MedicHp.Application.Features.Consultations.Commands.StartConsultation;
using MedicHp.Application.Features.Consultations.Queries.GetConsultationAudit;
using MedicHp.Application.Features.Consultations.Queries.GetConsultationDetails;
using MedicHp.Application.Features.Consultations.Queries.GetPatientConsultationHistory;
using MedicHp.Application.Features.Consultations.Queries.SearchConsultations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicHp.Api.Controllers.v1;

[ApiController]
[Route("api/v1/consultations")]
[Authorize]
public class ConsultationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUserService;

    public ConsultationsController(IMediator mediator, ICurrentUserService currentUserService)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> CreateConsultation([FromBody] CreateConsultationCommand command)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        command.DoctorId = doctorId.Value;
        var consultationId = await _mediator.Send(command);

        return Created("", new { success = true, data = new { consultationId } });
    }

    [HttpPost("start")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> StartConsultation([FromBody] StartConsultationCommand command)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        command.DoctorId = doctorId.Value;
        var consultationId = await _mediator.Send(command);

        return Created("", new { success = true, data = new { consultationId } });
    }

    [HttpPut("{id}/draft")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> SaveConsultationDraft(Guid id, [FromBody] SaveConsultationDraftCommand command)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        command.ConsultationId = id;
        command.DoctorId = doctorId.Value;
        await _mediator.Send(command);

        return Ok(new { success = true, message = "Draft saved." });
    }

    [HttpPut("{id}/prescription")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> SavePrescription(Guid id, [FromBody] SavePrescriptionCommand command)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        command.ConsultationId = id;
        command.DoctorId = doctorId.Value;
        var prescriptionId = await _mediator.Send(command);

        return Ok(new { success = true, data = new { prescriptionId } });
    }

    [HttpPost("{id}/finalize")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> FinalizeConsultation(Guid id)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        var command = new FinalizeConsultationCommand
        {
            ConsultationId = id,
            DoctorId = doctorId.Value
        };
        await _mediator.Send(command);

        return Ok(new { success = true, message = "Consultation finalized." });
    }

    [HttpPost("{id}/addenda")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> AddAddendum(Guid id, [FromBody] AddConsultationAddendumCommand command)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        command.ConsultationId = id;
        command.DoctorId = doctorId.Value;
        var addendumId = await _mediator.Send(command);

        return Created("", new { success = true, data = new { addendumId } });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> DeleteConsultationDraft(Guid id)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        await _mediator.Send(new DeleteConsultationCommand
        {
            ConsultationId = id,
            DoctorId = doctorId.Value
        });

        return Ok(new { success = true, message = "Draft consultation deleted." });
    }

    [HttpGet("{id}/audit")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> GetConsultationAudit(Guid id)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var isAdmin = User.IsInRole("SystemAdmin") || User.IsInRole("Admin");
        var result = await _mediator.Send(new GetConsultationAuditQuery
        {
            ConsultationId = id,
            UserId = userId.Value,
            IsAdmin = isAdmin
        });

        return Ok(new { success = true, data = result });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetConsultationDetails(Guid id)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var isDoctor = User.IsInRole("Doctor");
        var isAdmin = User.IsInRole("SystemAdmin") || User.IsInRole("Admin");

        var query = new GetConsultationDetailsQuery
        {
            ConsultationId = id,
            UserId = userId.Value,
            IsDoctor = isDoctor,
            IsAdmin = isAdmin
        };
        
        var result = await _mediator.Send(query);
        if (result == null) return NotFound();

        return Ok(new { success = true, data = result });
    }

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetPatientConsultationHistory(Guid patientId)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var isDoctor = User.IsInRole("Doctor");
        var isAdmin = User.IsInRole("SystemAdmin") || User.IsInRole("Admin");

        var query = new GetPatientConsultationHistoryQuery
        {
            PatientId = patientId,
            UserId = userId.Value,
            IsDoctor = isDoctor,
            IsAdmin = isAdmin
        };
        
        var result = await _mediator.Send(query);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("search")]
    [Authorize(Roles = "Doctor,SystemAdmin")]
    public async Task<IActionResult> SearchConsultations([FromQuery] string? q, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
    {
        var doctorId = _currentUserService.UserId;
        if (doctorId == null) return Unauthorized();

        var query = new SearchConsultationsQuery
        {
            DoctorId = doctorId.Value,
            Query = q,
            DateFrom = dateFrom,
            DateTo = dateTo
        };
        
        var result = await _mediator.Send(query);
        return Ok(new { success = true, data = result });
    }
}
