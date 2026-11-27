import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import './index.css'
import App from './App.tsx'
import { toastBus } from './components/common/Toast/toastBus'
import { getApiErrorMessage } from './api/apiClient'
import { t } from './i18n'

/**
 * Global popup safety net:
 *  - every failed data load shows an error popup (queries can opt out with `meta: { silent: true }`,
 *    e.g. dropdown option lookups that show their own inline state);
 *  - every action (mutation) without its own onError/onSuccess handler still gets an error/success popup.
 * Pages normally show their own, more specific messages; identical popups are de-duplicated by ToastProvider.
 */
const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } },
  queryCache: new QueryCache({
    onError: (error, query) => {
      if (query.meta?.silent) return
      toastBus.error(t('Could not load data. {{getApiErrorMessage}}', { getApiErrorMessage: getApiErrorMessage(error) }))
    },
  }),
  mutationCache: new MutationCache({
    onError: (error, _variables, _context, mutation) => {
      if (!mutation.options.onError) toastBus.error(getApiErrorMessage(error))
    },
    onSuccess: (_data, _variables, _context, mutation) => {
      if (!mutation.options.onSuccess) toastBus.success((mutation.meta?.successMessage as string | undefined) ?? 'Saved successfully.')
    },
  }),
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
)
