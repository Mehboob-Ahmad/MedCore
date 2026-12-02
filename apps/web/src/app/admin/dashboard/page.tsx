"use client";

import { useEffect, useState, useCallback } from "react";
import { Card, CardContent, Button, Input } from "@medichp/ui";
import { Mail, Loader2, RefreshCw, Users, Stethoscope, UserCheck, CalendarCheck } from "lucide-react";
import { AdminService, AuthService } from "@medichp/api-client";

export default function AdminDashboard() {
  const [inviteForm, setInviteForm] = useState({
    email: "",
    firstName: "",
    lastName: "",
    phoneNumber: "",
  });
  const [loading, setLoading] = useState(false);
  const [inviteMessage, setInviteMessage] = useState<{ type: "success" | "error"; text: string } | null>(null);
  const [statsLoading, setStatsLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [stats, setStats] = useState({
    totalUsers: 0,
    totalDoctors: 0,
    totalPatients: 0,
    monthlyActive: 0,
  });

  const fetchStats = useCallback(async (isManual = false) => {
    try {
      if (isManual) setRefreshing(true);
      const statsRes = await AdminService.getStats();
      if (statsRes?.success && statsRes.data) {
        setStats(statsRes.data);
      }
    } catch (error) {
      console.error("Failed to fetch admin stats", error);
    } finally {
      setStatsLoading(false);
      setRefreshing(false);
    }
  }, []);

  useEffect(() => {
    fetchStats();
    const interval = setInterval(() => fetchStats(false), 15000);
    return () => clearInterval(interval);
  }, [fetchStats]);

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!inviteForm.email) return;

    setLoading(true);
    setInviteMessage(null);
    try {
      await AuthService.inviteAdmin(inviteForm);
      setInviteMessage({ type: "success", text: `Admin invitation sent to ${inviteForm.email}` });
      setInviteForm({ email: "", firstName: "", lastName: "", phoneNumber: "" });
    } catch (error: any) {
      setInviteMessage({
        type: "error",
        text: error.message || error.response?.data?.message || "Failed to send invitation.",
      });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="space-y-8 pb-20 md:pb-4 max-w-5xl mx-auto">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 dark:border-slate-800 pb-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-white">Platform Overview</h1>
          <p className="text-sm text-slate-600 dark:text-slate-400 mt-1">
            Verified database counts across registered practitioners, patients, and 30-day login activity.
          </p>
        </div>
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => fetchStats(true)}
          disabled={refreshing}
          className="self-start sm:self-auto"
        >
          <RefreshCw className={`w-4 h-4 mr-2 ${refreshing ? "animate-spin" : ""}`} />
          Refresh Stats
        </Button>
      </div>

      {statsLoading ? (
        <div className="flex justify-center items-center h-40">
          <Loader2 className="w-7 h-7 animate-spin text-slate-500" />
        </div>
      ) : (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
            <CardContent className="p-5 space-y-2">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                  Total Users
                </span>
                <Users className="w-4 h-4 text-slate-400" />
              </div>
              <div className="text-3xl font-bold text-slate-900 dark:text-white">{stats.totalUsers}</div>
              <p className="text-xs text-slate-500 dark:text-slate-400">
                Genuine registered accounts (demo excluded)
              </p>
            </CardContent>
          </Card>

          <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
            <CardContent className="p-5 space-y-2">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                  Total Doctors
                </span>
                <Stethoscope className="w-4 h-4 text-[var(--color-primary-600)]" />
              </div>
              <div className="text-3xl font-bold text-slate-900 dark:text-white">{stats.totalDoctors}</div>
              <p className="text-xs text-slate-500 dark:text-slate-400">
                Registered practitioners with doctor profile
              </p>
            </CardContent>
          </Card>

          <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
            <CardContent className="p-5 space-y-2">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                  Total Patients
                </span>
                <UserCheck className="w-4 h-4 text-emerald-600" />
              </div>
              <div className="text-3xl font-bold text-slate-900 dark:text-white">{stats.totalPatients}</div>
              <p className="text-xs text-slate-500 dark:text-slate-400">
                Self-registered &amp; doctor-added records
              </p>
            </CardContent>
          </Card>

          <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
            <CardContent className="p-5 space-y-2">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                  Monthly Active
                </span>
                <CalendarCheck className="w-4 h-4 text-sky-600" />
              </div>
              <div className="text-3xl font-bold text-slate-900 dark:text-white">{stats.monthlyActive}</div>
              <p className="text-xs text-slate-500 dark:text-slate-400">
                Successful logins in past 30 days
              </p>
            </CardContent>
          </Card>
        </div>
      )}

      <div className="space-y-3">
        <h2 className="text-lg font-semibold text-slate-900 dark:text-white">System Administration</h2>
        <Card className="border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 shadow-none">
          <CardContent className="p-6 max-w-xl">
            <h3 className="font-semibold text-base text-slate-900 dark:text-white mb-1">Invite Super Admin</h3>
            <p className="text-slate-600 dark:text-slate-400 text-sm mb-5">
              Send an invitation with temporary credentials to grant administrative privileges.
            </p>

            {inviteMessage && (
              <div
                className={`mb-4 p-3 rounded-md text-sm border ${
                  inviteMessage.type === "success"
                    ? "bg-emerald-50 text-emerald-800 border-emerald-200 dark:bg-emerald-950/30 dark:text-emerald-300 dark:border-emerald-900"
                    : "bg-red-50 text-red-700 border-red-200 dark:bg-red-950/30 dark:text-red-300 dark:border-red-900"
                }`}
              >
                {inviteMessage.text}
              </div>
            )}

            <form onSubmit={handleInvite} className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <Input
                  type="text"
                  placeholder="First Name"
                  value={inviteForm.firstName}
                  onChange={(e) => setInviteForm({ ...inviteForm, firstName: e.target.value })}
                  required
                />
                <Input
                  type="text"
                  placeholder="Last Name"
                  value={inviteForm.lastName}
                  onChange={(e) => setInviteForm({ ...inviteForm, lastName: e.target.value })}
                  required
                />
              </div>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="relative">
                  <Mail className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-slate-400" />
                  <Input
                    type="email"
                    placeholder="admin@example.com"
                    className="pl-9"
                    value={inviteForm.email}
                    onChange={(e) => setInviteForm({ ...inviteForm, email: e.target.value })}
                    required
                  />
                </div>
                <Input
                  type="tel"
                  placeholder="Phone Number"
                  value={inviteForm.phoneNumber}
                  onChange={(e) => setInviteForm({ ...inviteForm, phoneNumber: e.target.value })}
                  required
                />
              </div>
              <Button
                type="submit"
                disabled={loading || !inviteForm.email}
                className="w-full sm:w-auto bg-slate-900 hover:bg-slate-800 dark:bg-slate-700"
              >
                {loading ? "Sending..." : "Send Invitation"}
              </Button>
            </form>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
