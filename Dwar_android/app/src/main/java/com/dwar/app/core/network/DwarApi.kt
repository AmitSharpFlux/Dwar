package com.dwar.app.core.network

import okhttp3.MultipartBody
import okhttp3.RequestBody
import retrofit2.http.Body
import retrofit2.http.Multipart
import retrofit2.http.Part
import retrofit2.http.DELETE
import retrofit2.http.GET
import retrofit2.http.POST
import retrofit2.http.PUT
import retrofit2.http.Path
import retrofit2.http.Query

/** Gateway contracts approved in docs/22_Phase_6_Android_Foundation.md. Only repositories call this. */
interface DwarApi {
    @POST("api/identity/auth/login")
    suspend fun login(@Body request: LoginRequest): ApiResponse<LoginResponse>

    /** Emails a reset link when the address has an account (same answer either way). */
    @POST("api/identity/auth/forgot-password")
    suspend fun forgotPassword(@Body request: ForgotPasswordRequest): ApiResponse<Map<String, Any?>>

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

    // ----- Gate desk (security guards, GATE_ENTRY_MANAGE) -----

    @GET("api/resident/gate/my-communities")
    suspend fun gateCommunities(): ApiResponse<List<GateCommunity>>

    @GET("api/resident/gate/units")
    suspend fun gateUnits(
        @Query("organizationId") organizationId: String,
        @Query("communityId") communityId: String,
        @Query("search") search: String?,
        @Query("page") page: Int,
        @Query("pageSize") pageSize: Int,
    ): ApiResponse<PagedResult<GateUnit>>

    @GET("api/resident/gate/visits/active")
    suspend fun gateActive(@Query("organizationId") organizationId: String, @Query("communityId") communityId: String): ApiResponse<List<GateVisit>>

    @POST("api/resident/gate/visits")
    suspend fun gateWalkIn(@Body request: WalkInRequest): ApiResponse<GateVisit>

    @POST("api/resident/gate/visits/{id}/check-in")
    suspend fun gateCheckIn(@Path("id") id: String, @Body request: CheckInRequest): ApiResponse<GateVisit>

    @POST("api/resident/gate/visits/{id}/check-out")
    suspend fun gateCheckOut(@Path("id") id: String, @Body request: ScopeRequest): ApiResponse<GateVisit>

    @POST("api/resident/gate/visits/{id}/collect")
    suspend fun gateCollect(@Path("id") id: String, @Body request: CodeRequest): ApiResponse<GateVisit>

    @POST("api/resident/gate/verify-code")
    suspend fun gateVerifyCode(@Body request: CodeRequest): ApiResponse<CodeMatch>

    @POST("api/resident/gate/passes/{id}/check-in")
    suspend fun gatePassCheckIn(@Path("id") id: String, @Body request: PassCheckInRequest): ApiResponse<GateVisit>

    @POST("api/resident/gate/daily-help/{id}/attendance")
    suspend fun gateToggleHelp(@Path("id") id: String, @Body request: ScopeRequest): ApiResponse<HelpToggle>

    @GET("api/resident/gate/daily-help/inside")
    suspend fun gateHelpersInside(@Query("organizationId") organizationId: String, @Query("communityId") communityId: String): ApiResponse<List<DailyHelp>>

    @GET("api/resident/gate/vehicles")
    suspend fun gateVehicles(
        @Query("organizationId") organizationId: String,
        @Query("communityId") communityId: String,
        @Query("number") number: String,
    ): ApiResponse<PagedResult<Vehicle>>

    @GET("api/resident/gate/alerts")
    suspend fun gateAlerts(@Query("organizationId") organizationId: String, @Query("communityId") communityId: String): ApiResponse<PagedResult<GateAlert>>

    @POST("api/resident/gate/alerts/{id}/acknowledge")
    suspend fun gateAcknowledgeAlert(@Path("id") id: String, @Body request: ScopeRequest): ApiResponse<GateAlert>

    @POST("api/resident/gate/alerts/{id}/resolve")
    suspend fun gateResolveAlert(@Path("id") id: String, @Body request: ScopeRequest): ApiResponse<GateAlert>

    // ----- Resident gate (/me) -----

    @GET("api/resident/me/gate/units")
    suspend fun myGateUnits(): ApiResponse<List<GateUnit>>

    @GET("api/resident/me/gate/visits")
    suspend fun myVisits(@Query("pendingOnly") pendingOnly: Boolean, @Query("page") page: Int, @Query("pageSize") pageSize: Int): ApiResponse<PagedResult<GateVisit>>

    @POST("api/resident/me/gate/visits/{id}/approve")
    suspend fun approveVisit(@Path("id") id: String): ApiResponse<GateVisit>

    @POST("api/resident/me/gate/visits/{id}/deny")
    suspend fun denyVisit(@Path("id") id: String, @Body request: DecisionRequest): ApiResponse<GateVisit>

    @GET("api/resident/me/gate/passes")
    suspend fun myPasses(@Query("page") page: Int, @Query("pageSize") pageSize: Int): ApiResponse<PagedResult<GatePass>>

    @POST("api/resident/me/gate/passes")
    suspend fun createPass(@Body request: PassRequest): ApiResponse<GatePass>

    @POST("api/resident/me/gate/passes/{id}/cancel")
    suspend fun cancelPass(@Path("id") id: String): ApiResponse<GatePass>

