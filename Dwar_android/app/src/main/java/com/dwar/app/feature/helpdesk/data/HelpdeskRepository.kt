package com.dwar.app.feature.helpdesk.data

import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.MyTicketRequest
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.RatingRequest
import com.dwar.app.core.network.ReasonRequest
import com.dwar.app.core.network.Ticket
import com.dwar.app.core.network.TicketCommentRequest
import com.dwar.app.core.network.TicketDetail
import com.dwar.app.core.network.resultOf
import javax.inject.Inject

/** The resident's helpdesk: tickets for the flats they live in. */
interface HelpdeskRepository {
    suspend fun tickets(activeOnly: Boolean, page: Int): Result<PagedResult<Ticket>>
    suspend fun ticket(id: String): Result<TicketDetail>
    suspend fun create(request: MyTicketRequest): Result<TicketDetail>
    suspend fun comment(id: String, body: String, attachmentFileIds: List<String>): Result<TicketDetail>
    suspend fun cancel(id: String): Result<TicketDetail>
    suspend fun confirm(id: String): Result<TicketDetail>
    suspend fun reopen(id: String, reason: String): Result<TicketDetail>
    suspend fun rate(id: String, rating: Int, comment: String?): Result<TicketDetail>

    companion object {
        const val PAGE_SIZE = 20
    }
}

class HelpdeskRepositoryImpl @Inject constructor(
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
) : HelpdeskRepository {
    private suspend fun <T> call(block: suspend () -> com.dwar.app.core.network.ApiResponse<T>): Result<T> = resultOf { executor.execute(block) }

    override suspend fun tickets(activeOnly: Boolean, page: Int) = call { api.myTickets(activeOnly, page, HelpdeskRepository.PAGE_SIZE) }
    override suspend fun ticket(id: String) = call { api.myTicket(id) }
    override suspend fun create(request: MyTicketRequest) = call { api.createTicket(request) }
    override suspend fun comment(id: String, body: String, attachmentFileIds: List<String>) =
        call { api.commentTicket(id, TicketCommentRequest(body, attachmentFileIds)) }
    override suspend fun cancel(id: String) = call { api.cancelTicket(id) }
    override suspend fun confirm(id: String) = call { api.confirmTicket(id) }
    override suspend fun reopen(id: String, reason: String) = call { api.reopenTicket(id, ReasonRequest(reason)) }
    override suspend fun rate(id: String, rating: Int, comment: String?) = call { api.rateTicket(id, RatingRequest(rating, comment)) }
}
