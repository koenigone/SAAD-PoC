import type { ButtonHTMLAttributes } from 'react'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary'
  full?: boolean
}

/** Figma Button: Primary (dark) or Secondary (outlined), 48px high. */
function Button({ variant = 'primary', full = false, className = '', type = 'button', ...rest }: ButtonProps) {
  return <button type={type} className={`button button--${variant}${full ? ' button--full' : ''} ${className}`} {...rest} />
}

export default Button
