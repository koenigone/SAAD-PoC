import { useEffect, useRef, type ReactNode } from 'react'
import Button from './Button'

/**
 * Modal dialog (help overlay and short information). Native <dialog>: the page behind is inert,
 * Esc closes it and focus goes back to the control that opened it.
 */
function Dialog({ title, open, onClose, sheet = false, children }: {
  title: string
  open: boolean
  onClose: () => void
  sheet?: boolean
  children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const opener = useRef<Element | null>(null)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) {
      opener.current = document.activeElement
      dialog.showModal()
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open])

  return (
    <dialog
      ref={ref}
      className={`dialog${sheet ? ' dialog--sheet' : ''}`}
      aria-labelledby="dialog-title"
      onClose={() => {
        onClose()
        if (opener.current instanceof HTMLElement) opener.current.focus()
      }}
    >
      {open && (
        <div className="dialog__body">
          <h2 id="dialog-title" className="dialog__title">{title}</h2>
          {children}
          <Button variant="secondary" onClick={() => ref.current?.close()}>Close</Button>
        </div>
      )}
    </dialog>
  )
}

export default Dialog
