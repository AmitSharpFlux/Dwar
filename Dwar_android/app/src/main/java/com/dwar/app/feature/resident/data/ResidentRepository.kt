package com.dwar.app.feature.resident.data

import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.MobileCommunity
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.ResidentOverview
import com.dwar.app.core.network.ResidentProfile
import com.dwar.app.core.network.ResidentRegistrationRequest
import com.dwar.app.core.network.resultOf
import javax.inject.Inject

/** Resident self-service. Residents cannot assign units to themselves; the API has no such endpoint. */
interface ResidentRepository {
    suspend fun overview(): Result<ResidentOverview>
    suspend fun availableCommunities(search: String?, page: Int): Result<PagedResult<MobileCommunity>>
    suspend fun register(request: ResidentRegistrationRequest): Result<ResidentProfile>
    suspend fun resubmit(scopeId: String): Result<Unit>

    companion object {
        const val PAGE_SIZE = 20
    }
}

class ResidentRepositoryImpl @Inject constructor(
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
) : ResidentRepository {
    override suspend fun overview() = resultOf { executor.execute { api.residentOverview() } }

    override suspend fun availableCommunities(search: String?, page: Int) = resultOf {
        executor.execute {
            api.availableCommunities(search?.trim()?.takeIf { it.isNotEmpty() }, page, ResidentRepository.PAGE_SIZE)
        }
    }

    override suspend fun register(request: ResidentRegistrationRequest) = resultOf {
        executor.execute { api.registerInCommunity(request) }
    }

    override suspend fun resubmit(scopeId: String) = resultOf {
        executor.execute { api.resubmitCommunityScope(scopeId) }
        Unit
    }
}
