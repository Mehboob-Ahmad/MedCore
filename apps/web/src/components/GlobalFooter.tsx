"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Mail, ShieldCheck } from "lucide-react";
import { Logo } from "@/components/Logo";

const InstagramIcon = ({ className }: { className?: string }) => (
  <svg
    xmlns="http://www.w3.org/2000/svg"
    width="20"
    height="20"
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    strokeWidth="2"
    strokeLinecap="round"
    strokeLinejoin="round"
    className={className}
  >
    <rect width="20" height="20" x="2" y="2" rx="5" ry="5" />
    <path d="M16 11.37A4 4 0 1 1 12.63 8 4 4 0 0 1 16 11.37z" />
    <line x1="17.5" x2="17.51" y1="6.5" y2="6.5" />
  </svg>
);

export function GlobalFooter() {
  const pathname = usePathname();
  const isDashboard =
    pathname?.startsWith("/patient") ||
    pathname?.startsWith("/doctor") ||
    pathname?.startsWith("/admin");

  if (isDashboard) return null;

  return (
    <footer
      id="contacts"
      className="border-t border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 mt-auto"
    >
      <div className="container mx-auto px-4 py-10">
        <div className="grid grid-cols-1 md:grid-cols-3 gap-8 pb-8 border-b border-slate-200 dark:border-slate-800">
          {/* Brand Summary */}
          <div className="space-y-3">
            <Logo size={30} />
            <p className="text-sm text-slate-600 dark:text-slate-400 max-w-xs leading-relaxed">
              Structured clinical records, verified practitioner workflows, and secure patient care management.
            </p>
          </div>

          {/* Legal & Governance */}
          <div className="space-y-3 md:mx-auto">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
              Legal &amp; Governance
            </h3>
            <ul className="space-y-2 text-sm text-slate-700 dark:text-slate-300">
              <li>
                <Link
                  href="/privacy"
                  className="hover:text-[var(--color-primary-600)] dark:hover:text-sky-400 transition-colors"
                >
                  Privacy Policy
                </Link>
              </li>
              <li>
                <Link
                  href="/terms"
                  className="hover:text-[var(--color-primary-600)] dark:hover:text-sky-400 transition-colors"
                >
                  Terms of Service
                </Link>
              </li>
              <li className="flex items-center gap-1.5 text-slate-500 dark:text-slate-400 text-xs pt-1">
                <ShieldCheck className="w-4 h-4 text-emerald-600 shrink-0" />
                <span>Role-based clinical access &amp; audit logging</span>
              </li>
            </ul>
          </div>

          {/* Support & Contact */}
          <div className="space-y-3 md:ml-auto">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-500 dark:text-slate-400">
              Support &amp; Contact
            </h3>
            <div className="flex flex-col items-start gap-2.5">
              <a
                href="mailto:medichp.official@gmail.com"
                className="inline-flex items-center gap-2 text-sm font-medium text-[var(--color-primary-600)] dark:text-sky-400 hover:underline"
              >
                <Mail className="w-4 h-4 shrink-0" />
                <span>medichp.official@gmail.com</span>
              </a>
              <a
                href="https://www.instagram.com/medichp_com/?hl=en"
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex items-center gap-2 text-sm text-slate-600 dark:text-slate-400 hover:text-slate-900 dark:hover:text-white transition-colors"
              >
                <InstagramIcon className="w-4 h-4 shrink-0" />
                <span>@medichp_com</span>
              </a>
            </div>
          </div>
        </div>

        <div className="pt-6 flex items-center justify-center text-center text-xs text-slate-500 dark:text-slate-400">
          <span>&copy; Copyrights Codbiz 2026. All rights reserved.</span>
        </div>
      </div>
    </footer>
  );
}
