"use client";

import React, { createContext, useContext, useState, useEffect } from "react";
import { AuthService } from "@medichp/api-client";
import { useRouter } from "next/navigation";

export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  roles?: string[];
  role?: string;
  isDemoAccount?: boolean;
  [key: string]: any;
}

interface AuthContextType {
  user: User | null;
  loading: boolean;
  isAuthenticated: boolean;
  role: string | null;
  login: (credentials: any) => Promise<void>;
  logout: () => Promise<void>;
  forgotPassword: (data: { email: string }) => Promise<void>;
  resetPassword: (data: any) => Promise<void>;
  registerPatient: (data: any) => Promise<void>;
  registerDoctor: (data: any) => Promise<void>;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const router = useRouter();

  useEffect(() => {
    const checkAuth = async () => {
      try {
        // Hydrate session from HttpOnly cookies (withCredentials) or existing token,
        // automatically triggering silent refresh via the refresh cookie if needed.
        const res = await AuthService.getProfile();
        if (res?.success && res.data) {
          setUser(res.data);
        } else {
          localStorage.removeItem("medichp_token");
          localStorage.removeItem("medichp_refresh_token");
          sessionStorage.removeItem("medichp_token");
          sessionStorage.removeItem("medichp_refresh_token");
        }
      } catch {
        localStorage.removeItem("medichp_token");
        localStorage.removeItem("medichp_refresh_token");
        sessionStorage.removeItem("medichp_token");
        sessionStorage.removeItem("medichp_refresh_token");
      } finally {
        setLoading(false);
      }
    };

    checkAuth();
  }, []);

  const login = async (credentials: any) => {
    const res = await AuthService.login(credentials);
    if (res.success && res.data) {
      if (credentials.rememberMe) {
        localStorage.setItem("medichp_token", res.data.accessToken);
        localStorage.setItem("medichp_refresh_token", res.data.refreshToken);
      } else {
        sessionStorage.setItem("medichp_token", res.data.accessToken);
        sessionStorage.setItem("medichp_refresh_token", res.data.refreshToken);
      }
      setUser(res.data.user);
      
      const userRoles = res.data.user.roles || res.data.user.Roles || [];
      const primaryRole = userRoles.length > 0 ? userRoles[0] : res.data.user.role;
      
      if (primaryRole === "Doctor") {
        router.push("/doctor/dashboard");
      } else if (primaryRole === "Patient") {
        router.push("/patient/dashboard");
      } else if (primaryRole === "SystemAdmin" || primaryRole === "Admin") {
        router.push("/admin/dashboard");
      } else {
        router.push("/");
      }
    } else {
      throw new Error(res.message || "Login failed");
    }
  };

  const registerPatient = async (data: any) => {
    const res = await AuthService.registerPatient(data);
    if (!res.success) {
      throw new Error(res.message || "Registration failed");
    }
    // Return void to allow the component to handle the success UI.
  };

  const registerDoctor = async (data: any) => {
    const res = await AuthService.registerDoctor(data);
    if (!res.success) {
      throw new Error(res.message || "Registration failed");
    }
    // Return void to allow the component to handle the success UI.
  };

  const logout = async () => {
    try {
      await AuthService.logout();
    } catch (e) {
      console.error("Logout API failed", e);
    } finally {
      localStorage.removeItem("medichp_token");
      localStorage.removeItem("medichp_refresh_token");
      sessionStorage.removeItem("medichp_token");
      sessionStorage.removeItem("medichp_refresh_token");
      setUser(null);
      window.location.href = "/login";
    }
  };

  const forgotPassword = async (data: { email: string }) => {
    await AuthService.forgotPassword(data);
  };

  const resetPassword = async (data: any) => {
    await AuthService.resetPassword(data);
  };

  const userRoles = user?.roles || (user as any)?.Roles || [];
  const role = userRoles.length > 0 ? userRoles[0] : (user?.role || null);
  const isAuthenticated = !!user;

  return (
    <AuthContext.Provider value={{ 
      user, 
      loading, 
      isAuthenticated,
      role,
      login, 
      logout, 
      forgotPassword, 
      resetPassword, 
      registerPatient, 
      registerDoctor 
    }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return context;
}
