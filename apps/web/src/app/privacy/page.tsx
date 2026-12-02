export default function PrivacyPolicyPage() {
  return (
    <div className="container mx-auto px-4 py-12 max-w-3xl space-y-6">
      <div className="border-b border-slate-200 dark:border-slate-800 pb-4">
        <h1 className="text-2xl font-bold text-slate-900 dark:text-white">Privacy Policy</h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          MedicHp Clinical Data Protection &amp; Access Governance
        </p>
      </div>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">1. Clinical Record Confidentiality</h2>
        <p>
          Patient demographics, diagnoses, prescriptions, and clinical notes are accessible strictly to the patient and authorized healthcare practitioners with an established care relationship, subject to patient data-sharing consent.
        </p>
      </section>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">2. Doctor-Owned Record Integrity</h2>
        <p>
          Each consultation entry is owned by the authoring practitioner. Finalized clinical records remain immutable and preserve their original medical author, with amendments recorded as timestamped addenda.
        </p>
      </section>

      <section className="space-y-3 text-sm text-slate-700 dark:text-slate-300 leading-relaxed">
        <h2 className="text-base font-semibold text-slate-900 dark:text-white">3. Audit &amp; Security Controls</h2>
        <p>
          All access, creation, finalization, and amendment actions generate security audit trail entries. For privacy inquiries, contact{" "}
          <a href="mailto:medichp.official@gmail.com" className="text-[var(--color-primary-600)] hover:underline">
            medichp.official@gmail.com
          </a>.
        </p>
      </section>
    </div>
  );
}

