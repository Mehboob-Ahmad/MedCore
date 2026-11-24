"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { motion } from "framer-motion";
import { ShieldCheck, ArrowRight, Loader2 } from "lucide-react";
import { Button, Card, CardContent } from "@medichp/ui";
import { Logo } from "@/components/Logo";

export default function DoctorRegisterRedirectPage() {
  const router = useRouter();

  useEffect(() => {
    // Automatically redirect after a short moment so users can read the notice if bookmarked
    const timer = setTimeout(() => {
      router.replace("/request-demo");
    }, 2500);

    return () => clearTimeout(timer);
  }, [router]);

  return (
    <div className="flex-1 flex items-center justify-center p-4 bg-surface-50 dark:bg-slate-900 bg-[radial-gradient(ellipse_at_top,_var(--tw-gradient-stops))] from-sky-100/50 via-transparent to-transparent min-h-screen">
      <motion.div
        initial={{ opacity: 0, scale: 0.95 }}
        animate={{ opacity: 1, scale: 1 }}
        transition={{ duration: 0.4 }}
        className="w-full max-w-lg"
      >
        <div className="text-center mb-6">
          <Logo href="/" size={38} />
        </div>

        <Card className="border border-sky-100 dark:border-slate-800 shadow-xl overflow-hidden">
          <div className="bg-sky-500 h-2 w-full" />
          <CardContent className="pt-8 pb-8 px-6 text-center space-y-5">
            <div className="w-16 h-16 mx-auto rounded-full bg-sky-100 dark:bg-sky-900/40 flex items-center justify-center text-[var(--color-primary-600)]">
              <ShieldCheck className="w-8 h-8" />
            </div>

            <div className="space-y-2">
              <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
                Doctor Onboarding via Demo Request
              </h1>
              <p className="text-sm text-gray-600 dark:text-gray-300 leading-relaxed">
                Direct public registration for doctors has been retired. In accordance with medical governance, doctors must request a demo first.
              </p>
              <div className="p-3.5 bg-slate-50 dark:bg-slate-800/80 rounded-xl border border-gray-200 dark:border-slate-700 text-xs text-left text-gray-700 dark:text-gray-300 space-y-1.5 mt-4">
                <p className="font-semibold text-gray-900 dark:text-white">Onboarding Flow:</p>
                <p>1. Submit your credentials &amp; practice details via the Demo Request form.</p>
                <p>2. MediCore administration verifies your license &amp; degree documents.</p>
                <p>3. Your portal account is created and login credentials are dispatched to your email.</p>
              </div>
            </div>

            <div className="pt-3 space-y-3">
              <Link href="/request-demo" className="block w-full">
                <Button className="w-full bg-[var(--color-primary-600)] hover:bg-blue-700 text-white font-semibold py-3 flex items-center justify-center" size="lg">
                  <span>Proceed to Request Demo</span>
                  <ArrowRight className="w-4 h-4 ml-2" />
                </Button>
              </Link>

              <div className="flex items-center justify-center gap-2 text-xs text-gray-400">
                <Loader2 className="w-3.5 h-3.5 animate-spin" />
                <span>Redirecting automatically...</span>
              </div>
            </div>
          </CardContent>
        </Card>
      </motion.div>
    </div>
  );
}
