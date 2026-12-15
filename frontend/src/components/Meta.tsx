import { Fragment } from 'react'

/** "Lab - Group 2  |  09:00 to 10:00  |  Cantor 9220": the bars are visual only, screen readers hear commas. */
function Meta({ parts }: { parts: string[] }) {
  return (
    <>
      {parts.filter(Boolean).map((part, i) => (
        <Fragment key={i}>
          {i > 0 && (
            <>
              <span className="sep" aria-hidden="true">|</span>
              <span className="visually-hidden">, </span>
            </>
          )}
          <span className="meta-part">{part}</span>
        </Fragment>
      ))}
    </>
  )
}

export default Meta
