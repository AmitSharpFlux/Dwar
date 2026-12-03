package com.dwar.app.core.network

// Maintenance billing for residents (/api/resident/me/billing). Amounts are rupees; dates are yyyy-MM-dd.

data class Bill(
    val id: String,
    val number: String,
    val unitId: String,
    val unitLabel: String,
    val period: String,
    val billDate: String,
    val dueDate: String,
    val areaSqFt: Double,
    val ratePerSqFt: Double,
    val total: Double,
    val amountPaid: Double,
    val balance: Double,
    val status: String,
    val overdue: Boolean,
    val lateFeeApplied: Boolean,
    val paidOn: String?,
    val pdfUrl: String?,
)

data class BillLine(val kind: String, val description: String, val amount: Double)

data class BillPayment(
    val id: String,
    val receiptNumber: String,
    val amount: Double,
    val paidOn: String,
    val method: String,
    val reference: String?,
    val isVoided: Boolean,
    val voidReason: String?,
    val receiptUrl: String?,
)

data class BillDetail(
    val bill: Bill,
    val lines: List<BillLine>,
    val payments: List<BillPayment>,
    val cancelReason: String?,
    val paymentInstructions: String?,
)

data class MyBilling(val totalDue: Double, val overdueAmount: Double, val bills: List<Bill>, val paymentInstructions: String?)
