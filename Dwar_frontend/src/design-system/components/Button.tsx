import type { ButtonHTMLAttributes } from 'react'
import { ui } from '../tokens'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary' | 'danger' | 'ghost'
}

const variants = { primary: ui.primaryButton, secondary: ui.secondaryButton, danger: ui.dangerButton, ghost: ui.ghostButton }

export function Button({ variant = 'primary', className = '', type = 'button', ...props }: ButtonProps) {
  return <button type={type} className={`${variants[variant]} ${className}`} {...props} />
}
