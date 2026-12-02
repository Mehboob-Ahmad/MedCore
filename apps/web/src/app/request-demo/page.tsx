"use client";

import { useState } from "react";
import { PublicService, AuthService } from "@medichp/api-client";
import { Card, CardContent } from "@medichp/ui";
import { Button } from "@medichp/ui";
import { Input } from "@medichp/ui";
import { FileUp, Loader2, CheckCircle2 } from "lucide-react";
import Link from "next/link";

export default function RequestDemoPage() {
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState(false);
  const [error, setError] = useState("");
  const [degreeFile, setDegreeFile] = useState<File | null>(null);
  const [licenseFile, setLicenseFile] = useState<File | null>(null);

  const [formData, setFormData] = useState({
    fullName: "",
    email: "",
    phoneNumber: "",
    city: "",
    clinicOrHospital: "",
    yearsOfExperience: 0,
    specialization: "",
    professionalType: "Medical Doctor",
  });

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: name === "yearsOfExperience" ? parseInt(value) || 0 : value,
    }));
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>, type: "degree" | "license") => {
    if (e.target.files && e.target.files.length > 0) {
      if (type === "degree") setDegreeFile(e.target.files[0]);
      if (type === "license") setLicenseFile(e.target.files[0]);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");

    if (!degreeFile || !licenseFile) {
      setError("Please upload both your Degree and License documents for verification.");
      return;
    }

    setLoading(true);
    try {
      // 1. Upload images
      const degreeRes = await AuthService.uploadFile(degreeFile, "Verification");
      const licenseRes = await AuthService.uploadFile(licenseFile, "Verification");

      // 2. Submit form with URLs
      await PublicService.submitDemoRequest({
        ...formData,
        professionalQualification: "See Attached",
        degreeImageUrl: degreeRes.url || degreeRes.data?.url || "",
        licenseImageUrl: licenseRes.url || licenseRes.data?.url || "", 
      });

      setSuccess(true);
    } catch (err: any) {
      console.error(err);
      setError(err.message || "An error occurred while submitting your request. Please check your network connection and try again.");
    } finally {
      setLoading(false);
    }
  };

  if (success) {
    return (
      <div className="min-h-[75vh] flex items-center justify-center bg-surface-50 dark:bg-slate-900 p-4">
        <Card className="max-w-md w-full text-center border-0 shadow-xl dark:bg-slate-800">
          <CardContent className="p-8 space-y-6">
            <CheckCircle2 className="w-16 h-16 text-green-500 mx-auto" />
            <h1 className="text-2xl font-bold text-gray-900 dark:text-white">Demo Request Submitted!</h1>
            <p className="text-gray-600 dark:text-gray-300 text-sm leading-relaxed">
              Thank you for your interest in MedicHp. Our clinical onboarding team will review your application and contact you within 24 hours to set up your practice portal.
            </p>
            <div className="pt-2 flex flex-col gap-3">
              <Link href="/">
                <Button className="w-full bg-[var(--color-primary-600)] hover:bg-blue-700">Return to Homepage</Button>
              </Link>
              <a 
                href="mailto:medichp.official@gmail.com"
                className="text-xs text-gray-500 hover:text-[var(--color-primary-600)] dark:text-gray-400"
              >
                Questions? Email us at medichp.official@gmail.com
              </a>
            </div>
          </CardContent>
        </Card>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50 dark:bg-slate-900 py-10 px-4 sm:px-6 lg:px-8">
      <div className="max-w-3xl mx-auto">
        <div className="text-center mb-8">
          <h1 className="text-3xl font-extrabold text-gray-900 dark:text-white">Request a Doctor Demo</h1>
          <p className="mt-2 text-base text-gray-600 dark:text-gray-400 max-w-xl mx-auto">
            Experience our intelligent clinical workflow, AI-assisted summaries, and private patient management.
          </p>
        </div>

        <Card className="border-0 shadow-xl dark:bg-slate-800">
          <CardContent className="p-6 sm:p-8">
            {error && (
              <div className="mb-6 p-4 rounded-lg bg-red-50 dark:bg-red-950/40 text-red-600 dark:text-red-400 text-sm border border-red-200 dark:border-red-800">
                <p className="font-semibold">Unable to submit request</p>
                <p className="mt-1">{error}</p>
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-6">
              <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Full Name</label>
                  <Input name="fullName" value={formData.fullName} onChange={handleChange} required placeholder="Dr. Ayesha Malik" />
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Email Address</label>
                  <Input type="email" name="email" value={formData.email} onChange={handleChange} required placeholder="doctor@clinic.com" />
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Contact Number</label>
                  <Input name="phoneNumber" value={formData.phoneNumber} onChange={handleChange} required placeholder="+92 300 0000000" />
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Professional Type</label>
                  <select
                    name="professionalType"
                    value={formData.professionalType}
                    onChange={handleChange}
                    required
                    className="flex h-10 w-full rounded-md border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-900 text-slate-900 dark:text-white px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-[var(--color-primary-600)] disabled:cursor-not-allowed disabled:opacity-50"
                  >
                    <option value="Medical Doctor" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Medical Doctor</option>
                    <option value="Dentist" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Dentist</option>
                    <option value="Psychologist" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Psychologist</option>
                    <option value="Speech & Language Therapist" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Speech &amp; Language Therapist</option>
                    <option value="Physiotherapist" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Physiotherapist</option>
                    <option value="Other Healthcare Professional" className="bg-white text-slate-900 dark:bg-slate-900 dark:text-white">Other Healthcare Professional</option>
                  </select>
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Specialization</label>
                  <Input name="specialization" value={formData.specialization} onChange={handleChange} required placeholder="Cardiology, General, etc." />
                </div>
                <div className="space-y-1 sm:col-span-2">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Current Practice Location / Hospital</label>
                  <Input name="clinicOrHospital" value={formData.clinicOrHospital} onChange={handleChange} required placeholder="Shifa International Hospital" />
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">City</label>
                  <Input name="city" value={formData.city} onChange={handleChange} required placeholder="Islamabad" />
                </div>
                <div className="space-y-1">
                  <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Years of Experience</label>
                  <Input type="number" name="yearsOfExperience" value={formData.yearsOfExperience} onChange={handleChange} required min="0" />
                </div>
              </div>

              <div className="border-t border-gray-200 dark:border-slate-700 pt-6 mt-6">
                <h3 className="text-lg font-medium text-gray-900 dark:text-white mb-4">Verification Documents</h3>
                <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
                  <div className="space-y-2">
                    <label className="text-sm font-medium text-gray-700 dark:text-gray-300">Degree Image</label>
                    <div className="flex items-center justify-center w-full">
                      <label className="flex flex-col items-center justify-center w-full h-32 border-2 border-dashed border-gray-300 dark:border-slate-600 rounded-lg cursor-pointer bg-gray-50 dark:bg-slate-800 hover:bg-gray-100 dark:hover:bg-slate-700">
                        <div className="flex flex-col items-center justify-center pt-5 pb-6">
                          <FileUp className="w-8 h-8 text-gray-400 mb-2" />
                          <p className="text-sm text-gray-500 dark:text-gray-400">
                            {degreeFile ? degreeFile.name : "Click to upload degree"}
                          </p>
                        </div>
                        <input type="file" className="hidden" accept="image/*,.pdf" onChange={(e) => handleFileChange(e, "degree")} required />
                      </label>
                    </div>
                  </div>

                  <div className="space-y-2">
                    <label className="text-sm font-medium text-gray-700 dark:text-gray-300">License Image</label>
                    <div className="flex items-center justify-center w-full">
                      <label className="flex flex-col items-center justify-center w-full h-32 border-2 border-dashed border-gray-300 dark:border-slate-600 rounded-lg cursor-pointer bg-gray-50 dark:bg-slate-800 hover:bg-gray-100 dark:hover:bg-slate-700">
                        <div className="flex flex-col items-center justify-center pt-5 pb-6">
                          <FileUp className="w-8 h-8 text-gray-400 mb-2" />
                          <p className="text-sm text-gray-500 dark:text-gray-400">
                            {licenseFile ? licenseFile.name : "Click to upload license"}
                          </p>
                        </div>
                        <input type="file" className="hidden" accept="image/*,.pdf" onChange={(e) => handleFileChange(e, "license")} required />
                      </label>
                    </div>
                  </div>
                </div>
              </div>

              <div className="pt-4">
                <Button type="submit" disabled={loading} className="w-full h-12 text-lg bg-[var(--color-primary-600)]">
                  {loading ? (
                    <>
                      <Loader2 className="w-5 h-5 mr-2 animate-spin" /> Submitting Request...
                    </>
                  ) : (
                    "Submit Demo Request"
                  )}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
