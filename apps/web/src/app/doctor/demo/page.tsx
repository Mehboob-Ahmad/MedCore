"use client";

import { useState } from "react";
import { Card, CardContent, CardHeader, CardTitle, Button, Input } from "@medichp/ui";
import {
  FlaskConical,
  Users,
  Stethoscope,
  Pill,
  Calendar,
  MessageSquare,
  Plus,
  Trash2,
  RotateCcw,
  CheckCircle2,
  AlertTriangle,
  Send,
  Activity,
} from "lucide-react";
import {
  INITIAL_MOCK_PATIENTS,
  INITIAL_MOCK_APPOINTMENTS,
  INITIAL_MOCK_CHATS,
  type MockPatient,
  type MockMedication,
} from "@/lib/demoMockData";

export default function DoctorDemoSandboxPage() {
  const [patients, setPatients] = useState<MockPatient[]>(INITIAL_MOCK_PATIENTS);
  const [appointments, setAppointments] = useState(INITIAL_MOCK_APPOINTMENTS);
  const [chats, setChats] = useState(INITIAL_MOCK_CHATS);

  const [activeTab, setActiveTab] = useState<"treatments" | "schedule" | "messages">("treatments");
  const [selectedPatientId, setSelectedPatientId] = useState<string>(INITIAL_MOCK_PATIENTS[0].id);

  const selectedPatient = patients.find((p) => p.id === selectedPatientId) || patients[0];

  const [diagnosis, setDiagnosis] = useState(selectedPatient.defaultDiagnosis);
  const [treatmentPlan, setTreatmentPlan] = useState(selectedPatient.defaultTreatmentPlan);
  const [prescriptions, setPrescriptions] = useState<MockMedication[]>(selectedPatient.defaultPrescriptions);
  const [savedNotice, setSavedNotice] = useState("");
  const [practiceHistory, setPracticeHistory] = useState<
    Array<{ id: string; patientName: string; diagnosis: string; medicationsCount: number; savedAt: string }>
  >([]);

  const [activeChatId, setActiveChatId] = useState(INITIAL_MOCK_CHATS[0].id);
  const [chatReply, setChatReply] = useState("");

  const handleSelectPatient = (p: MockPatient) => {
    setSelectedPatientId(p.id);
    setDiagnosis(p.defaultDiagnosis);
    setTreatmentPlan(p.defaultTreatmentPlan);
    setPrescriptions([...p.defaultPrescriptions]);
    setSavedNotice("");
  };

  const handleAddMedication = () => {
    setPrescriptions((prev) => [...prev, { name: "", dosage: "", frequency: "", duration: "7 days" }]);
  };

  const handleUpdateMedication = (idx: number, field: keyof MockMedication, value: string) => {
    setPrescriptions((prev) => prev.map((m, i) => (i === idx ? { ...m, [field]: value } : m)));
  };

  const handleRemoveMedication = (idx: number) => {
    setPrescriptions((prev) => prev.filter((_, i) => i !== idx));
  };

  const handleSavePracticeTreatment = (e: React.FormEvent) => {
    e.preventDefault();
    const validMeds = prescriptions.filter((m) => m.name.trim().length > 0);
    setPracticeHistory((prev) => [
      {
        id: `prac-${Date.now()}`,
        patientName: selectedPatient.name,
        diagnosis,
        medicationsCount: validMeds.length,
        savedAt: new Date().toLocaleTimeString(),
      },
      ...prev,
    ]);
    setSavedNotice(`Practice treatment & prescription (${validMeds.length} meds) recorded in sandbox for ${selectedPatient.name}.`);
  };

  const handleResetSandbox = () => {
    setPatients(INITIAL_MOCK_PATIENTS);
    setAppointments(INITIAL_MOCK_APPOINTMENTS);
    setChats(INITIAL_MOCK_CHATS);
    handleSelectPatient(INITIAL_MOCK_PATIENTS[0]);
    setPracticeHistory([]);
    setSavedNotice("Sandbox reset to initial mock patients.");
  };

  const handleSendMockReply = (e: React.FormEvent) => {
    e.preventDefault();
    if (!chatReply.trim()) return;
    setChats((prev) =>
      prev.map((c) =>
        c.id === activeChatId
          ? {
              ...c,
              lastMessage: { content: chatReply.trim(), sentAt: new Date().toISOString() },
              messages: [
                ...c.messages,
                { id: `msg-${Date.now()}`, sender: "doctor", content: chatReply.trim(), sentAt: new Date().toISOString() },
              ],
            }
          : c
      )
    );
    setChatReply("");
  };

  const activeChat = chats.find((c) => c.id === activeChatId) || chats[0];

  return (
    <div className="space-y-6 max-w-6xl mx-auto pb-16">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-gray-200 dark:border-slate-800 pb-5">
        <div>
          <div className="inline-flex items-center gap-2 px-2.5 py-1 rounded-full bg-amber-100 dark:bg-amber-900/30 text-amber-800 dark:text-amber-300 text-xs font-semibold mb-2">
            <FlaskConical className="w-3.5 h-3.5" /> Clinical Demo Sandbox • Isolated Mock Patients
          </div>
          <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
            Doctor Demo Portal &amp; Treatment Practice
          </h1>
          <p className="text-sm text-gray-500 dark:text-gray-400">
            Practice diagnoses, treatment plans, prescriptions, and patient follow-ups safely on mock patients. No real patient records are modified.
          </p>
        </div>
        <Button variant="outline" onClick={handleResetSandbox} className="flex items-center gap-2 shrink-0">
          <RotateCcw className="w-4 h-4" />
          <span>Reset Sandbox</span>
        </Button>
      </div>

      {/* Mode Tabs */}
      <div className="flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => setActiveTab("treatments")}
          className={`inline-flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-semibold transition-colors ${
            activeTab === "treatments"
              ? "bg-[var(--color-primary-600)] text-white"
              : "bg-white dark:bg-slate-800 text-gray-700 dark:text-gray-300 border border-gray-200 dark:border-slate-700"
          }`}
        >
          <Stethoscope className="w-4 h-4" />
          <span>Mock Patients &amp; Treatments ({patients.length})</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab("schedule")}
          className={`inline-flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-semibold transition-colors ${
            activeTab === "schedule"
              ? "bg-[var(--color-primary-600)] text-white"
              : "bg-white dark:bg-slate-800 text-gray-700 dark:text-gray-300 border border-gray-200 dark:border-slate-700"
          }`}
        >
          <Calendar className="w-4 h-4" />
          <span>Demo Schedule ({appointments.length})</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab("messages")}
          className={`inline-flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-semibold transition-colors ${
            activeTab === "messages"
              ? "bg-[var(--color-primary-600)] text-white"
              : "bg-white dark:bg-slate-800 text-gray-700 dark:text-gray-300 border border-gray-200 dark:border-slate-700"
          }`}
        >
          <MessageSquare className="w-4 h-4" />
          <span>Mock Patient Messages ({chats.length})</span>
        </button>
      </div>

      {activeTab === "treatments" && (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Mock Patients Selector */}
          <div className="space-y-3">
            <h2 className="text-sm font-bold uppercase tracking-wider text-gray-500 flex items-center gap-2">
              <Users className="w-4 h-4" /> Select Mock Patient
            </h2>
            {patients.map((p) => (
              <Card
                key={p.id}
                onClick={() => handleSelectPatient(p)}
                className={`cursor-pointer transition-all ${
                  p.id === selectedPatient.id
                    ? "ring-2 ring-[var(--color-primary-600)] bg-sky-50/40 dark:bg-sky-950/20"
                    : "hover:border-sky-300"
                }`}
              >
                <CardContent className="p-4 space-y-1.5">
                  <div className="flex items-center justify-between">
                    <span className="font-bold text-gray-900 dark:text-white">{p.name}</span>
                    <span className="text-xs px-2 py-0.5 rounded bg-slate-100 dark:bg-slate-800 text-gray-600 dark:text-gray-300">
                      {p.age}y • {p.gender} • {p.bloodGroup}
                    </span>
                  </div>
                  <p className="text-xs text-gray-600 dark:text-gray-400 line-clamp-2">{p.chiefComplaint}</p>
                </CardContent>
              </Card>
            ))}

            {practiceHistory.length > 0 && (
              <Card>
                <CardHeader className="pb-2">
                  <CardTitle className="text-sm flex items-center gap-2">
                    <Activity className="w-4 h-4 text-green-600" /> Sandbox Log
                  </CardTitle>
                </CardHeader>
                <CardContent className="space-y-2 text-xs">
                  {practiceHistory.map((item) => (
                    <div key={item.id} className="p-2 rounded bg-slate-50 dark:bg-slate-800/60 border border-slate-200 dark:border-slate-700">
                      <div className="font-semibold text-gray-900 dark:text-white">{item.patientName}</div>
                      <div className="text-gray-500">{item.diagnosis} ({item.medicationsCount} meds) • {item.savedAt}</div>
                    </div>
                  ))}
                </CardContent>
              </Card>
            )}
          </div>

          {/* Clinical Case & Treatment Builder */}
          <div className="lg:col-span-2 space-y-5">
            <Card>
              <CardHeader className="pb-3 border-b dark:border-slate-800">
                <CardTitle className="flex flex-wrap items-center justify-between gap-2 text-lg">
                  <span>{selectedPatient.name} — Clinical Case</span>
                  <span className="text-xs font-medium text-gray-500">Last visit: {selectedPatient.lastVisit}</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-4 space-y-4">
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-xs">
                  <div className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800">
                    <span className="text-gray-500 block">BP</span>
                    <span className="font-bold text-gray-900 dark:text-white">{selectedPatient.vitals.bp}</span>
                  </div>
                  <div className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800">
                    <span className="text-gray-500 block">Heart Rate</span>
                    <span className="font-bold text-gray-900 dark:text-white">{selectedPatient.vitals.hr}</span>
                  </div>
                  <div className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800">
                    <span className="text-gray-500 block">Temp</span>
                    <span className="font-bold text-gray-900 dark:text-white">{selectedPatient.vitals.temp}</span>
                  </div>
                  <div className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800">
                    <span className="text-gray-500 block">SpO2</span>
                    <span className="font-bold text-gray-900 dark:text-white">{selectedPatient.vitals.spo2}</span>
                  </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs">
                  <div className="p-3 rounded-lg bg-rose-50 dark:bg-rose-950/20 border border-rose-200 dark:border-rose-900">
                    <span className="font-bold text-rose-700 dark:text-rose-400 flex items-center gap-1 mb-1">
                      <AlertTriangle className="w-3.5 h-3.5" /> Allergies
                    </span>
                    <p className="text-gray-700 dark:text-gray-300">{selectedPatient.allergies.join(", ")}</p>
                  </div>
                  <div className="p-3 rounded-lg bg-slate-50 dark:bg-slate-800/70 border border-slate-200 dark:border-slate-700">
                    <span className="font-bold text-gray-700 dark:text-gray-300 block mb-1">Chronic Conditions &amp; Current Meds</span>
                    <p className="text-gray-600 dark:text-gray-400">
                      {selectedPatient.chronicConditions.join(", ")} • {selectedPatient.currentMedications.join(", ")}
                    </p>
                  </div>
                </div>

                <form onSubmit={handleSavePracticeTreatment} className="space-y-4 pt-2">
                  {savedNotice && (
                    <div className="p-3 rounded-lg bg-green-50 dark:bg-green-950/40 text-green-700 dark:text-green-300 text-xs border border-green-200 dark:border-green-800 flex items-center gap-2">
                      <CheckCircle2 className="w-4 h-4 shrink-0" />
                      <span>{savedNotice}</span>
                    </div>
                  )}

                  <div className="space-y-1">
                    <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">Working Diagnosis</label>
                    <Input value={diagnosis} onChange={(e) => setDiagnosis(e.target.value)} required />
                  </div>

                  <div className="space-y-1">
                    <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">Practice Treatment Plan</label>
                    <textarea
                      rows={3}
                      value={treatmentPlan}
                      onChange={(e) => setTreatmentPlan(e.target.value)}
                      className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-[var(--color-primary-600)]"
                      required
                    />
                  </div>

                  <div className="space-y-2">
                    <div className="flex items-center justify-between">
                      <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                        <Pill className="w-4 h-4 text-[var(--color-primary-600)]" /> Practice Prescription
                      </label>
                      <Button type="button" variant="outline" size="sm" onClick={handleAddMedication}>
                        <Plus className="w-3.5 h-3.5 mr-1" /> Add Medicine
                      </Button>
                    </div>
                    <div className="space-y-2">
                      {prescriptions.map((med, idx) => (
                        <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
                          <Input
                            placeholder="Medication"
                            value={med.name}
                            onChange={(e) => handleUpdateMedication(idx, "name", e.target.value)}
                            className="sm:col-span-4 text-xs"
                          />
                          <Input
                            placeholder="Dosage"
                            value={med.dosage}
                            onChange={(e) => handleUpdateMedication(idx, "dosage", e.target.value)}
                            className="sm:col-span-2 text-xs"
                          />
                          <Input
                            placeholder="Frequency"
                            value={med.frequency}
                            onChange={(e) => handleUpdateMedication(idx, "frequency", e.target.value)}
                            className="sm:col-span-3 text-xs"
                          />
                          <Input
                            placeholder="Duration"
                            value={med.duration}
                            onChange={(e) => handleUpdateMedication(idx, "duration", e.target.value)}
                            className="sm:col-span-2 text-xs"
                          />
                          <button
                            type="button"
                            onClick={() => handleRemoveMedication(idx)}
                            className="sm:col-span-1 p-2 text-red-500 hover:bg-red-50 dark:hover:bg-red-950/30 rounded"
                            aria-label="Remove medication"
                          >
                            <Trash2 className="w-4 h-4" />
                          </button>
                        </div>
                      ))}
                    </div>
                  </div>

                  <Button type="submit" className="bg-[var(--color-primary-600)] hover:bg-blue-700 text-white">
                    Save Practice Treatment
                  </Button>
                </form>
              </CardContent>
            </Card>
          </div>
        </div>
      )}

      {activeTab === "schedule" && (
        <div className="space-y-3">
          {appointments.map((apt) => (
            <Card key={apt.id}>
              <CardContent className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2 mb-1">
                    <span
                      className={`px-2 py-0.5 rounded-full text-xs font-semibold ${
                        apt.status === "Confirmed"
                          ? "bg-green-100 text-green-800"
                          : apt.status === "Completed"
                          ? "bg-blue-100 text-blue-800"
                          : "bg-amber-100 text-amber-800"
                      }`}
                    >
                      {apt.status}
                    </span>
                    <span className="text-xs text-gray-500">{apt.type}</span>
                  </div>
                  <h3 className="font-bold text-gray-900 dark:text-white">{apt.patientName}</h3>
                  <p className="text-xs text-gray-500">{apt.notes}</p>
                </div>
                <div className="flex items-center gap-2">
                  {apt.status === "Pending" && (
                    <Button
                      size="sm"
                      className="bg-green-600 hover:bg-green-700 text-white"
                      onClick={() =>
                        setAppointments((prev) =>
                          prev.map((a) => (a.id === apt.id ? { ...a, status: "Confirmed" } : a))
                        )
                      }
                    >
                      Confirm
                    </Button>
                  )}
                  {apt.status !== "Completed" && (
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => {
                        const mp = patients.find((p) => p.id === apt.patientId);
                        if (mp) handleSelectPatient(mp);
                        setActiveTab("treatments");
                      }}
                    >
                      Open Case
                    </Button>
                  )}
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}

      {activeTab === "messages" && (
        <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
          <Card className="md:col-span-1">
            <CardContent className="p-2 divide-y dark:divide-slate-800">
              {chats.map((thread) => (
                <button
                  key={thread.id}
                  type="button"
                  onClick={() => setActiveChatId(thread.id)}
                  className={`w-full text-left p-3 rounded-lg transition-colors ${
                    thread.id === activeChat.id ? "bg-sky-50 dark:bg-slate-800" : "hover:bg-slate-50 dark:hover:bg-slate-800/50"
                  }`}
                >
                  <div className="font-semibold text-sm text-gray-900 dark:text-white">{thread.otherParticipantName}</div>
                  <div className="text-xs text-gray-500 truncate">{thread.lastMessage.content}</div>
                </button>
              ))}
            </CardContent>
          </Card>

          <Card className="md:col-span-2 flex flex-col">
            <CardHeader className="py-3 border-b dark:border-slate-800">
              <CardTitle className="text-base">{activeChat.otherParticipantName}</CardTitle>
            </CardHeader>
            <CardContent className="p-4 space-y-3 flex-1">
              <div className="space-y-2 max-h-64 overflow-y-auto">
                {activeChat.messages.map((m) => (
                  <div key={m.id} className={`flex ${m.sender === "doctor" ? "justify-end" : "justify-start"}`}>
                    <div
                      className={`px-3 py-2 rounded-lg text-xs max-w-[80%] ${
                        m.sender === "doctor"
                          ? "bg-[var(--color-primary-600)] text-white"
                          : "bg-slate-100 dark:bg-slate-800 text-gray-900 dark:text-white"
                      }`}
                    >
                      {m.content}
                    </div>
                  </div>
                ))}
              </div>
              <form onSubmit={handleSendMockReply} className="flex gap-2 pt-2 border-t dark:border-slate-800">
                <Input
                  placeholder="Write a mock clinical reply..."
                  value={chatReply}
                  onChange={(e) => setChatReply(e.target.value)}
                />
                <Button type="submit" className="bg-[var(--color-primary-600)] text-white">
                  <Send className="w-4 h-4" />
                </Button>
              </form>
            </CardContent>
          </Card>
        </div>
      )}
    </div>
  );
}

