import { icons } from '../../assets';
import Button from './button';

interface LoadingStateProps {
  title: string;
}

export const LoadingState = ({ title }: LoadingStateProps) => {
  return (
    <div className="page">
      <h1>{title}</h1>
      <p role="status" className="summary__label">
        Loading…
      </p>
    </div>
  );
};

const problems = {
  unavailable: {
    heading: 'Service not available',
    text: 'The attendance service cannot be reached right now. Try again in a moment. If you are in class, your tutor can record you manually.',
  },
  'no-access': {
    heading: 'No access',
    text: 'Your account does not have access to this part of the attendance system. If you think this is wrong, contact the IT Service Desk.',
  },
};

interface ProblemStateProps {
  title: string;
  kind: keyof typeof problems;
  onRetry?: () => void;
}

export const ProblemState = ({ title, kind, onRetry }: ProblemStateProps) => {
  const { heading, text } = problems[kind];

  return (
    <div className="page">
      <h1>{title}</h1>
      <section className="card state-card" role="alert" aria-labelledby="problem-title">
        <img className="state-card__icon" src={icons.alert} alt="" />
        <h2 id="problem-title" className="session-card__title">
          {heading}
        </h2>
        <p>{text}</p>
        {onRetry && (
          <Button variant="secondary" onClick={onRetry}>
            Try again
          </Button>
        )}
      </section>
    </div>
  );
};
