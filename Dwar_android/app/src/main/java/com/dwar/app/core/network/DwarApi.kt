package com.dwar.app.core.network

import retrofit2.http.Body
import retrofit2.http.GET
import retrofit2.http.POST
import retrofit2.http.Path
import retrofit2.http.Query

/** Gateway contracts approved in docs/22_Phase_6_Android_Foundation.md. Only repositories call this. */
interface DwarApi {
    @POST("api/identity/auth/login")
    suspend fun login(@Body request: LoginRequest): ApiResponse<LoginResponse>

    @GET("api/identity/users/me")
    suspend fun currentUser(): ApiResponse<CurrentUser>

    @GET("api/resident/me/overview")
    suspend fun residentOverview(): ApiResponse<ResidentOverview>

    @GET("api/resident/me/available-communities")
    suspend fun availableCommunities(
        @Query("search") search: String?,
        @Query("page") page: Int,
        @Query("pageSize") pageSize: Int,
    ): ApiResponse<PagedResult<MobileCommunity>>

    @POST("api/resident/me/community-registrations")
    suspend fun registerInCommunity(@Body request: ResidentRegistrationRequest): ApiResponse<ResidentProfile>

    @POST("api/resident/me/community-scopes/{scopeId}/resubmit")
    suspend fun resubmitCommunityScope(@Path("scopeId") scopeId: String): ApiResponse<Map<String, Any?>>

    @GET("api/masterdata/dropdowns/{key}")
    suspend fun dropdown(
        @Path("key") key: String,
        @Query("search") search: String?,
        @Query("page") page: Int,
        @Query("pageSize") pageSize: Int,
    ): ApiResponse<PagedResult<DropdownItem>>
}
