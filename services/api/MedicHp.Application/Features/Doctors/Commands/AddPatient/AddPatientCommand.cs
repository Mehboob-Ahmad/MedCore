using System;
using System.Text.Json.Serialization;
using MediatR;
using MedicHp.Application.Features.Auth.DTOs;

namespace MedicHp.Application.Features.Doctors.Commands.AddPatient;

public class AddPatientCommand : IRequest<UserDto>
{
    public string? Email { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string PhoneNumber { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public bool CreateLoginAccount { get; set; } = false;
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? BloodType { get; set; }

    [JsonIgnore]
    public Guid DoctorId { get; set; }
}
