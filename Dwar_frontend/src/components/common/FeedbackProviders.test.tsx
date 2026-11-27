import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ToastProvider } from './Toast/ToastProvider'
import { useToast } from './Toast/useToast'
import { ConfirmDialogProvider } from './ConfirmDialog/ConfirmDialogProvider'
import { useConfirm } from './ConfirmDialog/useConfirm'

function ToastTrigger() {
  const { showSuccess } = useToast()
  return <button onClick={() => showSuccess('Saved', 0)}>Toast</button>
}
function ConfirmTrigger({ resolved }: { resolved: (value: boolean) => void }) {
  const confirm = useConfirm()
  return <button onClick={async () => resolved(await confirm({ title: 'Deactivate?', message: 'Confirm change' }))}>Open</button>
}

describe('global feedback providers', () => {
  it('shows a message popup and closes it with OK', async () => {
    const user = userEvent.setup()
    render(
      <ToastProvider>
        <ToastTrigger />
      </ToastProvider>,
    )
    await user.click(screen.getByText('Toast'))
    expect(screen.getByText('Saved')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Success' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'OK' }))
    expect(screen.queryByText('Saved')).not.toBeInTheDocument()
  })

  it('resolves confirmation true and false', async () => {
    const user = userEvent.setup()
    const resolved = vi.fn()
    render(
      <ConfirmDialogProvider>
        <ConfirmTrigger resolved={resolved} />
      </ConfirmDialogProvider>,
    )
    await user.click(screen.getByText('Open'))
    await user.click(screen.getByText('Confirm'))
    expect(resolved).toHaveBeenLastCalledWith(true)
    await user.click(screen.getByText('Open'))
    await user.click(screen.getByText('Cancel'))
    expect(resolved).toHaveBeenLastCalledWith(false)
  })
})
