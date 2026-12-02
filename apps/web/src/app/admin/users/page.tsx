"use client";

import { useEffect, useState } from "react";
import { AdminService } from "@medichp/api-client";
import { User } from "lucide-react";

interface UserDto {
  id: string;
  firstName?: string;
  FirstName?: string;
  name?: string;
  lastName?: string;
  LastName?: string;
  email?: string;
  Email?: string;
  phoneNumber?: string;
  isActive?: boolean;
  accountStatus?: number; // 0 = Active, 1 = Frozen
  accountType?: number;   // 0 = Registered, 1 = ClinicalRecordOnly, 2 = Demo
  isDemoAccount?: boolean;
  role: string;
  createdAt: string;
  lastLoginAt?: string;
}

export default function AdminUsersPage() {
  const [users, setUsers] = useState<UserDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState<string | null>(null);
  const [roleFilter, setRoleFilter] = useState<"ALL" | "Doctor" | "Patient">("ALL");

  const isUserActive = (u: UserDto) => {
    if (typeof u.accountStatus === "number") return u.accountStatus === 0;
    return u.isActive !== false;
  };

  const loadUsers = async () => {
    try {
      setLoading(true);
      const res = await AdminService.getUsers();
      if (res?.success) {
        const allUsers = res.data?.items || res.data || [];
        setUsers(allUsers);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, []);

  const toggleStatus = async (id: string, targetActive: boolean) => {
    try {
      setActionLoading(id);
      const res = await AdminService.toggleUserStatus(id, targetActive, targetActive ? null : "Frozen by admin");
      if (res?.success) {
        setUsers((prev) =>
          prev.map((u) =>
            u.id === id ? { ...u, isActive: targetActive, accountStatus: targetActive ? 0 : 1 } : u
          )
        );
      }
    } catch (err) {
      console.error(err);
    } finally {
      setActionLoading(null);
    }
  };

  const filteredUsers = users.filter((u) => {
    if (roleFilter === "ALL") return true;
    return (u.role || "").toLowerCase() === roleFilter.toLowerCase();
  });


  return (
    <div className="p-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
        <h1 className="text-2xl font-bold flex items-center gap-2">
          <User className="w-6 h-6" /> User Management
        </h1>
        <div className="flex gap-2">
          {(["ALL", "Doctor", "Patient"] as const).map((tab) => (
            <button
              key={tab}
              type="button"
              onClick={() => setRoleFilter(tab)}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-colors ${
                roleFilter === tab
                  ? "bg-[var(--color-primary-600)] text-white"
                  : "bg-slate-100 dark:bg-slate-800 text-gray-700 dark:text-gray-300 hover:bg-slate-200 dark:hover:bg-slate-700"
              }`}
            >
              {tab === "ALL" ? "All Users" : `${tab}s`}
            </button>
          ))}
        </div>
      </div>

      {loading ? (
        <div>Loading users...</div>
      ) : (
        <div className="bg-white dark:bg-slate-800 rounded-lg shadow overflow-x-auto">
          <table className="w-full text-left whitespace-nowrap">
            <thead className="bg-slate-50 dark:bg-slate-900/50 border-b dark:border-slate-700">
              <tr>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Name</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Email</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Role</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Status</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Signup Date</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Last Login</th>
                <th className="px-6 py-3 font-medium text-slate-500 dark:text-slate-400">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y dark:divide-slate-700">
              {filteredUsers.map((u) => {
                const active = isUserActive(u);
                const isAdminRole = u.role === "SystemAdmin" || u.role === "Admin";
                return (
                <tr key={u.id} className="hover:bg-slate-50 dark:hover:bg-slate-700 transition-colors">
                  <td className="px-6 py-4 font-medium text-gray-900 dark:text-gray-100">
                    <div className="flex items-center gap-2">
                      <span>{u.name || `${u.firstName || u.FirstName || ""} ${u.lastName || u.LastName || ""}`.trim() || "N/A"}</span>
                      {(u.isDemoAccount || u.accountType === 2) && (
                        <span className="px-2 py-0.5 rounded text-xs font-medium bg-amber-100 text-amber-800 border border-amber-200 dark:bg-amber-950/40 dark:text-amber-300 dark:border-amber-800">
                          Demo Account
                        </span>
                      )}
                      {u.accountType === 1 && (
                        <span className="px-2 py-0.5 rounded text-xs font-medium bg-slate-100 text-slate-700 border border-slate-200 dark:bg-slate-700 dark:text-slate-300 dark:border-slate-600">
                          Clinical Record
                        </span>
                      )}
                    </div>
                  </td>
                  <td className="px-6 py-4 text-gray-900 dark:text-gray-100 font-medium">
                    {u.email || u.Email || "N/A"}
                  </td>
                  <td className="px-6 py-4">
                    <span className="bg-blue-100 text-blue-700 px-2 py-1 rounded text-xs font-medium uppercase">
                      {u.role}
                    </span>
                  </td>
                  <td className="px-6 py-4">
                    {isAdminRole || active ? (
                      <span className="bg-green-100 text-green-700 px-2 py-1 rounded text-xs font-medium">Active</span>
                    ) : (
                      <span className="bg-red-100 text-red-700 px-2 py-1 rounded text-xs font-medium">Frozen</span>
                    )}
                  </td>
                  <td className="px-6 py-4 text-sm text-gray-900 dark:text-gray-100 font-medium">
                    {new Date(u.createdAt).toLocaleString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })}
                  </td>
                  <td className="px-6 py-4 text-sm text-gray-900 dark:text-gray-100 font-medium">
                    {u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : "Never"}
                  </td>
                  <td className="px-6 py-4">
                    {!isAdminRole ? (
                      <button
                        disabled={actionLoading === u.id}
                        onClick={() => toggleStatus(u.id, !active)}
                        className={`px-3 py-1 text-sm font-medium rounded ${
                          active
                            ? "bg-red-600 text-white hover:bg-red-700"
                            : "bg-green-600 text-white hover:bg-green-700"
                        } ${actionLoading === u.id ? "opacity-50 cursor-not-allowed" : ""}`}
                      >
                        {actionLoading === u.id ? "Saving..." : active ? "Freeze" : "Unfreeze"}
                      </button>
                    ) : (
                      <span className="text-xs text-gray-400 italic">Protected</span>
                    )}
                  </td>
                </tr>
                );
              })}
              {filteredUsers.length === 0 && (
                <tr>
                  <td colSpan={7} className="px-6 py-4 text-center text-slate-500">
                    No users found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
