import { useMutation, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '../../api/client'
import type { Role, UserSummary } from '../../types/user'
import { userKeys } from '../tasks/queryKeys'

async function changeRole({ userId, role }: { userId: string; role: Role }): Promise<UserSummary> {
  const { data } = await apiClient.put<UserSummary>(`/api/users/${userId}/role`, { role })
  return data
}

/**
 * Admin only: gives a user the Admin or User role. Refreshes every user list afterwards, including the
 * assignee list, because only User accounts can be assigned tasks.
 */
export function useChangeRole() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: changeRole,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: userKeys.all }),
  })
}