    @GET("api/resident/me/gate/daily-help")
    suspend fun myHelpers(): ApiResponse<List<DailyHelp>>

    @POST("api/resident/me/gate/daily-help")
    suspend fun addHelper(@Body request: MyDailyHelpRequest): ApiResponse<DailyHelp>

    @DELETE("api/resident/me/gate/daily-help/{id}")
    suspend fun removeHelper(@Path("id") id: String, @Query("unitId") unitId: String): ApiResponse<Map<String, Any?>>

    @GET("api/resident/me/gate/daily-help/{id}/attendance")
    suspend fun helperAttendance(@Path("id") id: String, @Query("page") page: Int, @Query("pageSize") pageSize: Int): ApiResponse<PagedResult<Attendance>>

    @GET("api/resident/me/gate/vehicles")
    suspend fun myVehicles(): ApiResponse<List<Vehicle>>

    @POST("api/resident/me/gate/vehicles")
    suspend fun addVehicle(@Body request: VehicleRequest): ApiResponse<Vehicle>

    @DELETE("api/resident/me/gate/vehicles/{id}")
    suspend fun removeVehicle(@Path("id") id: String): ApiResponse<Map<String, Any?>>

    @GET("api/resident/me/gate/alerts")
    suspend fun myAlerts(): ApiResponse<List<GateAlert>>

    @POST("api/resident/me/gate/alerts")
    suspend fun raiseAlert(@Body request: AlertRequest): ApiResponse<GateAlert>

    @GET("api/resident/me/notifications")
    suspend fun notifications(
        @Query("page") page: Int,
        @Query("pageSize") pageSize: Int,
        @Query("language") language: String,
    ): ApiResponse<PagedResult<AppNotification>>

    /** Registers this phone for push notifications in the given app language (en, mr, hi). */
    @PUT("api/resident/me/devices")
    suspend fun registerDevice(@Body request: DeviceRequest): ApiResponse<Map<String, Any?>>

    @POST("api/resident/me/devices/unregister")
    suspend fun unregisterDevice(@Body request: DeviceTokenRequest): ApiResponse<Map<String, Any?>>

    @GET("api/resident/me/notifications/unread-count")
    suspend fun unreadCount(): ApiResponse<UnreadCount>

    @POST("api/resident/me/notifications/{id}/read")
    suspend fun markNotificationRead(@Path("id") id: String): ApiResponse<Map<String, Any?>>

    @POST("api/resident/me/notifications/read-all")
    suspend fun markAllNotificationsRead(): ApiResponse<Map<String, Any?>>

    @GET("api/masterdata/dropdowns/{key}")
    suspend fun dropdown(
        @Path("key") key: String,
        @Query("search") search: String?,
        @Query("page") page: Int,
        @Query("pageSize") pageSize: Int,
    ): ApiResponse<PagedResult<DropdownItem>>

    // ----- Files: upload first, then attach the id -----

    @Multipart
    @POST("api/resident/files")
    suspend fun upload(@Part file: MultipartBody.Part, @Part("purpose") purpose: RequestBody): ApiResponse<UploadedFile>

    @GET("api/resident/me/photo")
    suspend fun myPhoto(): ApiResponse<PhotoUrl>

    @PUT("api/resident/me/photo")
    suspend fun setMyPhoto(@Body request: PhotoRequest): ApiResponse<PhotoUrl>

    @DELETE("api/resident/me/photo")
    suspend fun removeMyPhoto(): ApiResponse<PhotoUrl>

    @GET("api/resident/me/documents")
    suspend fun myDocuments(): ApiResponse<ResidentFiles>

    @POST("api/resident/me/documents")
    suspend fun addMyDocument(@Body request: DocumentRequest): ApiResponse<ResidentFiles>

    @DELETE("api/resident/me/documents/{id}")
    suspend fun removeMyDocument(@Path("id") id: String): ApiResponse<Map<String, Any?>>

    // ----- Helpdesk (resident) -----

    @GET("api/resident/me/helpdesk/tickets")
    suspend fun myTickets(@Query("activeOnly") activeOnly: Boolean, @Query("page") page: Int, @Query("pageSize") pageSize: Int): ApiResponse<PagedResult<Ticket>>

    @GET("api/resident/me/helpdesk/tickets/{id}")
    suspend fun myTicket(@Path("id") id: String): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets")
    suspend fun createTicket(@Body request: MyTicketRequest): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets/{id}/comments")
    suspend fun commentTicket(@Path("id") id: String, @Body request: TicketCommentRequest): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets/{id}/cancel")
    suspend fun cancelTicket(@Path("id") id: String): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets/{id}/confirm")
    suspend fun confirmTicket(@Path("id") id: String): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets/{id}/reopen")
    suspend fun reopenTicket(@Path("id") id: String, @Body request: ReasonRequest): ApiResponse<TicketDetail>

    @POST("api/resident/me/helpdesk/tickets/{id}/rate")
    suspend fun rateTicket(@Path("id") id: String, @Body request: RatingRequest): ApiResponse<TicketDetail>

    // ----- Maintenance billing (resident) -----

    @GET("api/resident/me/billing")
    suspend fun myBilling(): ApiResponse<MyBilling>

    @GET("api/resident/me/billing/bills/{id}")
    suspend fun myBill(@Path("id") id: String): ApiResponse<BillDetail>
}
