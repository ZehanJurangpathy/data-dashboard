type PlaceholderPageProps = {
  title: string
  description: string
}

export default function PlaceholderPage({
  title,
  description,
}: PlaceholderPageProps) {
  return (
    <section
      aria-labelledby="page-title"
      className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-9"
    >
      <div className="mb-6 inline-flex items-center gap-2 rounded-full bg-indigo-50 px-3 py-1 text-xs font-semibold tracking-wide text-indigo-700">
        <span aria-hidden="true" className="size-1.5 rounded-full bg-indigo-500" />
        WORKSPACE
      </div>
      <h1
        className="max-w-2xl text-3xl font-semibold tracking-tight text-slate-950 sm:text-4xl"
        id="page-title"
      >
        {title}
      </h1>
      <p className="mt-4 max-w-2xl text-base leading-7 text-slate-600">
        {description}
      </p>
      <div className="mt-9 border-t border-slate-100 pt-5 text-sm text-slate-500">
        This area is a placeholder for future product features.
      </div>
    </section>
  )
}
