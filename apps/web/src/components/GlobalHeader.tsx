"use client";

import { useState, useEffect } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Menu, X, LogOut, User } from "lucide-react";
import { NavbarAuthMenu } from "@/components/NavbarAuthMenu";
import { useAuth } from "@/contexts/AuthContext";
import { Logo } from "@/components/Logo";

export function GlobalHeader() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const { user, isAuthenticated, role, logout } = useAuth();
  const pathname = usePathname();

  useEffect(() => {
    setMobileMenuOpen(false);
  }, [pathname]);

  const handleLogout = async () => {
    try {
      await logout();
      setMobileMenuOpen(false);
    } catch (e) {
      console.error(e);
    }
  };

  let dashboardLink = "/";
  if (role === "Doctor") dashboardLink = "/doctor/dashboard";
  else if (role === "Patient") dashboardLink = "/patient/dashboard";
  else if (role === "SystemAdmin" || role === "Admin") dashboardLink = "/admin/dashboard";

  return (
    <header className="relative z-40 w-full border-b border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900">
      <div className="container mx-auto px-4 h-16 flex items-center justify-between">
        <div className="flex-1 flex justify-start">
          <Logo href={dashboardLink} onClick={() => setMobileMenuOpen(false)} size={34} />
        </div>

        {/* Desktop Navigation */}
        <nav className="hidden lg:flex flex-1 items-center justify-center gap-8 text-sm font-medium">
          <Link
            href="/features"
            className="text-slate-700 dark:text-slate-300 hover:text-[var(--color-primary-600)] dark:hover:text-sky-400 transition-colors"
          >
            Features
          </Link>
          <Link
            href="/request-demo"
            className="text-slate-700 dark:text-slate-300 hover:text-[var(--color-primary-600)] dark:hover:text-sky-400 transition-colors"
          >
            Request a Demo
          </Link>
          <Link
            href="/#contacts"
            className="text-slate-700 dark:text-slate-300 hover:text-[var(--color-primary-600)] dark:hover:text-sky-400 transition-colors"
          >
            Contacts
          </Link>
        </nav>

        <div className="flex-1 flex justify-end items-center gap-3">
          <div className="hidden lg:block">
            <NavbarAuthMenu />
          </div>
          <button
            type="button"
            className="lg:hidden p-2 -mr-2 text-slate-700 dark:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-md transition-colors focus:outline-none focus:ring-2 focus:ring-[var(--color-primary-600)]"
            onClick={() => setMobileMenuOpen(!mobileMenuOpen)}
            aria-label="Toggle Menu"
            aria-expanded={mobileMenuOpen}
          >
            {mobileMenuOpen ? <X className="w-6 h-6" /> : <Menu className="w-6 h-6" />}
          </button>
        </div>
      </div>

      {/* Mobile Navigation Dropdown */}
      {mobileMenuOpen && (
        <div className="lg:hidden border-t border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900">
          <nav className="container mx-auto px-4 py-4 flex flex-col space-y-2">
            <Link
              href="/features"
              className="font-medium text-slate-800 dark:text-slate-200 py-2 px-3 rounded-md hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
              onClick={() => setMobileMenuOpen(false)}
            >
              Features
            </Link>
            <Link
              href="/request-demo"
              className="font-medium text-slate-800 dark:text-slate-200 py-2 px-3 rounded-md hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors flex items-center justify-between"
              onClick={() => setMobileMenuOpen(false)}
            >
              <span>Request a Demo</span>
              <span className="text-xs px-2 py-0.5 rounded bg-slate-100 dark:bg-slate-800 text-[var(--color-primary-600)] font-medium">
                Doctor Onboarding
              </span>
            </Link>
            <Link
              href="/#contacts"
              className="font-medium text-slate-800 dark:text-slate-200 py-2 px-3 rounded-md hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors"
              onClick={() => setMobileMenuOpen(false)}
            >
              Contacts
            </Link>

            <div className="pt-2 border-t border-slate-200 dark:border-slate-800">
              {isAuthenticated && user ? (
                <div className="space-y-2">
                  <Link
                    href={dashboardLink}
                    className="flex items-center gap-3 font-medium text-[var(--color-primary-600)] dark:text-sky-400 py-2 px-3 rounded-md bg-slate-50 dark:bg-slate-800"
                    onClick={() => setMobileMenuOpen(false)}
                  >
                    <User className="w-4 h-4" />
                    <span>
                      {user.firstName} {user.lastName} ({role || "Dashboard"})
                    </span>
                  </Link>
                  <button
                    type="button"
                    onClick={handleLogout}
                    className="flex items-center gap-3 w-full font-medium text-red-600 hover:text-red-700 py-2 px-3 rounded-md hover:bg-red-50 dark:hover:bg-red-950/20 text-left transition-colors"
                  >
                    <LogOut className="w-4 h-4" />
                    <span>Log out</span>
                  </button>
                </div>
              ) : (
                <div className="flex flex-col gap-2 pt-1">
                  <Link
                    href="/login"
                    className="w-full text-center py-2 rounded-md border border-[var(--color-primary-600)] text-[var(--color-primary-600)] dark:text-sky-400 dark:border-sky-400 font-medium hover:bg-slate-50 dark:hover:bg-slate-800 transition-colors"
                    onClick={() => setMobileMenuOpen(false)}
                  >
                    Log in
                  </Link>
                  <Link
                    href="/request-demo"
                    className="w-full text-center py-2 rounded-md bg-[var(--color-primary-600)] text-white font-medium hover:bg-blue-700 transition-colors"
                    onClick={() => setMobileMenuOpen(false)}
                  >
                    Request a Demo
                  </Link>
                </div>
              )}
            </div>
          </nav>
        </div>
      )}
    </header>
  );
}
