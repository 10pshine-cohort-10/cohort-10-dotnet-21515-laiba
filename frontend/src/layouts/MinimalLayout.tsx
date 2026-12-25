import type { ReactNode } from 'react'
import { Card } from '../components/ui/Card'
import { BrandMark } from './BrandMark'

/** A page outside both portals (no access, not found): the brand and one centred message. */
export function MinimalLayout({ children }: { children: ReactNode }) {
  return (
    <div className="flex min-h-svh flex-col items-center justify-center gap-8 bg-bg px-4 py-12">
      <BrandMark />
      <main className="w-full max-w-lg">
        <Card>{children}</Card>
      </main>
    </div>
  )
}
