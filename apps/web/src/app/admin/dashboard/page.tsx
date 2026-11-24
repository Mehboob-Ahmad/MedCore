"use client";

import { useEffect, useState } from "react";
import { motion } from "framer-motion";
import { Card, CardContent } from "@medichp/ui";
import { Button } from "@medichp/ui";
import { Input } from "@medichp/ui";
import { Users, Activity, Mail, Loader2, Terminal, ArrowRight, ShieldCheck } from "lucide-react";
import { AdminService, AuthService } from "@medichp/api-client";
import Link from "next/link";

export default function AdminDashboard() {
  const [inviteForm, setInviteForm] = useState({
    email: "",
    firstName: "",
    lastName: "",
    phoneNumber: ""
  });
  const [loading, setLoading] = useState(false);
  const [statsLoading, setStatsLoading] = useState(true);
  const [recentLogs, setRecentLogs] = useState<any[]>([]);
  const [stats, setStats] = useState({
    totalUsers: 0,
    totalDoctors: 0,
    totalPatients: 0,
    monthlyActive: 0,
  });

  useEffect(() => {
    const fetchData = async () => {
      try {
        const [statsRes, logsRes] = await Promise.allSettled([
          AdminService.getStats(),
          AdminService.getLogs({ limit: 5 })
        ]);

        if (statsRes.status === "fulfilled" && statsRes.value?.success) {
          setStats(statsRes.value.data);
        }

        if (logsRes.status === "fulfilled" && logsRes.value?.success && logsRes.value.data) {
          setRecentLogs(logsRes.value.data);
        }
      } catch (error) {
        console.error("Failed to fetch admin data", error);
      } finally {
        setStatsLoading(false);
      }
    };

    fetchData();

    // Poll live logs every 3 seconds
    const interval = setInterval(async () => {
      try {
        const logsRes = await AdminService.getLogs({ limit: 5 });
        if (logsRes?.success && logsRes.data) {
          setRecentLogs(logsRes.data);
        }
      } catch {}
    }, 3000);

    return () => clearInterval(interval);
  }, []);

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!inviteForm.email) return;
    
    setLoading(true);
    try {
      await AuthService.inviteAdmin(inviteForm);
      alert(`Admin invitation sent to ${inviteForm.email}`);
      setInviteForm({ email: "", firstName: "", lastName: "", phoneNumber: "" });
    } catch (error: any) {
      alert(error.response?.data?.message || "Failed to send invitation.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="space-y-8 pb-20 md:pb-0 max-w-5xl mx-auto">
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-gray-900 dark:text-white">Admin Overview</h1>
          <p className="text-gray-500 dark:text-gray-400">System status and administrative actions.</p>
        </div>
        <Link href="/admin/logs">
          <Button variant="outline" className="border-indigo-200 text-indigo-600 hover:bg-indigo-50 dark:border-slate-700 dark:text-indigo-400 flex items-center gap-2">
            <Terminal className="w-4 h-4" />
            <span>View Live Logs</span>
          </Button>
        </Link>
      </div>

      {statsLoading ? (
        <div className="flex justify-center items-center h-48">
          <Loader2 className="w-8 h-8 animate-spin text-gray-500" />
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
          <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.1 }}>
            <Card>
              <CardContent className="p-6">
                <h3 className="font-medium text-gray-500 dark:text-gray-400 mb-1">Total Users</h3>
                <div className="text-3xl font-bold text-gray-900 dark:text-white mb-2">{stats.totalUsers}</div>
                <p className="text-sm text-green-500 flex items-center gap-1"><Activity className="w-3 h-3" /> Live</p>
              </CardContent>
            </Card>
          </motion.div>
          
          <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.2 }}>
            <Card>
              <CardContent className="p-6">
                <h3 className="font-medium text-gray-500 dark:text-gray-400 mb-1">Monthly Active</h3>
                <div className="text-3xl font-bold text-gray-900 dark:text-white mb-2">{stats.monthlyActive}</div>
                <p className="text-sm text-green-500 flex items-center gap-1"><Activity className="w-3 h-3" /> Live</p>
              </CardContent>
            </Card>
          </motion.div>

          <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.3 }}>
            <Card className="bg-[var(--color-primary-600)] text-white border-none shadow-lg shadow-sky-900/10">
              <CardContent className="p-6">
                <h3 className="font-medium text-sky-100 mb-1">Total Doctors</h3>
                <div className="text-3xl font-bold mb-2">{stats.totalDoctors}</div>
                <p className="text-sm text-sky-200">Registered practitioners</p>
              </CardContent>
            </Card>
          </motion.div>

          <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.4 }}>
            <Card className="bg-[var(--color-secondary-500)] text-white border-none shadow-lg shadow-green-900/10">
              <CardContent className="p-6">
                <h3 className="font-medium text-green-100 mb-1">Total Patients</h3>
                <div className="text-3xl font-bold mb-2">{stats.totalPatients}</div>
                <p className="text-sm text-green-200">Registered patients</p>
              </CardContent>
            </Card>
          </motion.div>
        </div>
      )}

      {/* Live Activity & Telemetry Widget */}
      <div className="space-y-3">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <span className="w-2.5 h-2.5 rounded-full bg-emerald-500 animate-pulse" />
            <h2 className="text-lg font-bold text-gray-900 dark:text-white">Real-Time Activity Stream</h2>
          </div>
          <Link href="/admin/logs" className="text-xs font-semibold text-indigo-600 dark:text-indigo-400 hover:underline flex items-center gap-1">
            Open Full Log Console <ArrowRight className="w-3.5 h-3.5" />
          </Link>
        </div>

        <Card className="bg-slate-950 text-slate-200 border-slate-800 font-mono text-xs overflow-hidden shadow-lg">
          <CardContent className="p-0 divide-y divide-slate-900">
            {recentLogs.length === 0 ? (
              <div className="p-6 text-center text-slate-500">
                Listening for real-time telemetry events...
              </div>
            ) : (
              recentLogs.map((log) => (
                <div key={log.id} className="p-3.5 flex items-start justify-between gap-3 hover:bg-slate-900/60 transition-colors">
                  <div className="space-y-0.5 flex-1">
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="text-[10px] text-slate-400">
                        {new Date(log.timestamp).toLocaleTimeString([], { hour12: false, hour: '2-digit', minute: '2-digit', second: '2-digit' })}
                      </span>
                      <span className={`px-1.5 py-0.5 rounded text-[10px] font-bold ${
                        log.level === 'ERROR' ? 'bg-red-500/20 text-red-400 border border-red-500/30' :
                        log.level === 'WARN' ? 'bg-amber-500/20 text-amber-400 border border-amber-500/30' :
                        log.level === 'AUDIT' ? 'bg-purple-500/20 text-purple-300 border border-purple-500/30' :
                        'bg-emerald-500/20 text-emerald-400 border border-emerald-500/30'
                      }`}>
                        {log.level}
                      </span>
                      <span className="text-[10px] text-slate-400">[{log.category}]</span>
                    </div>
                    <p className="text-slate-200 font-normal pt-0.5">{log.message}</p>
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </div>

      <h2 className="text-xl font-bold text-gray-900 dark:text-white pt-2">System Administration</h2>
      <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.5 }}>
        <Card>
          <CardContent className="p-6 max-w-xl">
            <h3 className="font-bold text-lg text-gray-900 dark:text-white mb-2">Invite New Super Admin</h3>
            <p className="text-gray-500 dark:text-gray-400 text-sm mb-6">
              Enter the email address of the person you want to invite. They will receive an email with instructions and a temporary password.
            </p>
            
            <form onSubmit={handleInvite} className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="relative">
                  <Input 
                    type="text" 
                    placeholder="First Name" 
                    value={inviteForm.firstName}
                    onChange={(e) => setInviteForm({...inviteForm, firstName: e.target.value})}
                    required
                  />
                </div>
                <div className="relative">
                  <Input 
                    type="text" 
                    placeholder="Last Name" 
                    value={inviteForm.lastName}
                    onChange={(e) => setInviteForm({...inviteForm, lastName: e.target.value})}
                    required
                  />
                </div>
              </div>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="relative">
                  <Mail className="absolute left-3 top-1/2 -translate-y-1/2 h-5 w-5 text-gray-400" />
                  <Input 
                    type="email" 
                    placeholder="admin@example.com" 
                    className="pl-10" 
                    value={inviteForm.email}
                    onChange={(e) => setInviteForm({...inviteForm, email: e.target.value})}
                    required
                  />
                </div>
                <div className="relative">
                  <Input 
                    type="tel" 
                    placeholder="Phone Number" 
                    value={inviteForm.phoneNumber}
                    onChange={(e) => setInviteForm({...inviteForm, phoneNumber: e.target.value})}
                    required
                  />
                </div>
              </div>
              <Button type="submit" disabled={loading || !inviteForm.email} className="w-full sm:w-auto bg-slate-900 hover:bg-slate-800 dark:bg-slate-700">
                {loading ? "Sending..." : "Send Invitation"}
              </Button>
            </form>
          </CardContent>
        </Card>
      </motion.div>
    </div>
  );
}
