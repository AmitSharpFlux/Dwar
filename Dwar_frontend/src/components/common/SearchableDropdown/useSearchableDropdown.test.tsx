import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, renderHook } from '@testing-library/react'
import type { ReactNode } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { useSearchableDropdown } from './useSearchableDropdown'
import { getDropdownItems } from './dropdownApi'

vi.mock('./dropdownApi', () => ({ getDropdownItems: vi.fn() }))

describe('useSearchableDropdown', () => {
  afterEach(() => vi.useRealTimers())

  it('debounces search by 300ms and supplies pagination metadata', async () => {
    vi.useFakeTimers()
    vi.mocked(getDropdownItems).mockResolvedValue({ items: [], totalCount: 40, page: 1, pageSize: 20 })
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    const wrapper = ({ children }: { children: ReactNode }) => <QueryClientProvider client={client}>{children}</QueryClientProvider>
    const { rerender } = renderHook(({ search }) => useSearchableDropdown('priority', search), { initialProps: { search: '' }, wrapper })
    await act(async () => {
      await vi.runAllTimersAsync()
    })
    vi.mocked(getDropdownItems).mockClear()

    rerender({ search: 'high' })
    await act(async () => {
      await vi.advanceTimersByTimeAsync(299)
    })
    expect(getDropdownItems).not.toHaveBeenCalled()
    await act(async () => {
      await vi.advanceTimersByTimeAsync(1)
    })
    await act(async () => {
      await Promise.resolve()
      await Promise.resolve()
    })
    expect(getDropdownItems).toHaveBeenCalledWith('priority', 'high', 1)
  })
})
