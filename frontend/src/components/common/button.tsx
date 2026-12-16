import type { ButtonHTMLAttributes } from 'react';

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary';
  full?: boolean;
}

const Button = ({
  variant = 'primary',
  full = false,
  className = '',
  type = 'button',
  ...rest
}: ButtonProps) => {
  return (
    <button
      type={type}
      className={`button button--${variant}${full ? ' button--full' : ''} ${className}`}
      {...rest}
    />
  );
};

export default Button;
