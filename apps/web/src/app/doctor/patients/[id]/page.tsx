"use client";

import { useEffect, useState, useCallback } from "react";
import { useParams } from "next/navigation";
import Link from "next/link";
import { Card, CardContent, CardHeader, CardTitle, Button, Input } from "@medichp/ui";
import { DoctorService, ConsultationService } from "@medichp/api-client";
import {
  User,
  ArrowLeft,
  Plus,
  Stethoscope,
  Calendar,
  Pill,
  FileText,
  Lock,
  CheckCircle2,
  Edit3,
  Trash2,
  AlertCircle,
  Loader2,
  FilePlus2,
} from "lucide-react";

interface PrescriptionItemInput {
  medicationName: string;
  strength?: string;
  dosage: string;
  frequency: string;
  duration: string;
  instructions?: string;
  sortOrder: number;
}

interface AddendumItem {
  id: string;
  addedByDoctorId: string;
  doctorName: string;
  content: string;
  reason: string;
  createdAt: string;
}

interface ConsultationEntry {
  id: string;
  doctorId: string;
  patientId: string;
  consultationDate: string;
  doctorName: string;
  doctorSpecialization?: string | null;
  patientName: string;
  chiefComplaint: string;
  symptoms: string;
  diagnosis: string;
  treatmentPlan: string;
  clinicalNotes?: string | null;
  privateNotes?: string | null;
  patientNotes?: string | null;
  visitType?: string | null;
  isFinalized: boolean;
  finalizedAt?: string | null;
  createdAt: string;
  isOwnConsultation: boolean;
  canEdit: boolean;
  canAmend: boolean;
  isReadOnly: boolean;
  prescriptions: Array<{
    id: string;
    issuedAt: string;
    notes?: string | null;
    items: Array<PrescriptionItemInput & { id: string }>;
  }>;
  addenda: AddendumItem[];
}

const emptyItem = (sortOrder: number): PrescriptionItemInput => ({
  medicationName: "",
  strength: "",
  dosage: "",
  frequency: "",
  duration: "",
  instructions: "",
  sortOrder,
});

const emptyConsultationForm = {
  visitType: "Consultation",
  chiefComplaint: "",
  symptoms: "",
  diagnosis: "",
  treatmentPlan: "",
  clinicalNotes: "",
  patientNotes: "",
  privateNotes: "",
  prescriptionNotes: "",
};

