import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useToast } from '../Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'

/** Mutation that reactivates a record, shows a toast and refreshes the list queries starting with `queryKey`. */
export function useReactivate(mutationFn: (id: string) => Promise<unknown>, queryKey: string, label: string) {
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  return useMutation({
    mutationFn,
    onSuccess: async () => {
      showSuccess(`${label} reactivated successfully.`)
      await queryClient.invalidateQueries({ queryKey: [queryKey] })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
}
