import type { ButtonHTMLAttributes } from 'react';

type Props = ButtonHTMLAttributes<HTMLButtonElement> & { variant?: 'primary' | 'secondary' | 'danger' };

export function Button({ className = '', variant = 'primary', type = 'button', ...props }: Props) {
  return <button type={type} {...props} className={`button button-${variant} ${className}`} />;
}
