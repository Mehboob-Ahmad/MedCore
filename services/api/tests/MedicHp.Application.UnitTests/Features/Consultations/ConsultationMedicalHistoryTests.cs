using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MedicHp.Application.Common.Services;
using MedicHp.Application.Features.Consultations.Commands.AddConsultationAddendum;
using MedicHp.Application.Features.Consultations.Commands.CreateConsultation;
using MedicHp.Application.Features.Consultations.Commands.DeleteConsultation;
using MedicHp.Application.Features.Consultations.Commands.FinalizeConsultation;
using MedicHp.Application.Features.Consultations.Commands.SaveConsultationDraft;
using MedicHp.Application.Features.Consultations.Commands.SavePrescription;
using MedicHp.Application.Features.Consultations.DTOs;
using MedicHp.Application.Features.Consultations.Queries.GetConsultationAudit;
using MedicHp.Application.Features.Consultations.Queries.GetPatientConsultationHistory;
using MedicHp.Application.UnitTests.Helpers;
using MedicHp.Domain.Entities.Admin;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Core;
using MedicHp.Persistence.Repositories;
using MedicHp.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedicHp.Application.UnitTests.Features.Consultations;

public class ConsultationMedicalHistoryTests
{
    private static async Task<(User DocA, User DocB, User DocC, User Patient)> SeedDoctorsAndPatientAsync(
        MedicHp.Persistence.ApplicationDbContext db,
        bool dataSharingConsent = true)
    {
        var doctorRole = await db.Roles.FirstAsync(r => r.NormalizedName == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.NormalizedName == "PATIENT");

        var docA = new User
        {
            FirstName = "Ayesha",
            LastName = "Malik",
            Email = "doca@clinic.org",
            NormalizedEmail = "DOCA@CLINIC.ORG",
            PhoneNumber = "+923003330001",
            PasswordHash = "hash",
            EmailConfirmed = true,
            DoctorProfile = new DoctorProfile { Specialization = "Internal Medicine", VerificationStatus = "Approved" }
        };
        docA.UserRoles.Add(new UserRole { RoleId = doctorRole.Id });

        var docB = new User
        {
            FirstName = "Hamza",
            LastName = "Qureshi",
            Email = "docb@clinic.org",
            NormalizedEmail = "DOCB@CLINIC.ORG",
            PhoneNumber = "+923003330002",
            PasswordHash = "hash",
            EmailConfirmed = true,
            DoctorProfile = new DoctorProfile { Specialization = "Cardiology", VerificationStatus = "Approved" }
        };
        docB.UserRoles.Add(new UserRole { RoleId = doctorRole.Id });

        var docC = new User
        {
            FirstName = "Zain",
            LastName = "UlAbideen",
            Email = "docc@clinic.org",
            NormalizedEmail = "DOCC@CLINIC.ORG",
            PhoneNumber = "+923003330003",
            PasswordHash = "hash",
            EmailConfirmed = true,
            DoctorProfile = new DoctorProfile { Specialization = "Dermatology", VerificationStatus = "Approved" }
        };
        docC.UserRoles.Add(new UserRole { RoleId = doctorRole.Id });

        var patient = new User
        {
            FirstName = "Usman",
            LastName = "Farooq",
            Email = "patient@example.com",
            NormalizedEmail = "PATIENT@EXAMPLE.COM",
            PhoneNumber = "+923003330004",
            PasswordHash = "hash",
            EmailConfirmed = true,
            PatientProfile = new PatientProfile { DataSharingConsent = dataSharingConsent, Gender = "Male" }
        };
        patient.UserRoles.Add(new UserRole { RoleId = patientRole.Id });

        db.Users.AddRange(docA, docB, docC, patient);
        await db.SaveChangesAsync();

        // Authorize DocA and DocB for Patient; DocC has NO care relationship
        db.DoctorPatients.AddRange(
            new DoctorPatient { DoctorId = docA.Id, PatientId = patient.Id, AccessSource = "DoctorAdded" },
            new DoctorPatient { DoctorId = docB.Id, PatientId = patient.Id, AccessSource = "Appointment" }
        );
        await db.SaveChangesAsync();

        return (docA, docB, docC, patient);
    }

    [Fact]
    public async Task MultiDoctorHistory_PreservesSeparateOwnership_Enforces403_SupportsAddendaAndAudit()
    {
        using var db = TestDbContextHelper.CreateInMemoryDbContext();
        var (docA, docB, docC, patient) = await SeedDoctorsAndPatientAsync(db);

        var access = new PatientAccessService(
            new GenericRepository<DoctorPatient>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<Consultation>(db),
            new GenericRepository<PatientProfile>(db));
        var uow = new UnitOfWork(db);

        var createHandler = new CreateConsultationCommandHandler(
            new GenericRepository<PatientProfile>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<Consultation>(db),
            new GenericRepository<Prescription>(db),
            new GenericRepository<AuditLog>(db),
            access,
            uow);

        var draftHandler = new SaveConsultationDraftCommandHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<AuditLog>(db),
            uow);

