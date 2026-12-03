import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { ProtectedRoute } from './ProtectedRoute'
import { PermissionRoute } from './PermissionRoute'
import { permissions } from '../features/auth/permissions'
import { AdminLayout } from '../components/common/AdminLayout/AdminLayout'
import { t } from '../i18n'
const LoginPage = lazy(() => import('../features/auth/pages/LoginPage'))
const ForgotPasswordPage = lazy(() => import('../features/auth/pages/ForgotPasswordPage'))
const ResetPasswordPage = lazy(() => import('../features/auth/pages/ResetPasswordPage'))
const DashboardPage = lazy(() => import('../features/dashboard/pages/DashboardPage'))
const UserListPage = lazy(() => import('../features/users/pages/UserListPage'))
const UserFormPage = lazy(() => import('../features/users/pages/UserFormPage'))
const RoleListPage = lazy(() => import('../features/roles/pages/RoleListPage'))
const RoleFormPage = lazy(() => import('../features/roles/pages/RoleFormPage'))
const PermissionListPage = lazy(() => import('../features/permissions/pages/PermissionListPage'))
const DepartmentListPage = lazy(() => import('../features/departments/pages/DepartmentListPage'))
const DepartmentFormPage = lazy(() => import('../features/departments/pages/DepartmentFormPage'))
const LookupTypeListPage = lazy(() => import('../features/lookup-management/pages/LookupTypeListPage'))
const LookupTypeFormPage = lazy(() => import('../features/lookup-management/pages/LookupTypeFormPage'))
const LookupValueListPage = lazy(() => import('../features/lookup-management/pages/LookupValueListPage'))
const LookupValueFormPage = lazy(() => import('../features/lookup-management/pages/LookupValueFormPage'))
const ForbiddenPage = lazy(() => import('../features/auth/pages/ForbiddenPage'))
const OrganizationListPage = lazy(() => import('../features/organizations/pages/OrganizationListPage'))
const OrganizationFormPage = lazy(() => import('../features/organizations/pages/OrganizationFormPage'))
const CommunityListPage = lazy(() => import('../features/communities/pages/CommunityListPage'))
const CommunityFormPage = lazy(() => import('../features/communities/pages/CommunityFormPage'))
const MembershipPage = lazy(() => import('../features/memberships/pages/MembershipPage'))
const BuildingListPage = lazy(() => import('../features/buildings/pages/BuildingListPage'))
const BuildingFormPage = lazy(() => import('../features/buildings/pages/BuildingFormPage'))
const UnitListPage = lazy(() => import('../features/units/pages/UnitListPage'))
const UnitFormPage = lazy(() => import('../features/units/pages/UnitFormPage'))
const ResidentListPage = lazy(() => import('../features/residents/pages/ResidentListPage'))
const ResidentFormPage = lazy(() => import('../features/residents/pages/ResidentFormPage'))
const ResidentReportsPage = lazy(() => import('../features/resident-reports/pages/ResidentReportsPage'))
const ActivityLogPage = lazy(() => import('../features/activity-log/pages/ActivityLogPage'))
const UserCreatePage = lazy(() => import('../features/users/pages/UserCreatePage'))
const ProfilePage = lazy(() => import('../features/profile/pages/ProfilePage'))
const GateDeskPage = lazy(() => import('../features/gate/pages/GateDeskPage'))
const GateRecordsPage = lazy(() => import('../features/gate/pages/GateRecordsPage'))
const BillingPage = lazy(() => import('../features/billing/pages/BillingPage'))
const BillPage = lazy(() => import('../features/billing/pages/BillPage'))
const HelpdeskListPage = lazy(() => import('../features/helpdesk/pages/HelpdeskListPage'))
const HelpdeskTicketPage = lazy(() => import('../features/helpdesk/pages/HelpdeskTicketPage'))
const HelpdeskNewTicketPage = lazy(() => import('../features/helpdesk/pages/HelpdeskNewTicketPage'))
export function AppRoutes() {
  return (
    <Suspense fallback={<div className="min-h-screen bg-slate-50 p-8 text-sm text-slate-500">{t('Loading…')}</div>}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/reset-password" element={<ResetPasswordPage />} />
        <Route element={<ProtectedRoute />}>
          <Route element={<AdminLayout />}>
            <Route element={<PermissionRoute permissions={[permissions.organizationsView]} />}>
              <Route index element={<DashboardPage />} />
            </Route>
            <Route path="/users" element={<UserListPage />} />
            <Route element={<PermissionRoute permissions={[permissions.usersCreate]} />}>
              <Route path="/users/new" element={<UserCreatePage />} />
            </Route>
            <Route path="/users/:id" element={<UserFormPage />} />
            <Route path="/roles" element={<RoleListPage />} />
            <Route path="/roles/new" element={<RoleFormPage />} />
            <Route path="/roles/:id" element={<RoleFormPage />} />
            <Route path="/permissions" element={<PermissionListPage />} />
            <Route element={<PermissionRoute permissions={[permissions.organizationsView]} />}>
              <Route path="/organizations" element={<OrganizationListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.organizationsView, permissions.organizationsUpdate]} />}>
              <Route path="/memberships" element={<MembershipPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.organizationsCreate]} />}>
              <Route path="/organizations/new" element={<OrganizationFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.organizationsView, permissions.organizationsUpdate]} />}>
              <Route path="/organizations/:id" element={<OrganizationFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.buildingsView]} />}>
              <Route path="/buildings" element={<BuildingListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.buildingsCreate]} />}>
              <Route path="/buildings/new" element={<BuildingFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.buildingsView, permissions.buildingsUpdate]} />}>
              <Route path="/buildings/:id" element={<BuildingFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.unitsView]} />}>
              <Route path="/units" element={<UnitListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.unitsCreate]} />}>
              <Route path="/units/new" element={<UnitFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.unitsView, permissions.unitsUpdate]} />}>
              <Route path="/units/:id" element={<UnitFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.residentsView]} />}>
              <Route path="/residents" element={<ResidentListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.residentsCreate]} />}>
              <Route path="/residents/new" element={<ResidentFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.residentsView]} />}>
              <Route path="/residents/:id" element={<ResidentFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.residentReportsView]} />}>
              <Route path="/resident-reports" element={<ResidentReportsPage />} />
              <Route path="/activity-log" element={<ActivityLogPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.gateEntryManage]} />}>
              <Route path="/gate" element={<GateDeskPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.gateLogsView]} />}>
              <Route path="/gate-records" element={<GateRecordsPage />} />
            </Route>
            <Route
              element={
                <PermissionRoute any permissions={[permissions.helpdeskView, permissions.helpdeskManage, permissions.helpdeskWork]} />
              }
            >
              <Route path="/helpdesk" element={<HelpdeskListPage />} />
              <Route path="/helpdesk/:id" element={<HelpdeskTicketPage />} />
            </Route>
            <Route element={<PermissionRoute any permissions={[permissions.billingView, permissions.billingManage]} />}>
              <Route path="/billing" element={<BillingPage />} />
              <Route path="/billing/bills/:id" element={<BillPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.helpdeskManage]} />}>
              <Route path="/helpdesk/new" element={<HelpdeskNewTicketPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.communitiesView]} />}>
              <Route path="/communities" element={<CommunityListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.communitiesCreate, permissions.organizationsView]} />}>
              <Route path="/communities/new" element={<CommunityFormPage />} />
            </Route>
            <Route
              element={
                <PermissionRoute
                  permissions={[permissions.communitiesView, permissions.communitiesUpdate, permissions.organizationsView]}
                />
              }
            >
              <Route path="/communities/:id" element={<CommunityFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.departmentsView]} />}>
              <Route path="/departments" element={<DepartmentListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.departmentsCreate]} />}>
              <Route path="/departments/new" element={<DepartmentFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.departmentsView, permissions.departmentsUpdate]} />}>
              <Route path="/departments/:id" element={<DepartmentFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.lookupTypesView]} />}>
              <Route path="/lookup-types" element={<LookupTypeListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.lookupTypesCreate]} />}>
              <Route path="/lookup-types/new" element={<LookupTypeFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.lookupTypesView, permissions.lookupTypesUpdate]} />}>
              <Route path="/lookup-types/:id" element={<LookupTypeFormPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.lookupTypesView, permissions.lookupValuesView]} />}>
              <Route path="/lookup-types/:lookupTypeId/values" element={<LookupValueListPage />} />
            </Route>
            <Route element={<PermissionRoute permissions={[permissions.lookupTypesView, permissions.lookupValuesCreate]} />}>
              <Route path="/lookup-types/:lookupTypeId/values/new" element={<LookupValueFormPage />} />
            </Route>
            <Route
              element={
                <PermissionRoute
                  permissions={[permissions.lookupTypesView, permissions.lookupValuesView, permissions.lookupValuesUpdate]}
                />
              }
            >
              <Route path="/lookup-types/:lookupTypeId/values/:valueId" element={<LookupValueFormPage />} />
            </Route>
            <Route path="/profile" element={<ProfilePage />} />
            <Route path="/forbidden" element={<ForbiddenPage />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  )
}
