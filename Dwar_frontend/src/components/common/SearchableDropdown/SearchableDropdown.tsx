import { useMemo, useState, type KeyboardEvent, type UIEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getDropdownItemsByIds } from './dropdownApi'
import { Input } from '../../../design-system/components/Input'
import type { DropdownItem, SearchableDropdownProps } from './SearchableDropdown.types'
import { useSearchableDropdown } from './useSearchableDropdown'
import { t } from '../../../i18n'

export function SearchableDropdown({
  dropdownKey,
  value,
  onChange,
  multiple = false,
  placeholder = 'Search and select',
  disabled = false,
  selectedLabel = null,
  excludeValues,
}: SearchableDropdownProps) {
  const [search, setSearch] = useState('')
  const [isOpen, setIsOpen] = useState(false)
  const [activeIndex, setActiveIndex] = useState(0)
  const query = useSearchableDropdown(dropdownKey, search, !disabled)
  const allItems = useMemo(() => query.data?.pages.flatMap((page) => page.items) ?? [], [query.data])
  const items = useMemo(
    () => (excludeValues?.length ? allItems.filter((item) => !excludeValues.includes(item.value)) : allItems),
    [allItems, excludeValues],
  )
  const selectedValues = Array.isArray(value) ? value : value ? [value] : []
  // Show the selected option's label when the field is not being edited, so a value restored from state
  // (tenant context, edit forms) is visible instead of an empty box.
  const singleValue = !multiple && typeof value === 'string' ? value : null
  const loadedLabel = singleValue ? allItems.find((item) => item.value === singleValue)?.label : undefined
  // The selected value may not be on the first loaded page (or may be inactive now): look it up by id.
  const labelQuery = useQuery({
    meta: { silent: true },
    queryKey: ['dropdown-label', dropdownKey, singleValue],
    queryFn: () => getDropdownItemsByIds(dropdownKey, [singleValue!]),
    enabled: !!singleValue && !disabled && !loadedLabel && !selectedLabel && query.isSuccess,
    staleTime: 5 * 60 * 1000,
  })
  const resolvedLabel = singleValue
    ? t(loadedLabel ?? selectedLabel ?? labelQuery.data?.items.find((item) => item.value === singleValue)?.label ?? '')
    : ''
  const displayValue = isOpen ? search : !multiple && !value ? '' : search || resolvedLabel

  function choose(item: DropdownItem) {
    if (multiple) {
      const next = selectedValues.includes(item.value) ? selectedValues.filter((id) => id !== item.value) : [...selectedValues, item.value]
      onChange(next)
    } else {
      onChange(item.value, item)
      setSearch(t(item.label))
      setIsOpen(false)
    }
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Escape') {
      setIsOpen(false)
      return
    }
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setIsOpen(true)
      setActiveIndex((index) => Math.min(index + 1, items.length - 1))
    }
    if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActiveIndex((index) => Math.max(index - 1, 0))
    }
    if (event.key === 'Enter' && isOpen && items[activeIndex]) {
      event.preventDefault()
      choose(items[activeIndex])
    }
  }

  function handleScroll(event: UIEvent<HTMLUListElement>) {
    const element = event.currentTarget
    if (element.scrollHeight - element.scrollTop - element.clientHeight < 48 && query.hasNextPage && !query.isFetchingNextPage)
      void query.fetchNextPage()
  }

  return (
    <div className="relative">
      <Input
        role="combobox"
        aria-expanded={isOpen}
        aria-controls={`${dropdownKey}-options`}
        aria-autocomplete="list"
        disabled={disabled}
        placeholder={placeholder}
        value={displayValue}
        onFocus={() => {
          if (search === resolvedLabel) setSearch('')
          setIsOpen(true)
        }}
        onBlur={() => setIsOpen(false)}
        onChange={(event) => {
          setSearch(event.target.value)
          setActiveIndex(0)
          setIsOpen(true)
        }}
        onKeyDown={handleKeyDown}
      />
      {multiple && selectedValues.length > 0 && (
        <p className="mt-1 text-xs text-slate-500">{t('{{count}} selected', { count: selectedValues.length })}</p>
      )}
      {isOpen && !disabled && (
        <ul
          id={`${dropdownKey}-options`}
          role="listbox"
          aria-multiselectable={multiple || undefined}
          onScroll={handleScroll}
          className="absolute z-20 mt-1 max-h-60 w-full overflow-auto rounded-lg border border-slate-200 bg-white p-1 shadow-lg"
        >
          {query.isLoading && <li className="px-3 py-2 text-sm text-slate-500">{t('Loading…')}</li>}
          {query.isError && <li className="px-3 py-2 text-sm text-rose-600">{t('Unable to load options.')}</li>}
          {!query.isLoading && !query.isError && items.length === 0 && (
            <li className="px-3 py-2 text-sm text-slate-500">{t('No options found.')}</li>
          )}
          {items.map((item, index) => {
            const selected = selectedValues.includes(item.value)
            return (
              <li key={item.value} role="option" aria-selected={selected}>
                <button
                  type="button"
                  onMouseDown={(event) => event.preventDefault()}
                  onClick={() => choose(item)}
                  className={`w-full rounded-md px-3 py-2 text-left text-sm ${index === activeIndex ? 'bg-indigo-50 text-indigo-800' : 'text-slate-700 hover:bg-slate-50'}`}
                >
                  {t(item.label)}
                  {selected ? ' ✓' : ''}
                </button>
              </li>
            )
          })}
          {query.isFetchingNextPage && <li className="px-3 py-2 text-sm text-slate-500">{t('Loading more…')}</li>}
        </ul>
      )}
    </div>
  )
}
