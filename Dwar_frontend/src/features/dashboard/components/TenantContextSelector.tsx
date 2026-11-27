import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { useTenantContextStore } from '../store/tenantContextStore'
import { toastBus } from '../../../components/common/Toast/toastBus'
import { t } from '../../../i18n'
export function TenantContextSelector() {
  const organizationId = useTenantContextStore((s) => s.organizationId)
  const communityId = useTenantContextStore((s) => s.communityId)
  const setOrganization = useTenantContextStore((s) => s.setOrganization)
  const setCommunity = useTenantContextStore((s) => s.setCommunity)
  return (
    <div className="grid min-w-0 grid-cols-1 gap-2 sm:grid-cols-2" aria-label={t('Tenant context')}>
      <div className="min-w-44">
        <SearchableDropdown
          dropdownKey="organizations"
          value={organizationId}
          onChange={(v, item) => {
            setOrganization(typeof v === 'string' ? v : null)
            if (item)
              toastBus.info(
                t('Organization switched to {{label}}. Select a community to manage its buildings, units and residents.', {
                  label: item.label,
                }),
              )
          }}
          placeholder={t('Select organization')}
        />
      </div>
      <div className="min-w-44">
        <SearchableDropdown
          dropdownKey={organizationId ? `my-communities:${organizationId}` : 'communities:disabled'}
          value={communityId}
          onChange={(v, item) => {
            setCommunity(typeof v === 'string' ? v : null)
            if (item) toastBus.info(t('Community switched to {{label}}.', { label: item.label }))
          }}
          disabled={!organizationId}
          placeholder={t('All communities')}
        />
      </div>
    </div>
  )
}
