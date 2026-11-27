import { t } from '../../../i18n'
import { pageItems } from './pageItems'

interface PaginationProps {
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
}

const navButton =
  'inline-flex h-9 items-center gap-1 rounded-lg border border-slate-300 bg-white px-3 text-sm font-medium text-slate-700 shadow-sm transition-colors ' +
  'hover:bg-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 disabled:pointer-events-none disabled:opacity-40'

const Chevron = ({ left }: { left?: boolean }) => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" className="h-4 w-4" aria-hidden="true">
    <path d={left ? 'm15 18-6-6 6-6' : 'm9 18 6-6-6-6'} />
  </svg>
)

export function Pagination({ page, pageSize, totalCount, onPageChange }: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  const from = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, totalCount)
  return (
    <nav
      aria-label={t('Pagination')}
      className="flex flex-col gap-3 border-t border-slate-200 bg-white px-4 py-3 sm:flex-row sm:items-center sm:justify-between"
    >
      <p className="text-sm text-slate-600">{t('Showing {{from}}–{{to}} of {{total}}', { from, to, total: totalCount })}</p>
      <div className="flex items-center gap-1">
        <button type="button" className={navButton} disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
          <Chevron left />
          <span>{t('Previous')}</span>
        </button>
        <div className="hidden items-center gap-1 sm:flex">
          {pageItems(page, totalPages).map((item, index) =>
            item === 'gap' ? (
              <span key={`gap-${index}`} className="px-1.5 text-sm text-slate-400" aria-hidden="true">
                …
              </span>
            ) : (
              <button
                key={item}
                type="button"
                aria-label={t('Page {{page}}', { page: item })}
                aria-current={item === page ? 'page' : undefined}
                onClick={() => item !== page && onPageChange(item)}
                className={`inline-flex h-9 min-w-9 items-center justify-center rounded-lg px-2 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 ${
                  item === page ? 'bg-indigo-600 text-white shadow-sm' : 'text-slate-700 hover:bg-slate-100'
                }`}
              >
                {item}
              </button>
            ),
          )}
        </div>
        <span className="px-2 text-sm text-slate-600 sm:hidden">
          {page} / {totalPages}
        </span>
        <button type="button" className={navButton} disabled={page >= totalPages} onClick={() => onPageChange(page + 1)}>
          <span>{t('Next')}</span>
          <Chevron />
        </button>
      </div>
    </nav>
  )
}
