export default function TermsOfServicePage() {
  return (
    <div className="container mx-auto px-4 py-12 max-w-3xl space-y-6">
      <div className="border-b border-slate-200 dark:border-slate-800 pb-4">
        <h1 className="text-2xl font-bold text-slate-900 dark:text-white">Terms of Service</h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          MedicHp Healthcare Management Platform Usage Terms
        </p>
      </div>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">1. Authorized Clinical Use</h2>
        <p>
          MedicHp provides scheduling, consultation documentation, and care coordination tools for verified practitioners and patients. Practitioners are responsible for verifying all clinical decisions and prescriptions.
        </p>
      </section>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">2. Account &amp; Demo Isolation</h2>
        <p>
          Demo sandbox accounts are strictly for training and workflow evaluation using synthetic mock data and must not be used for real patient care.
        </p>
      </section>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">3. Support</h2>
        <p>
          For assistance or account inquiries, contact{" "}
          <a href="mailto:medichp.official@gmail.com" className="text-[var(--color-primary-600)] hover:underline">
            medichp.official@gmail.com
          </a>.
        </p>
      </section>
    </div>
  );
}

