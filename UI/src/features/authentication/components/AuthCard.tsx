import type { PropsWithChildren } from 'react'

type AuthCardProps = PropsWithChildren<{
  title: string
  description: string
}>

export default function AuthCard({ children, description, title }: AuthCardProps) {
  return (
    <main className="grid min-h-screen place-items-center px-4 py-10">
      <section className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8">
        <div className="mb-7">
          <div className="mb-5 grid size-10 place-items-center rounded-xl bg-indigo-600 text-sm font-bold text-white">
            DD
          </div>
          <h1 className="text-2xl font-semibold text-slate-950">{title}</h1>
          <p className="mt-2 text-sm leading-6 text-slate-600">{description}</p>
        </div>
        {children}
      </section>
    </main>
  )
}
