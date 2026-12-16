import { Fragment } from 'react';

interface MetaProps {
  parts: string[];
}

const Meta = ({ parts }: MetaProps) => {
  return (
    <>
      {parts.filter(Boolean).map((part, i) => (
        <Fragment key={i}>
          {/* screen readers use commas between the details */}
          {i > 0 && (
            <>
              <span className="sep" aria-hidden="true">
                |
              </span>
              <span className="visually-hidden">, </span>
            </>
          )}
          <span className="meta-part">{part}</span>
        </Fragment>
      ))}
    </>
  );
};

export default Meta;
