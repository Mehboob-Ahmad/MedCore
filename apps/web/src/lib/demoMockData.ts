export interface MockMedication {
  name: string;
  dosage: string;
  frequency: string;
  duration: string;
}

export interface MockPatient {
  id: string;
  name: string;
  age: number;
  gender: string;
  bloodGroup: string;
  phone: string;
  chiefComplaint: string;
  vitals: {
    bp: string;
    hr: string;
    temp: string;
    spo2: string;
  };
  allergies: string[];
  chronicConditions: string[];
  currentMedications: string[];
  defaultDiagnosis: string;
  defaultTreatmentPlan: string;
  defaultPrescriptions: MockMedication[];
  lastVisit: string;
}

export interface MockAppointment {
  id: string;
  patientId: string;
  patientName: string;
  dateTime: string;
  status: "Confirmed" | "Pending" | "Completed";
  type: "In-Clinic" | "Video Consult";
  notes: string;
}

export interface MockChatThread {
  id: string;
  otherParticipantId: string;
  otherParticipantName: string;
  otherParticipantPhoneNumber: string;
  lastMessage: {
    content: string;
    sentAt: string;
  };
  messages: Array<{
    id: string;
    sender: "patient" | "doctor";
    content: string;
    sentAt: string;
  }>;
}

export const INITIAL_MOCK_PATIENTS: MockPatient[] = [
  {
    id: "mock-pat-1",
    name: "Amina Tariq",
    age: 52,
    gender: "Female",
    bloodGroup: "B+",
    phone: "+92 300 4112233",
    chiefComplaint: "Elevated blood pressure readings (158/96 mmHg) & morning headaches",
    vitals: { bp: "158/96 mmHg", hr: "84 bpm", temp: "98.4 °F", spo2: "98%" },
    allergies: ["Sulfa drugs (rash)"],
    chronicConditions: ["Essential Hypertension", "Type 2 Diabetes Mellitus"],
    currentMedications: ["Metformin 500mg BID", "Amlodipine 5mg OD"],
    defaultDiagnosis: "Uncontrolled Stage 2 Hypertension with T2DM",
    defaultTreatmentPlan:
      "Titrate antihypertensive therapy, add ACE inhibitor for renal protection, low-sodium DASH diet counseling, 2-week BP log review.",
    defaultPrescriptions: [
      { name: "Lisinopril", dosage: "10 mg", frequency: "Once daily (Morning)", duration: "30 days" },
      { name: "Amlodipine", dosage: "5 mg", frequency: "Once daily (Evening)", duration: "30 days" },
      { name: "Metformin XR", dosage: "500 mg", frequency: "Twice daily with meals", duration: "30 days" },
    ],
    lastVisit: "2026-11-28",
  },
  {
    id: "mock-pat-2",
    name: "Bilal Siddiqui",
    age: 34,
    gender: "Male",
    bloodGroup: "O+",
    phone: "+92 321 7788990",
    chiefComplaint: "Throbbing unilateral headache with photophobia & nausea for 18 hours",
    vitals: { bp: "122/78 mmHg", hr: "76 bpm", temp: "98.6 °F", spo2: "99%" },
    allergies: ["None known"],
    chronicConditions: ["Episodic Migraine with Aura"],
    currentMedications: ["Ibuprofen 400mg PRN"],
    defaultDiagnosis: "Acute Migraine Episode without neurological deficit",
    defaultTreatmentPlan:
      "Abortive triptan + antiemetic therapy, hydration in quiet dark room, headache trigger diary, review prophylactic beta-blocker if >4 episodes/month.",
    defaultPrescriptions: [
      { name: "Sumatriptan", dosage: "50 mg", frequency: "At onset (max 200mg/24h)", duration: "PRN (6 tabs)" },
      { name: "Ondansetron", dosage: "4 mg", frequency: "Every 8 hours PRN nausea", duration: "3 days" },
    ],
    lastVisit: "2026-11-30",
  },
  {
    id: "mock-pat-3",
    name: "Zoya Hassan",
    age: 11,
    gender: "Female",
    bloodGroup: "A+",
    phone: "+92 333 5544332",
    chiefComplaint: "Nighttime dry cough & mild expiratory wheeze after dust exposure",
    vitals: { bp: "104/68 mmHg", hr: "96 bpm", temp: "98.9 °F", spo2: "96%" },
    allergies: ["Penicillin (hives)", "House dust mites"],
    chronicConditions: ["Mild Persistent Childhood Asthma"],
    currentMedications: ["Salbutamol MDI PRN"],
    defaultDiagnosis: "Mild Acute Asthma Exacerbation",
    defaultTreatmentPlan:
      "Step up to daily low-dose ICS controller via spacer, continue SABA rescue inhaler, check inhaler technique, allergen avoidance.",
    defaultPrescriptions: [
      { name: "Budesonide Inhaler", dosage: "100 mcg", frequency: "1 puff twice daily via spacer", duration: "30 days" },
      { name: "Salbutamol Inhaler", dosage: "100 mcg", frequency: "2 puffs PRN wheeze/SOB", duration: "PRN" },
    ],
    lastVisit: "2026-12-01",
  },
  {
    id: "mock-pat-4",
    name: "Kamran Qureshi",
    age: 61,
    gender: "Male",
    bloodGroup: "AB+",
    phone: "+92 345 9900112",
    chiefComplaint: "Post-PCI follow-up; mild ankle edema, no chest pain or orthopnea",
    vitals: { bp: "130/82 mmHg", hr: "70 bpm", temp: "98.2 °F", spo2: "97%" },
    allergies: ["Aspirin sensitivity ruled out (tolerating well)"],
    chronicConditions: ["Coronary Artery Disease (s/p LAD stent)", "Hyperlipidemia"],
    currentMedications: ["Aspirin 75mg OD", "Clopidogrel 75mg OD", "Atorvastatin 40mg HS"],
    defaultDiagnosis: "Stable Post-PCI Coronary Artery Disease",
    defaultTreatmentPlan:
      "Continue dual antiplatelet therapy (DAPT) for 12 months, high-intensity statin, check lipid panel + renal function, cardiac rehab walking regimen.",
    defaultPrescriptions: [
      { name: "Aspirin", dosage: "75 mg", frequency: "Once daily", duration: "30 days" },
      { name: "Clopidogrel", dosage: "75 mg", frequency: "Once daily", duration: "30 days" },
      { name: "Atorvastatin", dosage: "40 mg", frequency: "Once nightly", duration: "30 days" },
    ],
    lastVisit: "2026-11-29",
  },
];

