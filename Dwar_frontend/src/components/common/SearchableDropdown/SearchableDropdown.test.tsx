import { fireEvent, render as baseRender, screen, waitFor } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import type { ReactElement } from 'react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { SearchableDropdown } from './SearchableDropdown'
import { useSearchableDropdown } from './useSearchableDropdown'
import { getDropdownItemsByIds } from './dropdownApi'

vi.mock('./useSearchableDropdown', () => ({ useSearchableDropdown: vi.fn() }))
const mockedQuery = vi.mocked(useSearchableDropdown)
vi.mock('./dropdownApi', () => ({ getDropdownItemsByIds: vi.fn() }))

function render(ui: ReactElement) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const wrap = (node: ReactElement) => <QueryClientProvider client={client}>{node}</QueryClientProvider>
  const result = baseRender(wrap(ui))
  return { ...result, rerender: (next: ReactElement) => result.rerender(wrap(next)) }
}

function query(overrides = {}) {
  return {
    data: {
      pages: [
        {
          items: [
            { value: '1', label: 'Low' },
            { value: '2', label: 'High' },
          ],
        },
      ],
    },
    isLoading: false,
    isError: false,
    hasNextPage: false,
    isFetchingNextPage: false,
    fetchNextPage: vi.fn(),
    ...overrides,
  } as unknown as ReturnType<typeof useSearchableDropdown>
}

describe('SearchableDropdown', () => {
  beforeEach(() => mockedQuery.mockReturnValue(query()))

  it('supports single and multiple selection', async () => {
    const user = userEvent.setup()
    const single = vi.fn()
    const multiple = vi.fn()
    const { rerender } = render(<SearchableDropdown dropdownKey="priority" value={null} onChange={single} />)
    await user.click(screen.getByRole('combobox'))
    await user.click(screen.getByText('Low'))
    expect(single).toHaveBeenCalledWith('1', { value: '1', label: 'Low' })
    rerender(<SearchableDropdown dropdownKey="priority" value={['1']} multiple onChange={multiple} />)
    fireEvent.blur(screen.getByRole('combobox'))
    fireEvent.focus(screen.getByRole('combobox'))
    await user.click(screen.getByText(/High/))
    expect(multiple).toHaveBeenCalledWith(['1', '2'])
  })

  it('loads the next page near the scroll boundary', () => {
    const fetchNextPage = vi.fn()
    mockedQuery.mockReturnValue(query({ hasNextPage: true, fetchNextPage }))
    render(<SearchableDropdown dropdownKey="priority" value={null} onChange={vi.fn()} />)
    fireEvent.focus(screen.getByRole('combobox'))
    const list = screen.getByRole('listbox')
    Object.defineProperties(list, { scrollHeight: { value: 100 }, scrollTop: { value: 60 }, clientHeight: { value: 40 } })
    fireEvent.scroll(list)
    expect(fetchNextPage).toHaveBeenCalledOnce()
  })

  it('shows the selected value label, looking it up by id when it is not on the first page', async () => {
    mockedQuery.mockReturnValue(query({ isSuccess: true }))
    vi.mocked(getDropdownItemsByIds).mockResolvedValue({
      items: [{ value: '99', label: 'Archived option' }],
      totalCount: 1,
      page: 1,
      pageSize: 1,
    })
    const { rerender } = render(<SearchableDropdown dropdownKey="priority" value="2" onChange={vi.fn()} />)
    expect(screen.getByRole('combobox')).toHaveValue('High')
    expect(getDropdownItemsByIds).not.toHaveBeenCalled()
    rerender(<SearchableDropdown dropdownKey="priority" value="99" onChange={vi.fn()} />)
    await waitFor(() => expect(screen.getByRole('combobox')).toHaveValue('Archived option'))
    expect(getDropdownItemsByIds).toHaveBeenCalledWith('priority', ['99'])
  })

  it('hides excluded values', () => {
    render(<SearchableDropdown dropdownKey="priority" value={null} excludeValues={['1']} onChange={vi.fn()} />)
    fireEvent.focus(screen.getByRole('combobox'))
    expect(screen.queryByText('Low')).not.toBeInTheDocument()
    expect(screen.getByText('High')).toBeInTheDocument()
  })

  it('renders the API error state', () => {
    mockedQuery.mockReturnValue(query({ data: undefined, isError: true }))
    render(<SearchableDropdown dropdownKey="priority" value={null} onChange={vi.fn()} />)
    fireEvent.focus(screen.getByRole('combobox'))
    expect(screen.getByText('Unable to load options.')).toBeInTheDocument()
  })
})
