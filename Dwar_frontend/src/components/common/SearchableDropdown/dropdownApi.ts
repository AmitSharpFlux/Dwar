import type { PagedResult } from '../../../api/api.types'
import { identityApiClient, masterDataApiClient, organizationApiClient, residentApiClient } from '../../../api/apiClient'
import { identityEndpoints, masterDataEndpoints, organizationEndpoints } from '../../../api/endpoints'
import type { DropdownItem } from './SearchableDropdown.types'
const identityDropdownKeys = new Set(['roles', 'permissions', 'users'])
/**
 * Keys: 'roles' | 'permissions' | 'users' (identity), 'organizations', 'communities:<orgId>' (all communities of the org),
 * 'my-communities:<orgId>' (only communities the user is a member of), 'buildings:<org>:<community>', 'units:<org>:<community>',
 * anything else is a master-data lookup key.
 */
function resolveSource(rawKey: string) {
  const memberOnly = rawKey.startsWith('my-communities:') || undefined
  const key = memberOnly ? rawKey.replace('my-communities:', 'communities:') : rawKey
  const isIdentityDropdown = identityDropdownKeys.has(key)
  const isCommunityDropdown = key.startsWith('communities:')
  const isResidentDropdown = key.startsWith('buildings:') || key.startsWith('units:')
  const isOrganizationDropdown = key === 'organizations' || isCommunityDropdown
  const client = isIdentityDropdown
    ? identityApiClient
    : isOrganizationDropdown
      ? organizationApiClient
      : isResidentDropdown
        ? residentApiClient
        : masterDataApiClient
  const residentParts = isResidentDropdown ? key.split(':') : []
  const path = isIdentityDropdown
    ? identityEndpoints.dropdown(key)
    : isCommunityDropdown
      ? '/api/organization/dropdowns/communities'
      : isOrganizationDropdown
        ? organizationEndpoints.organizationDropdown
        : isResidentDropdown
          ? '/api/resident/dropdowns/' + residentParts[0]
          : masterDataEndpoints.dropdown(key)
  const organizationId = isCommunityDropdown ? key.substring('communities:'.length) : isResidentDropdown ? residentParts[1] : undefined
  const communityId = isResidentDropdown ? residentParts[2] : undefined
  return { client, path, organizationId, communityId, memberOnly }
}

export function getDropdownItems(key: string, search: string, page: number) {
  const { client, path, organizationId, communityId, memberOnly } = resolveSource(key)
  return client.get<never, PagedResult<DropdownItem>>(path, {
    params: { search, page, pageSize: 20, organizationId, communityId, memberOnly },
  })
}

/** Fetches specific options by id (active or inactive) so an already-selected value can show its label. */
export function getDropdownItemsByIds(key: string, ids: string[]) {
  const { client, path, organizationId, communityId, memberOnly } = resolveSource(key)
  return client.get<never, PagedResult<DropdownItem>>(path, { params: { ids: ids.join(','), organizationId, communityId, memberOnly } })
}
