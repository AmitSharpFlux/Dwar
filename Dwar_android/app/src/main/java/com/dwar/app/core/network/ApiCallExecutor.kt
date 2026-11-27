package com.dwar.app.core.network

import com.squareup.moshi.Moshi
import com.squareup.moshi.Types
import kotlinx.coroutines.CancellationException
import retrofit2.HttpException
import java.io.IOException
import javax.inject.Inject
import javax.inject.Singleton

/** Every failure a screen may need to tell apart. The message is always safe to show to the user. */
sealed class ApiFailure(message: String) : Exception(message) {
    class Unauthorized(message: String = "Your session has expired. Please sign in again.") : ApiFailure(message)
    class Forbidden(message: String = "You don't have permission to do this.") : ApiFailure(message)
    class NotFound(message: String = "The requested item was not found.") : ApiFailure(message)
    class Rejected(message: String, val errors: List<String> = emptyList()) : ApiFailure(message)
    class Network : ApiFailure("Can't reach Dwar. Check your connection and try again.")
    class Server(message: String = "Something went wrong on our side. Please try again.") : ApiFailure(message)
}

/**
 * Runs one API call and turns the ApiResponse<T> envelope, HTTP errors and connectivity
 * errors into either the data or a typed [ApiFailure].
 */
@Singleton
class ApiCallExecutor @Inject constructor(moshi: Moshi) {
    private val errorAdapter = moshi.adapter<ApiResponse<Any>>(
        Types.newParameterizedType(ApiResponse::class.java, Any::class.java),
    )

    suspend fun <T> execute(call: suspend () -> ApiResponse<T>): T {
        val response = try {
            call()
        } catch (cancelled: CancellationException) {
            throw cancelled
        } catch (http: HttpException) {
            throw mapHttpFailure(http)
        } catch (io: IOException) {
            throw ApiFailure.Network()
        }
        if (!response.success) throw ApiFailure.Rejected(response.message ?: "The request was rejected.", response.errors.orEmpty())
        return response.data ?: throw ApiFailure.Server("The server returned an empty response.")
    }

    private fun mapHttpFailure(http: HttpException): ApiFailure {
        val envelope = runCatching { http.response()?.errorBody()?.string()?.let(errorAdapter::fromJson) }.getOrNull()
        val message = envelope?.message?.takeIf { it.isNotBlank() }
        return when (http.code()) {
            401 -> ApiFailure.Unauthorized()
            403 -> ApiFailure.Forbidden()
            404 -> if (message != null) ApiFailure.NotFound(message) else ApiFailure.NotFound()
            in 400..499 -> ApiFailure.Rejected(message ?: "The request was rejected.", envelope?.errors.orEmpty())
            else -> ApiFailure.Server()
        }
    }
}

/** Like runCatching, but never swallows coroutine cancellation. */
suspend inline fun <T> resultOf(crossinline block: suspend () -> T): Result<T> =
    try {
        Result.success(block())
    } catch (cancelled: CancellationException) {
        throw cancelled
    } catch (failure: Exception) {
        Result.failure(failure)
    }

/** User-facing message for any failure. */
val Throwable.userMessage: String
    get() = (this as? ApiFailure)?.message ?: "Something went wrong. Please try again."
