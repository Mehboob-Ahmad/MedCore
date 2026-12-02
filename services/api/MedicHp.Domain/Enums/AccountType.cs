namespace MedicHp.Domain.Enums;

public enum AccountType
{
    Registered = 0,         // Genuine self-registered or approved platform user (doctor, patient, admin, staff)
    ClinicalRecordOnly = 1, // Patient record created by a doctor without a platform login account
    Demo = 2                // Demo / sandbox / test account excluded from genuine statistics
}