function formatConsultationDate(dateStr?: string | null): string {
  if (!dateStr) return "N/A";
  const dt = new Date(dateStr);
  if (Number.isNaN(dt.getTime())) return "N/A";
  return dt.toLocaleString("en-US", {
    weekday: "long",
    year: "numeric",
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export default function PatientMedicalHistoryPage() {
  const params = useParams();
  const patientId = params.id as string;

  const [summary, setSummary] = useState<any>(null);
  const [history, setHistory] = useState<ConsultationEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [actionBanner, setActionBanner] = useState<{ type: "success" | "error"; text: string } | null>(null);

  // Create new consultation state
  const [showNewForm, setShowNewForm] = useState(false);
  const [newForm, setNewForm] = useState(emptyConsultationForm);
  const [newItems, setNewItems] = useState<PrescriptionItemInput[]>([emptyItem(1)]);
  const [submittingNew, setSubmittingNew] = useState(false);

  // Edit own draft state
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editForm, setEditForm] = useState(emptyConsultationForm);
  const [editItems, setEditItems] = useState<PrescriptionItemInput[]>([]);
  const [savingEdit, setSavingEdit] = useState(false);

  // Addendum on own finalized consultation state
  const [amendingId, setAmendingId] = useState<string | null>(null);
  const [addendumReason, setAddendumReason] = useState("Clinical Amendment");
  const [addendumContent, setAddendumContent] = useState("");
  const [savingAddendum, setSavingAddendum] = useState(false);

  const [busyId, setBusyId] = useState<string | null>(null);

  const loadPatientData = useCallback(async () => {
    if (!patientId) return;
    try {
      setLoading(true);
      setError("");
      const [summaryRes, historyRes] = await Promise.all([
        DoctorService.getPatientClinicalSummary(patientId),
        ConsultationService.getPatientHistory(patientId),
      ]);

      if (summaryRes?.success) {
        setSummary(summaryRes.data);
      }
      if (historyRes?.success && Array.isArray(historyRes.data)) {
        setHistory(historyRes.data);
      }
    } catch (err: any) {
      setError(err.message || "Failed to load patient medical history.");
    } finally {
      setLoading(false);
    }
  }, [patientId]);

  useEffect(() => {
    loadPatientData();
  }, [loadPatientData]);

  const handleCreateConsultation = async (finalizeImmediately: boolean) => {
    if (!newForm.diagnosis.trim()) {
      setActionBanner({ type: "error", text: "Diagnosis is required to record a consultation." });
      return;
    }

    setSubmittingNew(true);
    setActionBanner(null);
    try {
      const validItems = newItems
        .filter((i) => i.medicationName.trim())
        .map((i, idx) => ({ ...i, sortOrder: idx + 1 }));

      await ConsultationService.create({
        patientId,
        visitType: newForm.visitType,
        chiefComplaint: newForm.chiefComplaint,
        symptoms: newForm.symptoms,
        diagnosis: newForm.diagnosis,
        treatmentPlan: newForm.treatmentPlan,
        clinicalNotes: newForm.clinicalNotes || undefined,
        patientNotes: newForm.patientNotes || undefined,
        privateNotes: newForm.privateNotes || undefined,
        prescriptionNotes: newForm.prescriptionNotes || undefined,
        prescriptionItems: validItems,
        finalizeImmediately,
      });

      setNewForm(emptyConsultationForm);
      setNewItems([emptyItem(1)]);
      setShowNewForm(false);
      setActionBanner({
        type: "success",
        text: finalizeImmediately
          ? "Consultation created and finalized."
          : "Draft consultation saved.",
      });
      await loadPatientData();
    } catch (err: any) {
      setActionBanner({ type: "error", text: err.message || "Failed to save consultation." });
    } finally {
      setSubmittingNew(false);
    }
  };

  const startEditingDraft = (c: ConsultationEntry) => {
    setAmendingId(null);
    setEditingId(c.id);
    const activeRx = c.prescriptions?.[0];
    setEditForm({
      visitType: c.visitType || "Consultation",
      chiefComplaint: c.chiefComplaint || "",
      symptoms: c.symptoms || "",
      diagnosis: c.diagnosis || "",
      treatmentPlan: c.treatmentPlan || "",
      clinicalNotes: c.clinicalNotes || "",
      patientNotes: c.patientNotes || "",
      privateNotes: c.privateNotes || "",
      prescriptionNotes: activeRx?.notes || "",
    });
    setEditItems(
      activeRx?.items?.length
        ? activeRx.items.map((item, idx) => ({
            medicationName: item.medicationName,
            strength: item.strength || "",
            dosage: item.dosage || "",
            frequency: item.frequency || "",
            duration: item.duration || "",
            instructions: item.instructions || "",
            sortOrder: idx + 1,
          }))
        : [emptyItem(1)]
    );
  };

  const handleSaveDraftEdit = async (consultationId: string) => {
    setSavingEdit(true);
    setActionBanner(null);
    try {
      await ConsultationService.saveDraft(consultationId, {
        visitType: editForm.visitType,
        chiefComplaint: editForm.chiefComplaint,
        symptoms: editForm.symptoms,
        diagnosis: editForm.diagnosis,
        treatmentPlan: editForm.treatmentPlan,
        clinicalNotes: editForm.clinicalNotes || undefined,
        patientNotes: editForm.patientNotes || undefined,
        privateNotes: editForm.privateNotes || undefined,
      });

      const validItems = editItems
        .filter((i) => i.medicationName.trim())
        .map((i, idx) => ({ ...i, sortOrder: idx + 1 }));

      if (validItems.length > 0 || editForm.prescriptionNotes.trim()) {
        await ConsultationService.savePrescription(consultationId, {
          notes: editForm.prescriptionNotes || undefined,
          items: validItems,
        });
      }

      setEditingId(null);
      setActionBanner({ type: "success", text: "Draft consultation updated." });
      await loadPatientData();
    } catch (err: any) {
      setActionBanner({ type: "error", text: err.message || "Failed to update draft." });
    } finally {
      setSavingEdit(false);
    }
  };

  const handleFinalize = async (consultationId: string) => {
    setBusyId(consultationId);
    setActionBanner(null);
    try {
      await ConsultationService.finalize(consultationId);
      setEditingId(null);
      setActionBanner({ type: "success", text: "Consultation finalized and locked for immutability." });
      await loadPatientData();
    } catch (err: any) {
      setActionBanner({ type: "error", text: err.message || "Failed to finalize consultation." });
    } finally {
      setBusyId(null);
    }
  };

  const handleDeleteDraft = async (consultationId: string) => {
    if (!confirm("Delete this draft consultation? Finalized records cannot be deleted.")) return;
    setBusyId(consultationId);
    setActionBanner(null);
    try {
      await ConsultationService.deleteDraft(consultationId);
      setEditingId(null);
      setActionBanner({ type: "success", text: "Draft consultation removed." });
      await loadPatientData();
    } catch (err: any) {
      setActionBanner({ type: "error", text: err.message || "Failed to delete draft." });
    } finally {
      setBusyId(null);
    }
  };

  const handleAddAddendum = async (consultationId: string) => {
    if (addendumContent.trim().length < 3) {
      setActionBanner({ type: "error", text: "Addendum text must be at least 3 characters." });
      return;
    }
    setSavingAddendum(true);
    setActionBanner(null);
    try {
      await ConsultationService.addAddendum(
        consultationId,
        addendumContent.trim(),
        addendumReason.trim() || "Clinical Amendment"
      );
      setAmendingId(null);
      setAddendumReason("Clinical Amendment");
      setAddendumContent("");
      setActionBanner({ type: "success", text: "Addendum appended to consultation record." });
      await loadPatientData();
    } catch (err: any) {
      setActionBanner({ type: "error", text: err.message || "Failed to append addendum." });
    } finally {
      setSavingAddendum(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center p-12 text-slate-500 gap-2">
        <Loader2 className="w-5 h-5 animate-spin" />
        <span>Loading patient medical history...</span>
      </div>
    );
  }

  if (error) {
    return (
      <div className="max-w-3xl mx-auto p-6 rounded-lg border border-red-200 bg-red-50 text-red-700 text-sm space-y-3">
        <div className="flex items-center gap-2 font-semibold">
          <AlertCircle className="w-4 h-4" />
          <span>Access or Load Error</span>
        </div>
        <p>{error}</p>
        <Link href="/doctor/patients" className="inline-block text-[var(--color-primary-600)] underline">
          Return to Patient Directory
        </Link>
      </div>
    );
  }

  return (
    <div className="space-y-6 max-w-5xl mx-auto pb-12">
      {/* Top Bar */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 dark:border-slate-800 pb-5">
        <div className="flex items-center gap-4">
          <Link
            href="/doctor/patients"
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-md border border-slate-300 dark:border-slate-700 text-sm font-medium text-slate-700 dark:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800"
          >
            <ArrowLeft className="w-4 h-4" />
            <span>Patients</span>
          </Link>
          <div className="w-12 h-12 rounded-full bg-slate-100 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 flex items-center justify-center text-[var(--color-primary-600)] shrink-0">
            <User className="w-6 h-6" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-slate-900 dark:text-white">
              {summary?.fullName || "Patient Medical Record"}
            </h1>
            <p className="text-xs text-slate-500 dark:text-slate-400">
              {summary?.age ? `${summary.age} yrs` : "Age N/A"} &bull; {summary?.gender || "Unknown"} &bull; Blood Group:{" "}
              <span className="font-semibold text-slate-700 dark:text-slate-300">{summary?.bloodGroup || "Unknown"}</span>
            </p>
          </div>
        </div>

        <Button
          type="button"
          onClick={() => {
            setShowNewForm((v) => !v);
            setActionBanner(null);
          }}
          className="self-start sm:self-auto"
        >
          <Plus className="w-4 h-4 mr-2" />
          {showNewForm ? "Close Form" : "Add New Consultation"}
        </Button>
      </div>

      {actionBanner && (
        <div
          className={`p-3.5 rounded-md text-sm font-medium border ${
            actionBanner.type === "success"
              ? "bg-emerald-50 text-emerald-800 border-emerald-200 dark:bg-emerald-950/30 dark:text-emerald-300 dark:border-emerald-900"
              : "bg-red-50 text-red-700 border-red-200 dark:bg-red-950/30 dark:text-red-300 dark:border-red-900"
          }`}
        >
          {actionBanner.text}
        </div>
      )}

      {/* Patient Clinical Summary */}
      <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
        <CardHeader className="pb-3">
          <CardTitle className="text-base font-semibold flex items-center gap-2 text-slate-900 dark:text-white">
            <FileText className="w-4 h-4 text-[var(--color-primary-600)]" />
            <span>Patient Clinical Summary</span>
          </CardTitle>
        </CardHeader>
        <CardContent className="grid grid-cols-1 md:grid-cols-4 gap-4 text-sm">
          <div className="p-3 rounded-md bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800">
            <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Known Allergies</p>
            <p className="mt-1 font-medium text-slate-900 dark:text-white">
              {summary?.knownAllergies?.length ? summary.knownAllergies.join(", ") : "None recorded"}
            </p>
          </div>

          <div className="p-3 rounded-md bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800">
            <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Chronic Conditions</p>
            <p className="mt-1 font-medium text-slate-900 dark:text-white">
              {summary?.chronicConditions?.length ? summary.chronicConditions.join(", ") : "None recorded"}
            </p>
          </div>

          <div className="p-3 rounded-md bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800">
            <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Ongoing Medications</p>
            <p className="mt-1 font-medium text-slate-900 dark:text-white">
              {summary?.currentMedications?.length ? summary.currentMedications.join(", ") : "None recorded"}
            </p>
          </div>

          <div className="p-3 rounded-md bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800">
            <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Emergency Contact</p>
            <p className="mt-1 font-medium text-slate-900 dark:text-white">
              {summary?.emergencyContact
                ? `${summary.emergencyContact.name} (${summary.emergencyContact.relationship}) • ${summary.emergencyContact.phoneNumber}`
                : "Not provided"}
            </p>
          </div>
        </CardContent>
      </Card>

      {/* Add New Consultation Form (Always creates a new doctor-owned record) */}
      {showNewForm && (
        <Card className="border-2 border-[var(--color-primary-600)]/40 bg-white dark:bg-slate-900 shadow-none">
          <CardHeader className="pb-3 border-b border-slate-200 dark:border-slate-800">
            <CardTitle className="text-base font-semibold flex items-center gap-2 text-slate-900 dark:text-white">
              <Stethoscope className="w-5 h-5 text-[var(--color-primary-600)]" />
              <span>New Consultation Record</span>
            </CardTitle>
            <p className="text-xs text-slate-500 dark:text-slate-400 mt-1">
              Creates a new timestamped record attributed to you. Previous consultations by other doctors are never overwritten.
            </p>
          </CardHeader>
          <CardContent className="pt-5 space-y-4">
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Diagnosis *</label>
                <Input
                  required
                  placeholder="Primary clinical diagnosis"
                  value={newForm.diagnosis}
                  onChange={(e) => setNewForm({ ...newForm, diagnosis: e.target.value })}
                />
              </div>
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Visit Type</label>
                <select
                  value={newForm.visitType}
                  onChange={(e) => setNewForm({ ...newForm, visitType: e.target.value })}
                  className="w-full h-10 rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 text-slate-900 dark:text-white px-3 text-sm"
                >
                  <option value="Consultation">Consultation</option>
                  <option value="Initial">Initial Assessment</option>
                  <option value="Follow-up">Follow-up</option>
                  <option value="Urgent">Urgent Care</option>
                </select>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Chief Complaint</label>
                <Input
                  placeholder="Main reason for visit"
                  value={newForm.chiefComplaint}
                  onChange={(e) => setNewForm({ ...newForm, chiefComplaint: e.target.value })}
                />
              </div>
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Symptoms</label>
                <Input
                  placeholder="Reported symptoms & duration"
                  value={newForm.symptoms}
                  onChange={(e) => setNewForm({ ...newForm, symptoms: e.target.value })}
                />
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Treatment Plan</label>
                <textarea
                  rows={2}
                  placeholder="Recommended treatment & care plan"
                  value={newForm.treatmentPlan}
                  onChange={(e) => setNewForm({ ...newForm, treatmentPlan: e.target.value })}
                  className="w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 p-2.5 text-sm"
                />
              </div>
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Clinical Notes</label>
                <textarea
                  rows={2}
                  placeholder="Objective findings & examination notes"
                  value={newForm.clinicalNotes}
                  onChange={(e) => setNewForm({ ...newForm, clinicalNotes: e.target.value })}
                  className="w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 p-2.5 text-sm"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">Patient Instructions</label>
                <Input
                  placeholder="Guidance visible to patient"
                  value={newForm.patientNotes}
                  onChange={(e) => setNewForm({ ...newForm, patientNotes: e.target.value })}
                />
              </div>
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700 dark:text-slate-300">
                  Private Doctor Notes (Hidden from other doctors &amp; patient)
                </label>
                <Input
                  placeholder="Private clinical observations"
                  value={newForm.privateNotes}
                  onChange={(e) => setNewForm({ ...newForm, privateNotes: e.target.value })}
                />
              </div>
            </div>

            {/* Prescription Builder */}
            <div className="pt-2 border-t border-slate-200 dark:border-slate-800 space-y-3">
              <div className="flex items-center justify-between">
                <label className="text-xs font-semibold uppercase tracking-wider text-slate-600 dark:text-slate-300 flex items-center gap-1.5">
                  <Pill className="w-4 h-4 text-[var(--color-primary-600)]" />
                  <span>Prescription Items</span>
                </label>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setNewItems([...newItems, emptyItem(newItems.length + 1)])}
                >
                  <Plus className="w-3.5 h-3.5 mr-1" /> Add Medication
                </Button>
              </div>

              {newItems.map((item, idx) => (
                <div key={idx} className="grid grid-cols-1 sm:grid-cols-5 gap-2">
                  <Input
                    placeholder="Medication"
                    value={item.medicationName}
                    onChange={(e) => {
                      const next = [...newItems];
                      next[idx] = { ...next[idx], medicationName: e.target.value };
                      setNewItems(next);
                    }}
                  />
                  <Input
                    placeholder="Strength (e.g. 500mg)"
                    value={item.strength}
                    onChange={(e) => {
                      const next = [...newItems];
                      next[idx] = { ...next[idx], strength: e.target.value };
                      setNewItems(next);
                    }}
                  />
                  <Input
                    placeholder="Dosage (e.g. 1 tab)"
                    value={item.dosage}
                    onChange={(e) => {
                      const next = [...newItems];
                      next[idx] = { ...next[idx], dosage: e.target.value };
                      setNewItems(next);
                    }}
                  />
                  <Input
                    placeholder="Frequency (e.g. BID)"
                    value={item.frequency}
                    onChange={(e) => {
                      const next = [...newItems];
                      next[idx] = { ...next[idx], frequency: e.target.value };
                      setNewItems(next);
                    }}
                  />
                  <Input
                    placeholder="Duration (e.g. 7 days)"
                    value={item.duration}
                    onChange={(e) => {
                      const next = [...newItems];
                      next[idx] = { ...next[idx], duration: e.target.value };
                      setNewItems(next);
                    }}
                  />
                </div>
              ))}
            </div>

            <div className="flex flex-wrap justify-end gap-3 pt-2">
              <Button
                type="button"
                variant="outline"
                disabled={submittingNew}
                onClick={() => handleCreateConsultation(false)}
              >
                {submittingNew ? "Saving..." : "Save as Draft"}
              </Button>
              <Button
                type="button"
                disabled={submittingNew}
                onClick={() => handleCreateConsultation(true)}
              >
                <CheckCircle2 className="w-4 h-4 mr-1.5" />
                {submittingNew ? "Saving..." : "Save & Finalize Consultation"}
              </Button>
            </div>
          </CardContent>
        </Card>
      )}

      {/* Chronological Medical History Timeline (Newest First) */}
      <div className="space-y-4">
        <div className="flex items-center justify-between">
          <h2 className="text-lg font-semibold text-slate-900 dark:text-white flex items-center gap-2">
            <Calendar className="w-5 h-5 text-[var(--color-primary-600)]" />
            <span>Patient Medical History ({history.length})</span>
          </h2>
          <span className="text-xs text-slate-500 dark:text-slate-400">
            Ordered newest first &bull; Doctor-owned records
          </span>
        </div>

        {history.length === 0 ? (
          <Card className="border border-slate-200 dark:border-slate-800 shadow-none">
            <CardContent className="p-8 text-center text-sm text-slate-500 dark:text-slate-400">
              No consultation records documented for this patient yet. Use &ldquo;Add New Consultation&rdquo; to begin.
            </CardContent>
          </Card>
        ) : (
          <div className="space-y-4">
            {history.map((c) => {
              const isEditingThis = editingId === c.id;
              const isAmendingThis = amendingId === c.id;

              return (
                <Card
                  key={c.id}
                  className={`border shadow-none bg-white dark:bg-slate-900 ${
                    c.isOwnConsultation
                      ? "border-slate-300 dark:border-slate-700"
                      : "border-slate-200 dark:border-slate-800 bg-slate-50/50 dark:bg-slate-900/70"
                  }`}
                >
                  <CardHeader className="pb-3 border-b border-slate-200 dark:border-slate-800">
                    <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
                      <div>
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-semibold text-slate-900 dark:text-white">{c.doctorName}</span>
                          {c.doctorSpecialization && (
                            <span className="text-xs text-slate-500 dark:text-slate-400">
                              ({c.doctorSpecialization})
                            </span>
                          )}
                          {c.isOwnConsultation ? (
                            <span className="px-2 py-0.5 rounded text-xs font-medium bg-sky-50 text-sky-800 border border-sky-200 dark:bg-sky-950/40 dark:text-sky-300 dark:border-sky-800">
                              My Consultation
                            </span>
                          ) : (
                            <span className="px-2 py-0.5 rounded text-xs font-medium bg-slate-100 text-slate-700 border border-slate-200 dark:bg-slate-800 dark:text-slate-300 dark:border-slate-700">
                              Previous Consultation &bull; Read Only
                            </span>
                          )}
                          {c.isFinalized ? (
                            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs font-medium bg-emerald-50 text-emerald-700 border border-emerald-200 dark:bg-emerald-950/30 dark:text-emerald-300 dark:border-emerald-900">
                              <Lock className="w-3 h-3" /> Finalized
                            </span>
                          ) : (
                            <span className="px-2 py-0.5 rounded text-xs font-medium bg-amber-50 text-amber-800 border border-amber-200 dark:bg-amber-950/30 dark:text-amber-300 dark:border-amber-900">
                              Draft
                            </span>
                          )}
                        </div>
                        <p className="text-xs text-slate-500 dark:text-slate-400 mt-1">
                          {formatConsultationDate(c.consultationDate || c.createdAt)}
                          {c.visitType ? ` • ${c.visitType}` : ""}
                        </p>
                      </div>

                      {/* Strict Ownership Controls */}
                      {c.isOwnConsultation && (
                        <div className="flex flex-wrap items-center gap-2">
                          {c.canEdit && !isEditingThis && (
                            <>
                              <Button
                                type="button"
                                variant="outline"
                                size="sm"
                                onClick={() => startEditingDraft(c)}
                              >
                                <Edit3 className="w-3.5 h-3.5 mr-1" /> Edit Draft
                              </Button>
                              <Button
                                type="button"
                                size="sm"
                                disabled={busyId === c.id}
                                onClick={() => handleFinalize(c.id)}
                              >
                                <CheckCircle2 className="w-3.5 h-3.5 mr-1" /> Finalize
                              </Button>
                              <Button
                                type="button"
                                variant="outline"
                                size="sm"
                                disabled={busyId === c.id}
                                onClick={() => handleDeleteDraft(c.id)}
                                className="text-red-600 border-red-200 hover:bg-red-50"
                              >
                                <Trash2 className="w-3.5 h-3.5" />
                              </Button>
                            </>
                          )}
                          {c.canAmend && (
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                setAmendingId(isAmendingThis ? null : c.id);
                                setAddendumContent("");
                              }}
                            >
                              <FilePlus2 className="w-3.5 h-3.5 mr-1" />
                              {isAmendingThis ? "Cancel Amendment" : "Add Addendum"}
                            </Button>
                          )}
                        </div>
                      )}
                    </div>
                  </CardHeader>

                  <CardContent className="pt-4 space-y-4 text-sm">
                    {isEditingThis && c.canEdit ? (
                      <div className="space-y-4 p-4 rounded-md border border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-800/30">
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                          <div>
                            <label className="text-xs font-medium text-slate-600">Diagnosis</label>
                            <Input
                              value={editForm.diagnosis}
                              onChange={(e) => setEditForm({ ...editForm, diagnosis: e.target.value })}
                            />
                          </div>
                          <div>
                            <label className="text-xs font-medium text-slate-600">Chief Complaint</label>
                            <Input
                              value={editForm.chiefComplaint}
                              onChange={(e) => setEditForm({ ...editForm, chiefComplaint: e.target.value })}
                            />
                          </div>
                        </div>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                          <div>
                            <label className="text-xs font-medium text-slate-600">Treatment Plan</label>
                            <textarea
                              rows={2}
                              value={editForm.treatmentPlan}
                              onChange={(e) => setEditForm({ ...editForm, treatmentPlan: e.target.value })}
                              className="w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 p-2 text-sm"
                            />
                          </div>
                          <div>
                            <label className="text-xs font-medium text-slate-600">Clinical Notes</label>
                            <textarea
                              rows={2}
                              value={editForm.clinicalNotes}
                              onChange={(e) => setEditForm({ ...editForm, clinicalNotes: e.target.value })}
                              className="w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 p-2 text-sm"
                            />
                          </div>
                        </div>

                        <div className="space-y-2">
                          <div className="flex items-center justify-between">
                            <span className="text-xs font-semibold text-slate-700 dark:text-slate-300">
                              Update Prescription Items
                            </span>
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => setEditItems([...editItems, emptyItem(editItems.length + 1)])}
                            >
                              + Item
                            </Button>
                          </div>
                          {editItems.map((it, idx) => (
                            <div key={idx} className="grid grid-cols-1 sm:grid-cols-5 gap-2">
                              <Input
                                placeholder="Medication"
                                value={it.medicationName}
                                onChange={(e) => {
                                  const next = [...editItems];
                                  next[idx] = { ...next[idx], medicationName: e.target.value };
                                  setEditItems(next);
                                }}
                              />
                              <Input
                                placeholder="Strength"
                                value={it.strength}
                                onChange={(e) => {
                                  const next = [...editItems];
                                  next[idx] = { ...next[idx], strength: e.target.value };
                                  setEditItems(next);
                                }}
                              />
                              <Input
                                placeholder="Dosage"
                                value={it.dosage}
                                onChange={(e) => {
                                  const next = [...editItems];
                                  next[idx] = { ...next[idx], dosage: e.target.value };
                                  setEditItems(next);
                                }}
                              />
                              <Input
                                placeholder="Frequency"
                                value={it.frequency}
                                onChange={(e) => {
                                  const next = [...editItems];
                                  next[idx] = { ...next[idx], frequency: e.target.value };
                                  setEditItems(next);
                                }}
                              />
                              <Input
                                placeholder="Duration"
                                value={it.duration}
                                onChange={(e) => {
                                  const next = [...editItems];
                                  next[idx] = { ...next[idx], duration: e.target.value };
                                  setEditItems(next);
                                }}
                              />
                            </div>
                          ))}
                        </div>

                        <div className="flex justify-end gap-2">
                          <Button type="button" variant="outline" size="sm" onClick={() => setEditingId(null)}>
                            Cancel
                          </Button>
                          <Button
                            type="button"
                            size="sm"
                            disabled={savingEdit}
                            onClick={() => handleSaveDraftEdit(c.id)}
                          >
                            {savingEdit ? "Saving..." : "Save Changes"}
                          </Button>
                        </div>
                      </div>
                    ) : (
                      <>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                          <div>
                            <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Diagnosis</p>
                            <p className="font-semibold text-slate-900 dark:text-white mt-0.5">
                              {c.diagnosis || "Pending diagnosis"}
                            </p>
                          </div>
                          {c.chiefComplaint && (
                            <div>
                              <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Chief Complaint</p>
                              <p className="text-slate-800 dark:text-slate-200 mt-0.5">{c.chiefComplaint}</p>
                            </div>
                          )}
                        </div>

                        {(c.symptoms || c.treatmentPlan || c.clinicalNotes || c.patientNotes) && (
                          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 pt-1">
                            {c.symptoms && (
                              <div>
                                <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Symptoms</p>
                                <p className="text-slate-700 dark:text-slate-300 mt-0.5">{c.symptoms}</p>
                              </div>
                            )}
                            {c.treatmentPlan && (
                              <div>
                                <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Treatment Plan</p>
                                <p className="text-slate-700 dark:text-slate-300 mt-0.5">{c.treatmentPlan}</p>
                              </div>
                            )}
                            {c.clinicalNotes && (
                              <div className="md:col-span-2">
                                <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Clinical Notes</p>
                                <p className="text-slate-700 dark:text-slate-300 mt-1 p-2.5 rounded bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800">
                                  {c.clinicalNotes}
                                </p>
                              </div>
                            )}
                            {c.patientNotes && (
                              <div className="md:col-span-2">
                                <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Patient Instructions</p>
                                <p className="text-slate-700 dark:text-slate-300 mt-0.5">{c.patientNotes}</p>
                              </div>
                            )}
                          </div>
                        )}

                        {/* Private Notes - visible strictly to authoring doctor */}
                        {c.isOwnConsultation && c.privateNotes && (
                          <div className="p-2.5 rounded border border-amber-200 bg-amber-50/60 dark:bg-amber-950/20 dark:border-amber-900">
                            <p className="text-xs font-semibold text-amber-800 dark:text-amber-300">
                              Private Note (Author Only)
                            </p>
                            <p className="text-xs text-amber-900 dark:text-amber-200 mt-0.5">{c.privateNotes}</p>
                          </div>
                        )}

                        {/* Prescriptions */}
                        {c.prescriptions && c.prescriptions.length > 0 && (
                          <div className="pt-2 border-t border-slate-100 dark:border-slate-800 space-y-2">
                            <p className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400 flex items-center gap-1.5">
                              <Pill className="w-3.5 h-3.5 text-[var(--color-primary-600)]" />
                              <span>Prescription</span>
                            </p>
                            {c.prescriptions.map((rx) => (
                              <div key={rx.id} className="space-y-1.5">
                                {rx.items.length > 0 ? (
                                  <div className="overflow-x-auto border border-slate-200 dark:border-slate-800 rounded-md">
                                    <table className="w-full text-xs text-left">
                                      <thead className="bg-slate-50 dark:bg-slate-800/60 text-slate-600 dark:text-slate-300">
                                        <tr>
                                          <th className="px-3 py-2 font-medium">Medication</th>
                                          <th className="px-3 py-2 font-medium">Dosage</th>
                                          <th className="px-3 py-2 font-medium">Frequency</th>
                                          <th className="px-3 py-2 font-medium">Duration</th>
                                        </tr>
                                      </thead>
                                      <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                                        {rx.items.map((item) => (
                                          <tr key={item.id}>
                                            <td className="px-3 py-2 font-medium text-slate-900 dark:text-white">
                                              {item.medicationName} {item.strength ? `(${item.strength})` : ""}
                                            </td>
                                            <td className="px-3 py-2 text-slate-700 dark:text-slate-300">{item.dosage}</td>
                                            <td className="px-3 py-2 text-slate-700 dark:text-slate-300">{item.frequency}</td>
                                            <td className="px-3 py-2 text-slate-700 dark:text-slate-300">{item.duration}</td>
                                          </tr>
                                        ))}
                                      </tbody>
                                    </table>
                                  </div>
                                ) : null}
                                {rx.notes && <p className="text-xs text-slate-500">Rx Notes: {rx.notes}</p>}
                              </div>
                            ))}
                          </div>
                        )}

                        {/* Appended Addenda */}
                        {c.addenda && c.addenda.length > 0 && (
                          <div className="pt-2 border-t border-slate-100 dark:border-slate-800 space-y-2">
                            <p className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                              Clinical Addenda
                            </p>
                            {c.addenda.map((a) => (
                              <div
                                key={a.id}
                                className="p-3 rounded border border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-800/40 text-xs space-y-1"
                              >
                                <div className="flex items-center justify-between text-slate-500 dark:text-slate-400">
                                  <span className="font-medium text-slate-700 dark:text-slate-200">
                                    {a.doctorName} &bull; {a.reason}
                                  </span>
                                  <span>{formatConsultationDate(a.createdAt)}</span>
                                </div>
                                <p className="text-slate-800 dark:text-slate-200">{a.content}</p>
                              </div>
                            ))}
                          </div>
                        )}

                        {/* Inline Addendum Form (Own Finalized Consultation Only) */}
                        {isAmendingThis && c.canAmend && (
                          <div className="p-3.5 rounded-md border border-slate-300 dark:border-slate-700 bg-slate-50 dark:bg-slate-800/40 space-y-3">
                            <p className="text-xs font-semibold text-slate-800 dark:text-slate-200">
                              Append Addendum (Original finalized record remains intact)
                            </p>
                            <Input
                              placeholder="Reason for amendment"
                              value={addendumReason}
                              onChange={(e) => setAddendumReason(e.target.value)}
                            />
                            <textarea
                              rows={2}
                              placeholder="Enter clinical addendum or correction notes..."
                              value={addendumContent}
                              onChange={(e) => setAddendumContent(e.target.value)}
                              className="w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 p-2.5 text-sm"
                            />
                            <div className="flex justify-end gap-2">
                              <Button
                                type="button"
                                variant="outline"
                                size="sm"
                                onClick={() => setAmendingId(null)}
                              >
                                Cancel
                              </Button>
                              <Button
                                type="button"
                                size="sm"
                                disabled={savingAddendum}
                                onClick={() => handleAddAddendum(c.id)}
                              >
                                {savingAddendum ? "Appending..." : "Append Addendum"}
                              </Button>
                            </div>
                          </div>
                        )}
                      </>
                    )}
                  </CardContent>
                </Card>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}
