import { icons } from '../assets'
import Button from './Button'

/** Loading: a heading and a polite "Loading…" so screen readers know something is happening. */
export function LoadingState({ title }: { title: string }) {
  return (
    <div className="page">
      <h1>{title}</h1>
      <p role="status" className="summary__label">Loading…</p>
    </div>
  )
}

const problems = {
  unavailable: {
    heading: 'Service not available',
    text: 'The attendance service cannot be reached right now. Try again in a moment. If you are in class, your tutor can record you manually.',
  },
  'no-access': {
    heading: 'No access',
    text: 'Your account does not have access to this part of the attendance system. If you think this is wrong, contact the IT Service Desk.',
  },
}

/** Whole-screen problem, built from the result card style. */
export function ProblemState({ title, kind, onRetry }: { title: string; kind: keyof typeof problems; onRetry?: () => void }) {
  const p = problems[kind]
  return (
    <div className="page">
      <h1>{title}</h1>
      <section className="card state-card" role="alert" aria-labelledby="problem-title">
        <img className="state-card__icon" src={icons.alert} alt="" />
        <h2 id="problem-title" className="session-card__title">{p.heading}</h2>
        <p>{p.text}</p>
        {onRetry && <Button variant="secondary" onClick={onRetry}>Try again</Button>}
      </section>
    </div>
  )
}
