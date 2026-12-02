using System;
using System.Threading;
using System.Threading.Tasks;

namespace MedicHp.Application.Common.Interfaces;

public interface IPatientAccessService
{
    Task<bool> HasDoctorAccessToPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default);
    Task EnsureDoctorAccessToPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default);
    Task EnsureDoctorPatientLinkAsync(Guid doctorId, Guid patientId, string accessSource, CancellationToken cancellationToken = default);
    Task<bool> HasDataSharingConsentAsync(Guid patientId, CancellationToken cancellationToken = default);
}

