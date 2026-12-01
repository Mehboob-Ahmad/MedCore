"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { UserPlus, Users, FlaskConical, ArrowRight, Loader2 } from "lucide-react";
import { Button, Card, CardContent, CardHeader, CardTitle } from "@medichp/ui";
import { useAuth } from "@/contexts/AuthContext";
import { DoctorService } from "@medichp/api-client";
import { INITIAL_MOCK_PATIENTS } from "@/lib/demoMockData";

export default function DoctorPatientsPage() {
  const { user } = useAuth();
  const [patients, setPatients] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      if (user?.isDemoAccount) {
        setPatients(INITIAL_MOCK_PATIENTS);
        setLoading(false);
        return;
      }

      try {
        const res = await DoctorService.getAppointments();
        if (res?.success && Array.isArray(res.data)) {
          const map = new Map<string, any>();
          for (const apt of res.data) {
            if (apt.patientId && !map.has(apt.patientId)) {
              map.set(apt.patientId, {
                id: apt.patientId,
                name: apt.patientName || "Patient",
                chiefComplaint: apt.bookingNote || "Appointment patient",
                lastVisit: apt.scheduledAt ? new Date(apt.scheduledAt).toLocaleDateString() : "N/A",
              });
            }
          }
          setPatients(Array.from(map.values()));
        }
      } catch (err) {
        console.error("Failed to load patients", err);
      } finally {
        setLoading(false);
      }
    };
    load();
  }, [user]);

  return (
    <div className="space-y-6 max-w-5xl mx-auto pb-12">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-gray-200 dark:border-slate-800 pb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
            {user?.isDemoAccount ? "Mock Patients Directory (Demo)" : "My Patients"}
          </h1>
          <p className="text-gray-500">
            {user?.isDemoAccount
              ? "Practice clinical workflows using isolated mock patient records."
              : "Manage and view your patients."}
          </p>
        </div>
        <div className="flex gap-2">
          <Link href="/doctor/demo">
            <Button variant="outline" className="flex items-center gap-2">
              <FlaskConical className="w-4 h-4 text-amber-500" />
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

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2 text-gray-700 dark:text-gray-300">
            <Users className="w-5 h-5 text-indigo-500" />
            Patient Directory
          </CardTitle>
        </CardHeader>
        <CardContent>
          {loading ? (
            <div className="flex justify-center py-10">
              <Loader2 className="w-6 h-6 animate-spin text-gray-500" />
            </div>
          ) : patients.length === 0 ? (
            <div className="text-center py-12">
              <Users className="w-12 h-12 text-gray-300 dark:text-gray-600 mx-auto mb-4" />
              <h3 className="text-lg font-medium text-gray-900 dark:text-white">No patients found</h3>
              <p className="text-gray-500 mt-1 mb-6">
                You haven&apos;t added any patients yet or none are assigned to you.
              </p>
              <Link href="/doctor/patients/add">
                <Button variant="outline">
                  <UserPlus className="w-4 h-4 mr-2" />
                  Add Your First Patient
                </Button>
              </Link>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {patients.map((p) => (
                <div
                  key={p.id}
                  className="p-4 rounded-xl border border-gray-200 dark:border-slate-700 bg-slate-50/50 dark:bg-slate-800/40 flex flex-col justify-between gap-3"
                >
                  <div>
                    <div className="flex items-center justify-between gap-2">
                      <h3 className="font-bold text-gray-900 dark:text-white">{p.name}</h3>
                      {p.bloodGroup && (
                        <span className="text-xs px-2 py-0.5 rounded bg-sky-100 dark:bg-sky-900/40 text-[var(--color-primary-600)] font-semibold">
                          {p.age}y • {p.gender} • {p.bloodGroup}
                        </span>
                      )}
                    </div>
                    <p className="text-xs text-gray-600 dark:text-gray-400 mt-1">{p.chiefComplaint}</p>
                    {p.allergies && (
                      <p className="text-xs text-rose-600 dark:text-rose-400 mt-1">
                        Allergies: {p.allergies.join(", ")}
                      </p>
                    )}
                  </div>
                  <div className="flex items-center justify-between pt-2 border-t border-gray-200 dark:border-slate-700 text-xs">
                    <span className="text-gray-500">Last visit: {p.lastVisit}</span>
                    <Link
                      href={user?.isDemoAccount ? "/doctor/demo" : `/doctor/patients/${p.id}`}
                      className="inline-flex items-center gap-1 font-semibold text-[var(--color-primary-600)] hover:underline"
                    >
                      <span>{user?.isDemoAccount ? "Open Practice Case" : "Clinical Summary"}</span>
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