export const INITIAL_MOCK_APPOINTMENTS: MockAppointment[] = [
  {
    id: "mock-apt-1",
    patientId: "mock-pat-1",
    patientName: "Amina Tariq",
    dateTime: new Date(Date.now() + 3600 * 1000).toISOString(),
    status: "Confirmed",
    type: "In-Clinic",
    notes: "BP log review & medication titration check",
  },
  {
    id: "mock-apt-2",
    patientId: "mock-pat-2",
    patientName: "Bilal Siddiqui",
    dateTime: new Date(Date.now() + 7200 * 1000).toISOString(),
    status: "Pending",
    type: "Video Consult",
    notes: "Acute migraine abortive regimen assessment",
  },
  {
    id: "mock-apt-3",
    patientId: "mock-pat-3",
    patientName: "Zoya Hassan",
    dateTime: new Date(Date.now() + 10800 * 1000).toISOString(),
    status: "Confirmed",
    type: "In-Clinic",
    notes: "Pediatric asthma spacer technique review",
  },
  {
    id: "mock-apt-4",
    patientId: "mock-pat-4",
    patientName: "Kamran Qureshi",
    dateTime: new Date(Date.now() - 86400 * 1000).toISOString(),
    status: "Completed",
    type: "In-Clinic",
    notes: "Post-PCI 4-week follow-up",
  },
];

export const INITIAL_MOCK_CHATS: MockChatThread[] = [
  {
    id: "mock-chat-1",
    otherParticipantId: "mock-pat-1",
    otherParticipantName: "Amina Tariq (Mock)",
    otherParticipantPhoneNumber: "+92 300 4112233",
    lastMessage: {
      content: "Doctor, my morning BP reading today was 156/94. Should I take Amlodipine now?",
      sentAt: new Date(Date.now() - 1800 * 1000).toISOString(),
    },
    messages: [
      {
        id: "m1",
        sender: "patient",
        content: "Assalam-o-Alaikum Doctor, I started checking my BP twice a day as advised.",
        sentAt: new Date(Date.now() - 3600 * 1000).toISOString(),
      },
      {
        id: "m2",
        sender: "patient",
        content: "Doctor, my morning BP reading today was 156/94. Should I take Amlodipine now?",
        sentAt: new Date(Date.now() - 1800 * 1000).toISOString(),
      },
    ],
  },
  {
    id: "mock-chat-2",
    otherParticipantId: "mock-pat-3",
    otherParticipantName: "Zoya Hassan (Mock)",
    otherParticipantPhoneNumber: "+92 333 5544332",
    lastMessage: {
      content: "Her nighttime coughing was much better after using the spacer yesterday.",
      sentAt: new Date(Date.now() - 5400 * 1000).toISOString(),
    },
    messages: [
      {
        id: "m3",
        sender: "patient",
        content: "Her nighttime coughing was much better after using the spacer yesterday.",
        sentAt: new Date(Date.now() - 5400 * 1000).toISOString(),
      },
    ],
  },
];

