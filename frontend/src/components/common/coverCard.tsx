import type { ReactNode } from 'react';

interface CoverCardProps extends React.HTMLAttributes<HTMLElement> {
  cover: string;
  children: ReactNode;
}

const CoverCard = ({ cover, className = '', children, ...rest }: CoverCardProps) => {
  return (
    <section className={`card ${className}`} {...rest}>
      <img className="card__cover" src={cover} alt="" />
      {children}
    </section>
  );
};

export default CoverCard;
