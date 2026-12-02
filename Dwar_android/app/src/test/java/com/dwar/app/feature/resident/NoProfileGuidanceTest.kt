package com.dwar.app.feature.resident

import com.dwar.app.core.network.CurrentUser
import com.dwar.app.feature.resident.viewmodel.NoProfileGuidance
import com.dwar.app.feature.resident.viewmodel.canSelfRegister
import com.dwar.app.feature.resident.viewmodel.noProfileGuidance
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/** Permissions copied from the demo accounts (Resident, Community Manager, Security Guard). */
class NoProfileGuidanceTest {
    private val resident = CurrentUser("r", "priya@demo.test", listOf("Resident"), listOf("RESIDENTS_RESUBMIT", "RESIDENTS_CREATE", "LOOKUP_VALUES_VIEW", "ORGANIZATIONS_VIEW"))
    private val manager = CurrentUser(
        "m", "manager@demo.test", listOf("Community Manager"),
        listOf("RESIDENTS_VIEW", "RESIDENTS_CREATE", "RESIDENTS_APPROVE", "BUILDINGS_VIEW", "UNITS_VIEW", "LOOKUP_VALUES_VIEW", "ORGANIZATIONS_VIEW"),
    )
    private val guard = CurrentUser(
        "g", "guard@demo.test", listOf("Security Guard"),
        listOf("LOOKUP_VALUES_VIEW", "BUILDINGS_VIEW", "UNITS_VIEW", "COMMUNITIES_VIEW", "RESIDENTS_VIEW", "ORGANIZATIONS_VIEW"),
    )
    private val noRole = CurrentUser("n", "new@demo.test", emptyList(), emptyList())

    @Test
    fun `a resident without a profile is offered registration`() {
        assertEquals(NoProfileGuidance.Register, noProfileGuidance(resident))
        assertTrue(resident.canSelfRegister())
    }

    @Test
    fun `a community manager is told this is a staff account but may still register`() {
        assertEquals(NoProfileGuidance.StaffAccount, noProfileGuidance(manager))
        assertTrue(manager.canSelfRegister())
    }

    @Test
    fun `a security guard is told this is a staff account and cannot register`() {
        assertEquals(NoProfileGuidance.StaffAccount, noProfileGuidance(guard))
        assertFalse(guard.canSelfRegister())
    }

    @Test
    fun `an account with no resident permissions is told to ask an administrator`() {
        assertEquals(NoProfileGuidance.NoAccess, noProfileGuidance(noRole))
    }
}
