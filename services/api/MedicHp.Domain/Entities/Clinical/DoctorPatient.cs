using System;
using MedicHp.Domain.Common;
using MedicHp.Domain.Entities.Core;

namespace MedicHp.Domain.Entities.Clinical;

public class DoctorPatient : SoftDeleteEntity
{
    public Guid DoctorId { get; set; }
    public User Doctor { get; set; } = null!;

    public Guid PatientId { get; set; }
    public User Patient { get; set; } = null!;

    public string AccessSource { get; set; } = "DoctorAdded";
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
}

