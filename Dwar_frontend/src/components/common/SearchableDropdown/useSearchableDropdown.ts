import { useEffect, useState } from 'react'
import { useInfiniteQuery } from '@tanstack/react-query'
import { getDropdownItems } from './dropdownApi'

export function useSearchableDropdown(dropdownKey: string, search: string, enabled = true) {
  const [debouncedSearch, setDebouncedSearch] = useState(search)

  useEffect(() => {
    const timer = window.setTimeout(() => setDebouncedSearch(search), 300)
    return () => window.clearTimeout(timer)
  }, [search])

  return useInfiniteQuery({
    meta: { silent: true },
    queryKey: ['dropdown', dropdownKey, debouncedSearch],
    initialPageParam: 1,
    queryFn: ({ pageParam }) => getDropdownItems(dropdownKey, debouncedSearch, pageParam),
    getNextPageParam: (lastPage) => (lastPage.page * lastPage.pageSize < lastPage.totalCount ? lastPage.page + 1 : undefined),
    staleTime: 60_000,
    enabled,
  })
}
