package com.dwar.app.feature.resident.viewmodel

import com.dwar.app.core.network.CurrentUser

/** What to show a signed-in user who has no resident profile yet. */
enum class NoProfileGuidance {
    /** A resident account: offer Community registration. */
    Register,

    /** A staff account (manager, security guard, admin…): explain this app is for residents; registering is optional. */
    StaffAccount,

    /** Not staff and not allowed to self-register: ask an administrator for access. */
    NoAccess,
}

/**
 * Staff accounts can view residents in the admin panel (RESIDENTS_VIEW); residents themselves cannot.
 * Registration needs RESIDENTS_CREATE, so the Register button is only offered when the API would accept it.
 */
fun noProfileGuidance(user: CurrentUser?): NoProfileGuidance = when {
    user == null -> NoProfileGuidance.Register
    RESIDENTS_VIEW in user.permissions -> NoProfileGuidance.StaffAccount
    RESIDENTS_CREATE in user.permissions -> NoProfileGuidance.Register
    else -> NoProfileGuidance.NoAccess
}

fun CurrentUser.canSelfRegister(): Boolean = RESIDENTS_CREATE in permissions

private const val RESIDENTS_VIEW = "RESIDENTS_VIEW"
private const val RESIDENTS_CREATE = "RESIDENTS_CREATE"