        var rxHandler = new SavePrescriptionCommandHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<Prescription>(db),
            new GenericRepository<AuditLog>(db),
            uow);

        var finalizeHandler = new FinalizeConsultationCommandHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<AuditLog>(db),
            uow);

        var addendumHandler = new AddConsultationAddendumCommandHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<ConsultationAddendum>(db),
            new GenericRepository<AuditLog>(db),
            uow);

        var deleteHandler = new DeleteConsultationCommandHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<AuditLog>(db),
            uow);

        var historyHandler = new GetPatientConsultationHistoryQueryHandler(
            new GenericRepository<Consultation>(db),
            access);

        var auditHandler = new GetConsultationAuditQueryHandler(
            new GenericRepository<Consultation>(db),
            new GenericRepository<ConsultationAddendum>(db),
            new GenericRepository<AuditLog>(db));

        // 1. Doctor A creates an unfinalized consultation (older date) with private notes
        var consultAId = await createHandler.Handle(new CreateConsultationCommand
        {
            DoctorId = docA.Id,
            PatientId = patient.Id,
            ConsultationDate = DateTime.UtcNow.AddDays(-2),
            ChiefComplaint = "Persistent cough",
            Diagnosis = "Acute bronchitis",
            TreatmentPlan = "Hydration and rest",
            PrivateNotes = "Doctor A private differential note",
            PrescriptionItems = new List<CreateConsultationPrescriptionItemInput>
            {
                new() { MedicationName = "Dextromethorphan", Dosage = "10ml", Frequency = "TID", Duration = "5 days", SortOrder = 1 }
            },
            FinalizeImmediately = false
        }, CancellationToken.None);

        // 2. Doctor B reads patient history -> sees Doctor A's entry read-only and WITHOUT PrivateNotes
        var docBView1 = await historyHandler.Handle(new GetPatientConsultationHistoryQuery
        {
            PatientId = patient.Id,
            UserId = docB.Id,
            IsDoctor = true
        }, CancellationToken.None);

        docBView1.Should().HaveCount(1);
        docBView1[0].IsOwnConsultation.Should().BeFalse();
        docBView1[0].CanEdit.Should().BeFalse();
        docBView1[0].CanAmend.Should().BeFalse();
        docBView1[0].IsReadOnly.Should().BeTrue();
        docBView1[0].PrivateNotes.Should().BeNull();
        docBView1[0].Diagnosis.Should().Be("Acute bronchitis");

        // 3. Doctor B cannot edit, update prescription, finalize, amend, or delete Doctor A's consultation (all 403)
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            draftHandler.Handle(new SaveConsultationDraftCommand { ConsultationId = consultAId, DoctorId = docB.Id, Diagnosis = "Tampered" }, CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            rxHandler.Handle(new SavePrescriptionCommand { ConsultationId = consultAId, DoctorId = docB.Id, Items = new List<PrescriptionItemDto>() }, CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            finalizeHandler.Handle(new FinalizeConsultationCommand { ConsultationId = consultAId, DoctorId = docB.Id }, CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            deleteHandler.Handle(new DeleteConsultationCommand { ConsultationId = consultAId, DoctorId = docB.Id }, CancellationToken.None));

        // 4. Doctor B creates their OWN separate consultation -> Doctor A's remains completely untouched
        var consultBId = await createHandler.Handle(new CreateConsultationCommand
        {
            DoctorId = docB.Id,
            PatientId = patient.Id,
            ConsultationDate = DateTime.UtcNow,
            ChiefComplaint = "Elevated BP follow-up",
            Diagnosis = "Stage 1 Hypertension",
            TreatmentPlan = "Low sodium diet",
            PrivateNotes = "Doctor B private note",
            FinalizeImmediately = true
        }, CancellationToken.None);

        consultBId.Should().NotBe(consultAId);

        // 5. Doctor A reads timeline: sees both newest-first, sees Doctor B's as read-only without PrivateNotes, sees own PrivateNotes
        var docAView = await historyHandler.Handle(new GetPatientConsultationHistoryQuery
        {
            PatientId = patient.Id,
            UserId = docA.Id,
            IsDoctor = true
        }, CancellationToken.None);

        docAView.Should().HaveCount(2);
        docAView[0].Id.Should().Be(consultBId); // newest first
        docAView[0].IsOwnConsultation.Should().BeFalse();
        docAView[0].CanEdit.Should().BeFalse();
        docAView[0].PrivateNotes.Should().BeNull();

        docAView[1].Id.Should().Be(consultAId);
        docAView[1].IsOwnConsultation.Should().BeTrue();
        docAView[1].CanEdit.Should().BeTrue();
        docAView[1].PrivateNotes.Should().Be("Doctor A private differential note");

        // 6. Unauthorized Doctor C is blocked (403) from reading history or creating consultation
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            historyHandler.Handle(new GetPatientConsultationHistoryQuery { PatientId = patient.Id, UserId = docC.Id, IsDoctor = true }, CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            createHandler.Handle(new CreateConsultationCommand { PatientId = patient.Id, DoctorId = docC.Id, Diagnosis = "Unauthorized" }, CancellationToken.None));

        // 7. Doctor B's finalized consultation cannot be edited or deleted directly; Doctor B CAN add an addendum; Doctor A CANNOT add addendum to DocB's finalized entry
        await Assert.ThrowsAsync<ValidationException>(() =>
            draftHandler.Handle(new SaveConsultationDraftCommand { ConsultationId = consultBId, DoctorId = docB.Id, Diagnosis = "Changed" }, CancellationToken.None));

        await Assert.ThrowsAsync<ValidationException>(() =>
            deleteHandler.Handle(new DeleteConsultationCommand { ConsultationId = consultBId, DoctorId = docB.Id }, CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            addendumHandler.Handle(new AddConsultationAddendumCommand { ConsultationId = consultBId, DoctorId = docA.Id, Content = "Unauthorized amendment" }, CancellationToken.None));

        var addendumId = await addendumHandler.Handle(new AddConsultationAddendumCommand
        {
            ConsultationId = consultBId,
            DoctorId = docB.Id,
            Content = "Follow-up lipid panel ordered.",
            Reason = "Additional Lab Order"
        }, CancellationToken.None);

        var updatedView = await historyHandler.Handle(new GetPatientConsultationHistoryQuery
        {
            PatientId = patient.Id,
            UserId = docB.Id,
            IsDoctor = true
        }, CancellationToken.None);

        updatedView[0].Diagnosis.Should().Be("Stage 1 Hypertension"); // original preserved
        updatedView[0].Addenda.Should().ContainSingle(a => a.Id == addendumId && a.Content == "Follow-up lipid panel ordered.");

        // 8. Audit trail recorded actions for Consultation B & its addendum, and DocC is blocked from audit endpoint
        var auditLogs = await auditHandler.Handle(new GetConsultationAuditQuery
        {
            ConsultationId = consultBId,
            UserId = docB.Id,
            IsAdmin = false
        }, CancellationToken.None);
        auditLogs.Should().Contain(l => l.Action == "CreatedAndFinalized");
        auditLogs.Should().Contain(l => l.Action == "AddendumAdded");

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            auditHandler.Handle(new GetConsultationAuditQuery { ConsultationId = consultBId, UserId = docC.Id, IsAdmin = false }, CancellationToken.None));
    }

    [Fact]
    public async Task WhenPatientDisablesDataSharingConsent_DoctorSeesOnlyOwnConsultations()
    {
        using var db = TestDbContextHelper.CreateInMemoryDbContext();
        var (docA, docB, _, patient) = await SeedDoctorsAndPatientAsync(db, dataSharingConsent: false);

        var access = new PatientAccessService(
            new GenericRepository<DoctorPatient>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<Consultation>(db),
            new GenericRepository<PatientProfile>(db));
        var uow = new UnitOfWork(db);

        var createHandler = new CreateConsultationCommandHandler(
            new GenericRepository<PatientProfile>(db),
            new GenericRepository<Appointment>(db),
            new GenericRepository<Consultation>(db),
            new GenericRepository<Prescription>(db),
            new GenericRepository<AuditLog>(db),
            access,
            uow);

        await createHandler.Handle(new CreateConsultationCommand
        {
            DoctorId = docA.Id,
            PatientId = patient.Id,
            Diagnosis = "Doctor A Diagnosis"
        }, CancellationToken.None);

        await createHandler.Handle(new CreateConsultationCommand
        {
            DoctorId = docB.Id,
            PatientId = patient.Id,
            Diagnosis = "Doctor B Diagnosis"
        }, CancellationToken.None);

        var historyHandler = new GetPatientConsultationHistoryQueryHandler(
            new GenericRepository<Consultation>(db),
            access);

        var docBHistory = await historyHandler.Handle(new GetPatientConsultationHistoryQuery
        {
            PatientId = patient.Id,
            UserId = docB.Id,
            IsDoctor = true
        }, CancellationToken.None);

        docBHistory.Should().ContainSingle();
        docBHistory[0].Diagnosis.Should().Be("Doctor B Diagnosis");
    }
}

