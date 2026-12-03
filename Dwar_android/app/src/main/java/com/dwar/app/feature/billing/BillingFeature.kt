package com.dwar.app.feature.billing

import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.BillDetail
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.MyBilling
import com.dwar.app.core.network.resultOf
import com.dwar.app.core.network.userMessage
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import java.math.BigDecimal
import java.math.RoundingMode
import java.time.LocalDate
import java.time.format.DateTimeFormatter
import java.util.Locale
import javax.inject.Inject

/** The resident's maintenance bills. */
interface BillingRepository {
    suspend fun overview(): Result<MyBilling>
    suspend fun bill(id: String): Result<BillDetail>
}

class BillingRepositoryImpl @Inject constructor(private val api: DwarApi, private val executor: ApiCallExecutor) : BillingRepository {
    override suspend fun overview() = resultOf { executor.execute { api.myBilling() } }
    override suspend fun bill(id: String) = resultOf { executor.execute { api.myBill(id) } }
}

data class MaintenanceUiState(val data: MyBilling? = null, val isLoading: Boolean = true, val error: String? = null)

@HiltViewModel
class MaintenanceViewModel @Inject constructor(private val repository: BillingRepository) : ViewModel() {
    private val mutableState = MutableStateFlow(MaintenanceUiState())
    val state: StateFlow<MaintenanceUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            repository.overview()
                .onSuccess { d -> mutableState.update { it.copy(data = d, isLoading = false, error = null) } }
                .onFailure { f -> mutableState.update { it.copy(isLoading = false, error = f.userMessage) } }
        }
    }
}

data class BillUiState(val detail: BillDetail? = null, val isLoading: Boolean = true, val error: String? = null)

@HiltViewModel
class BillViewModel @Inject constructor(savedState: SavedStateHandle, private val repository: BillingRepository) : ViewModel() {
    private val billId: String = checkNotNull(savedState["id"])
    private val mutableState = MutableStateFlow(BillUiState())
    val state: StateFlow<BillUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            repository.bill(billId)
                .onSuccess { d -> mutableState.update { it.copy(detail = d, isLoading = false, error = null) } }
                .onFailure { f -> mutableState.update { it.copy(isLoading = false, error = f.userMessage) } }
        }
    }
}

/** Formatting for amounts and dates (Indian grouping: ₹1,23,456.00). */
object BillingFormat {
    /** ₹1,23,456.50: Indian grouping done by hand, so it is the same on every Android version (and in tests). */
    fun money(amount: Double): String {
        val value = BigDecimal.valueOf(amount).setScale(2, RoundingMode.HALF_UP)
        val digits = value.abs().toPlainString()
        val whole = digits.substringBefore('.')
        val grouped = if (whole.length <= 3) whole else {
            val head = whole.dropLast(3)
            head.reversed().chunked(2).joinToString(",").reversed() + "," + whole.takeLast(3)
        }
        return (if (value.signum() < 0) "-" else "") + "₹" + grouped + "." + digits.substringAfter('.')
    }

    fun date(iso: String?, language: String): String =
        iso?.let { runCatching { LocalDate.parse(it.take(10)).format(DateTimeFormatter.ofPattern("d MMM yyyy", Locale.forLanguageTag("$language-IN"))) }.getOrNull() } ?: "—"

    fun month(iso: String, language: String): String =
        runCatching { LocalDate.parse(iso.take(10)).format(DateTimeFormatter.ofPattern("MMMM yyyy", Locale.forLanguageTag("$language-IN"))) }.getOrDefault(iso)

    fun status(code: String) = when (code) {
        "PAID" -> "Paid"
        "PARTIALLY_PAID" -> "Partly paid"
        "CANCELLED" -> "Cancelled"
        else -> "Unpaid"
    }

    fun method(code: String) = when (code) {
        "UPI" -> "UPI"
        "BANK_TRANSFER" -> "Bank transfer"
        "CHEQUE" -> "Cheque"
        "CARD" -> "Card"
        "OTHER" -> "Other"
        else -> "Cash"
    }
}
