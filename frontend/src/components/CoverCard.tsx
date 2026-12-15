import type { ReactNode } from 'react'

/** White card with a decorative cover photo along its top edge. */
function CoverCard({ cover, className = '', children, ...rest }: { cover: string; className?: string; children: ReactNode } & React.HTMLAttributes<HTMLElement>) {
  return (
    <section className={`card ${className}`} {...rest}>
      <img className="card__cover" src={cover} alt="" />
      {children}
    </section>
  )
}

export default CoverCard
