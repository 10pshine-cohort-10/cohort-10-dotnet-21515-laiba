import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '../../api/client'
import type { LoginResponse } from '../../types/auth'
import type {
  ChangeEmailRequest,
  ChangePasswordRequest,
  Profile,
  UpdateProfileRequest,
} from '../../types/profile'
import { authKeys } from '../auth/api'

export const profileKeys = {
  me: ['profile', 'me'] as const,
}

async function fetchProfile(): Promise<Profile> {
  const { data } = await apiClient.get<Profile>('/api/profile')
  return data
}

async function updateProfile(request: UpdateProfileRequest): Promise<Profile> {
  const { data } = await apiClient.put<Profile>('/api/profile', request)
  return data
}

async function uploadAvatar(file: File): Promise<Profile> {
  const form = new FormData()
  form.append('file', file)
  // Overrides the client's JSON default; the browser then adds the multipart boundary itself.
  const { data } = await apiClient.put<Profile>('/api/profile/avatar', form, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return data
}

async function removeAvatar(): Promise<Profile> {
  const { data } = await apiClient.delete<Profile>('/api/profile/avatar')
  return data
}

async function changePassword(request: ChangePasswordRequest): Promise<LoginResponse> {
  const { data } = await apiClient.post<LoginResponse>('/api/profile/password', request)
  return data
}

async function requestEmailChange(request: ChangeEmailRequest): Promise<void> {
  await apiClient.post('/api/profile/email', request)
}

export function useProfile() {
  return useQuery({ queryKey: profileKeys.me, queryFn: fetchProfile })
}

/** Caches the saved profile and refreshes the signed-in user, whose name and picture the layout shows. */
function useProfileSaved() {
  const queryClient = useQueryClient()
  return (profile: Profile) => {
    queryClient.setQueryData(profileKeys.me, profile)
    return queryClient.invalidateQueries({ queryKey: authKeys.me })
  }
}

export function useUpdateProfile() {
  const onSaved = useProfileSaved()
  return useMutation({ mutationFn: updateProfile, onSuccess: onSaved })
}

export function useUploadAvatar() {
  const onSaved = useProfileSaved()
  return useMutation({ mutationFn: uploadAvatar, onSuccess: onSaved })
}

export function useRemoveAvatar() {
  const onSaved = useProfileSaved()
  return useMutation({ mutationFn: removeAvatar, onSuccess: onSaved })
}

export function useChangePassword() {
  return useMutation({ mutationFn: changePassword })
}

export function useRequestEmailChange() {
  return useMutation({ mutationFn: requestEmailChange })
}
