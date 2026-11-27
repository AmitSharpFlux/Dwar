import axios, { AxiosError, type AxiosInstance, type AxiosResponse } from 'axios'
import type { ApiResponse } from './api.types'
import { useAuthStore } from '../features/auth/store/authStore'
import { toastBus } from '../components/common/Toast/toastBus'

function createApiClient(baseURL: string | undefined): AxiosInstance {
  if (!baseURL) throw new Error('A required API base URL is not configured.')

  const client = axios.create({ baseURL, headers: { Accept: 'application/json' } })

  client.interceptors.request.use((config) => {
    const token = useAuthStore.getState().token
    if (token) config.headers.Authorization = 'Bearer ' + token
    return config
  })

  client.interceptors.response.use(
    (response: AxiosResponse<ApiResponse<unknown>>) => {
      const envelope = response.data
      if (envelope && typeof envelope === 'object' && 'success' in envelope) {
        if (!envelope.success) {
          logApiError({
            method: response.config.method,
            url: response.config.url,
            status: response.status,
            statusText: response.statusText,
            response: envelope,
          })
          return Promise.reject(new Error(envelopeMessage(envelope, 'Request failed.')))
        }
        return envelope.data as unknown as AxiosResponse
      }
      return response.data as unknown as AxiosResponse
    },
    (error: AxiosError<ApiResponse<unknown>>) => {
      logApiError({
        method: error.config?.method,
        url: error.config?.url,
        status: error.response?.status,
        statusText: error.response?.statusText,
        response: error.response?.data,
        message: error.message,
        code: error.code,
      })

      const isSessionValidation = error.config?.url === '/api/identity/users/me'
      if (error.response?.status === 401 && isSessionValidation) {
        useAuthStore.getState().logout()
        toastBus.error('Your session has expired. Please sign in again.')
      }
      const message = errorResponseMessage(error)
      return Promise.reject(new Error(message))
    },
  )

  return client
}

interface ApiErrorDetails {
  method?: string
  url?: string
  status?: number
  statusText?: string
  response?: unknown
  message?: string
  code?: string
}

function logApiError(details: ApiErrorDetails) {
  const method = details.method?.toUpperCase() ?? 'UNKNOWN'
  const url = details.url ?? 'unknown URL'
  console.error('[API ERROR] ' + method + ' ' + url, {
    status: details.status ?? 'NETWORK_ERROR',
    statusText: details.statusText,
    code: details.code,
    message: details.message,
    response: details.response,
  })
}

/** Friendly text for responses that carry no API envelope (bare 404/403, ASP.NET ProblemDetails, network failures). */
function errorResponseMessage(error: AxiosError<ApiResponse<unknown>>) {
  const data = error.response?.data as unknown
  if (data && typeof data === 'object') {
    if ('success' in data) return envelopeMessage(data as ApiResponse<unknown>, statusMessage(error))
    // ASP.NET ProblemDetails: { title, errors: { field: [messages] } }
    const problem = data as { title?: string; errors?: Record<string, string[]> }
    const details = problem.errors ? Object.values(problem.errors).flat() : []
    if (details.length || problem.title) return [...new Set(details.length ? details : [problem.title!])].join(' ')
  }
  return statusMessage(error)
}

function statusMessage(error: AxiosError) {
  switch (error.response?.status) {
    case undefined:
      return 'Cannot reach the server. Check your connection and that the API is running.'
    case 400:
      return 'The request is invalid. Check the highlighted fields and try again.'
    case 401:
      return 'Your session has expired. Please sign in again.'
    case 403:
      return 'You do not have permission to do this.'
    case 404:
      return 'The item was not found, or it is outside your organization/community access.'
    case 409:
      return 'This conflicts with existing data (for example a duplicate code).'
    default:
      return (error.response?.status ?? 0) >= 500 ? 'The server hit an unexpected error. Please try again later.' : error.message
  }
}

function envelopeMessage(envelope: ApiResponse<unknown>, fallback: string) {
  const messages = [envelope.message, ...(envelope.errors ?? [])].filter((message): message is string => Boolean(message?.trim()))
  return [...new Set(messages)].join(' ') || fallback
}

export function getApiErrorMessage(error: unknown, fallback = 'The request could not be completed.') {
  return error instanceof Error && error.message.trim() ? error.message : fallback
}

const apiClient = createApiClient(import.meta.env.VITE_API_BASE_URL)

export const identityApiClient = apiClient
export const masterDataApiClient = apiClient
export const organizationApiClient = apiClient
export const residentApiClient = apiClient
