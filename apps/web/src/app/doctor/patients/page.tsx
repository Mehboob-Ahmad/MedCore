"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { UserPlus, Users, FlaskConical, ArrowRight, Loader2, Search } from "lucide-react";
import { Button, Card, CardContent, CardHeader, CardTitle, Input } from "@medichp/ui";
import { useAuth } from "@/contexts/AuthContext";
import { DoctorService } from "@medichp/api-client";
import { INITIAL_MOCK_PATIENTS } from "@/lib/demoMockData";

interface PatientDirectoryItem {
  id: string;
  name: string;
  phoneNumber?: string;
  email?: string;
  age?: number | null;
  gender?: string | null;
  bloodGroup?: string | null;
  accountType?: number;
  totalConsultations?: number;
  lastConsultationDate?: string | null;
  lastDiagnosis?: string | null;
  chiefComplaint?: string;
  lastVisit?: string;
  allergies?: string[];
}

export default function DoctorPatientsPage() {
  const { user } = useAuth();
  const [patients, setPatients] = useState<PatientDirectoryItem[]>([]);
  const [searchTerm, setSearchTerm] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      if (user?.isDemoAccount) {
        setPatients(INITIAL_MOCK_PATIENTS);
        setLoading(false);
        return;
      }

      try {
        const res = await DoctorService.getPatients();
        if (res?.success && Array.isArray(res.data)) {
          setPatients(
            res.data.map((p: any) => ({
              id: p.patientId,
              name: p.fullName || "Patient",
              phoneNumber: p.phoneNumber,
              email: p.email,
              age: p.age,
              gender: p.gender,
              bloodGroup: p.bloodGroup,
              accountType: p.accountType,
              totalConsultations: p.totalConsultations ?? 0,
              lastConsultationDate: p.lastConsultationDate,
              lastDiagnosis: p.lastDiagnosis,
              lastVisit: p.lastConsultationDate
                ? new Date(p.lastConsultationDate).toLocaleDateString()
                : "No visits yet",
            }))
          );
        }
      } catch (err) {
        console.error("Failed to load patients", err);
      } finally {
        setLoading(false);
      }
    };
    load();
  }, [user]);

  const filtered = patients.filter((p) => {
    if (!searchTerm.trim()) return true;
    const q = searchTerm.toLowerCase();
    return (
      p.name.toLowerCase().includes(q) ||
      (p.phoneNumber || "").toLowerCase().includes(q) ||
      (p.lastDiagnosis || "").toLowerCase().includes(q)
    );
  });

  return (
    <div className="space-y-6 max-w-5xl mx-auto pb-12">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 dark:border-slate-800 pb-5">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-white">
            {user?.isDemoAccount ? "Mock Patients Directory (Demo)" : "My Patients"}
          </h1>
          <p className="text-sm text-slate-600 dark:text-slate-400 mt-1">
            {user?.isDemoAccount
              ? "Practice clinical workflows using isolated mock patient records."
              : "View patient records, longitudinal consultation history, and clinical plans."}
          </p>
        </div>
        <div className="flex gap-2">
          <Link href="/doctor/demo">
            <Button variant="outline" className="flex items-center gap-2">
              <FlaskConical className="w-4 h-4 text-amber-600" />
              <span>Practice Sandbox</span>
            </Button>
          </Link>
          {!user?.isDemoAccount && (
            <Link href="/doctor/patients/add">
              <Button className="flex items-center gap-2">
                <UserPlus className="w-4 h-4" />
                <span>Add Patient</span>
              </Button>
            </Link>
          )}
        </div>
      </div>

      <Card className="border border-slate-200 dark:border-slate-800 shadow-none">
        <CardHeader className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pb-4">
          <CardTitle className="flex items-center gap-2 text-base font-semibold text-slate-800 dark:text-slate-200">
            <Users className="w-5 h-5 text-[var(--color-primary-600)]" />
            <span>Patient Directory ({filtered.length})</span>
          </CardTitle>
          <div className="relative w-full sm:w-64">
            <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
            <Input
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Search name, phone, diagnosis..."
              className="pl-9 h-9 text-sm"
            />
          </div>
        </CardHeader>
        <CardContent>
          {loading ? (
            <div className="flex justify-center py-10">
              <Loader2 className="w-6 h-6 animate-spin text-slate-500" />
            </div>
          ) : filtered.length === 0 ? (
            <div className="text-center py-12">
              <Users className="w-10 h-10 text-slate-300 dark:text-slate-600 mx-auto mb-3" />
              <h3 className="text-base font-medium text-slate-900 dark:text-white">No patients found</h3>
              <p className="text-sm text-slate-500 mt-1 mb-5">
                Add a patient to your clinic or book an appointment to start building their medical history.
              </p>
              {!user?.isDemoAccount && (
                <Link href="/doctor/patients/add">
                  <Button variant="outline" size="sm">
                    <UserPlus className="w-4 h-4 mr-2" />
                    Add Your First Patient
                  </Button>
                </Link>
              )}
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {filtered.map((p) => (
                <div
                  key={p.id}
                  className="p-4 rounded-lg border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 flex flex-col justify-between gap-3"
                >
                  <div className="space-y-1.5">
                    <div className="flex items-start justify-between gap-2">
                      <div>
                        <h3 className="font-semibold text-slate-900 dark:text-white">{p.name}</h3>
                        {p.phoneNumber && (
                          <p className="text-xs text-slate-500 dark:text-slate-400">{p.phoneNumber}</p>
                        )}
                      </div>
                      {(p.age || p.gender || p.bloodGroup) && (
                        <span className="text-xs px-2 py-0.5 rounded bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-300 font-medium">
                          {[p.age ? `${p.age}y` : null, p.gender, p.bloodGroup].filter(Boolean).join(" • ")}
                        </span>
                      )}
                    </div>

                    {p.lastDiagnosis ? (
                      <p className="text-xs text-slate-700 dark:text-slate-300">
                        <span className="font-medium text-slate-500">Latest diagnosis:</span> {p.lastDiagnosis}
                      </p>
                    ) : p.chiefComplaint ? (
                      <p className="text-xs text-slate-600 dark:text-slate-400">{p.chiefComplaint}</p>
                    ) : null}

                    {p.allergies && p.allergies.length > 0 && (
                      <p className="text-xs text-rose-600 dark:text-rose-400">
                        Allergies: {p.allergies.join(", ")}
                      </p>
                    )}
                  </div>

                  <div className="flex items-center justify-between pt-2.5 border-t border-slate-100 dark:border-slate-800 text-xs">
                    <span className="text-slate-500 dark:text-slate-400">
                      {typeof p.totalConsultations === "number"
                        ? `${p.totalConsultations} consultation${p.totalConsultations === 1 ? "" : "s"} • Last: ${p.lastVisit}`
                        : `Last visit: ${p.lastVisit}`}
                    </span>
                    <Link
                      href={user?.isDemoAccount ? "/doctor/demo" : `/doctor/patients/${p.id}`}
                      className="inline-flex items-center gap-1 font-semibold text-[var(--color-primary-600)] dark:text-sky-400 hover:underline"
                    >
                      <span>{user?.isDemoAccount ? "Open Practice Case" : "Medical History"}</span>
                      <ArrowRight className="w-3.5 h-3.5" />
                    </Link>
                  </div>
                </div>
              ))}
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
