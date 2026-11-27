package com.dwar.app.core.network

import com.dwar.app.TestNetwork
import com.dwar.app.core.session.Session
import com.dwar.app.failBody
import com.dwar.app.okBody
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.async
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.test.runTest
import okhttp3.mockwebserver.MockResponse
import okhttp3.mockwebserver.SocketPolicy
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test

class NetworkLayerTest {
    private val network = TestNetwork()

    @After fun tearDown() = network.shutdown()

    private suspend inline fun <reified F : ApiFailure> expectFailure(noinline call: suspend () -> ApiResponse<*>): F {
        try {
            @Suppress("UNCHECKED_CAST")
            network.executor.execute { call() as ApiResponse<Any?> }
        } catch (failure: ApiFailure) {
            assertTrue("Expected ${F::class.simpleName} but was ${failure::class.simpleName}", failure is F)
            return failure as F
        }
        fail("Expected ${F::class.simpleName}")
        throw IllegalStateException()
    }

    @Test fun `attaches bearer token from a valid session`() = runTest {
        network.store.session = Session("abc", "2026-11-24T11:00:00+00:00")
        network.enqueue(200, okBody("""{"items":[],"totalCount":0,"page":1,"pageSize":20}"""))
        network.executor.execute { network.api.dropdown("resident-type", null, 1, 20) }
        val request = network.server.takeRequest()
        assertEquals("Bearer abc", request.getHeader("Authorization"))
        assertEquals("/api/masterdata/dropdowns/resident-type?page=1&pageSize=20", request.path)
    }

    @Test fun `expired session is cleared and not sent`() = runTest {
        network.store.session = Session("old", "2026-11-24T09:59:59.1234567+00:00")
        val expired = async(start = CoroutineStart.UNDISPATCHED) { network.sessionManager.expired.first() }
        network.enqueue(401, failBody("Authentication is required."))
        expectFailure<ApiFailure.Unauthorized> { network.api.currentUser() }
        assertNull(network.server.takeRequest().getHeader("Authorization"))
        assertNull(network.store.session)
        expired.await()
    }

    @Test fun `401 on an authenticated call ends the session`() = runTest {
        network.store.session = Session("revoked", "2026-11-24T11:00:00Z")
        val expired = async(start = CoroutineStart.UNDISPATCHED) { network.sessionManager.expired.first() }
        network.enqueue(401, failBody("Authentication is required."))
        expectFailure<ApiFailure.Unauthorized> { network.api.residentOverview() }
        assertNull(network.store.session)
        expired.await()
    }

    @Test fun `403 maps to Forbidden`() = runTest {
        network.enqueue(403, failBody("Access is forbidden."))
        expectFailure<ApiFailure.Forbidden> { network.api.residentOverview() }
    }

    @Test fun `404 keeps the server message`() = runTest {
        network.enqueue(404, failBody("No resident profile exists."))
        val failure = expectFailure<ApiFailure.NotFound> { network.api.residentOverview() }
        assertEquals("No resident profile exists.", failure.message)
    }

    @Test fun `400 validation surfaces message and errors`() = runTest {
        network.enqueue(400, """{"success":false,"data":null,"message":"Validation failed.","errors":["Phone is invalid."]}""")
        val failure = expectFailure<ApiFailure.Rejected> {
            network.api.registerInCommunity(ResidentRegistrationRequest("o", "c", "A", "B", null, "1", "t"))
        }
        assertEquals("Validation failed.", failure.message)
        assertEquals(listOf("Phone is invalid."), failure.errors)
    }

    @Test fun `500 maps to a generic Server failure`() = runTest {
        network.enqueue(500, "oops")
        expectFailure<ApiFailure.Server> { network.api.residentOverview() }
    }

    @Test fun `offline maps to Network failure`() = runTest {
        network.server.enqueue(MockResponse().setSocketPolicy(SocketPolicy.DISCONNECT_AT_START))
        expectFailure<ApiFailure.Network> { network.api.residentOverview() }
    }

    @Test fun `success false envelope maps to Rejected`() = runTest {
        network.enqueue(200, failBody("Registration is invalid."))
        val failure = expectFailure<ApiFailure.Rejected> { network.api.residentOverview() }
        assertEquals("Registration is invalid.", failure.message)
    }

    @Test fun `parses resident overview contract`() = runTest {
        network.enqueue(
            200,
            okBody(
                """{"profile":{"id":"r1","userId":"u1","firstName":"Asha","lastName":"Rao","email":null,"phone":null,"residentTypeId":"t1","scopeId":"s1","organizationId":"o1","communityId":"c1","approvalStatus":"APPROVED","isActive":true},
                "permissions":["RESIDENTS_RESUBMIT"],
                "communityScopes":[{"scopeId":"s1","organizationId":"o1","organizationName":"Org","communityId":"c1","communityName":"Green Park","approvalStatusId":"x","approvalStatusCode":"REJECTED","rejectionReason":"Missing proof","submittedAt":"2026-11-20T10:00:00+00:00","approvedAt":null,"allowedActions":["RESUBMIT"]}],
                "unitAssignments":[{"assignmentId":"a1","communityId":"c1","communityName":"Green Park","buildingId":null,"buildingName":null,"unitId":"un1","unitNumber":"101","floorNumber":"1","relationshipTypeId":"rt","isPrimaryContact":true,"startDate":"2026-11-21","endDate":null}]}""",
            ),
        )
        val overview = network.executor.execute { network.api.residentOverview() }
        assertEquals("Asha", overview.profile.firstName)
        assertEquals(listOf("RESUBMIT"), overview.communityScopes.single().allowedActions)
        assertEquals("101", overview.unitAssignments.single().unitNumber)
        assertNull(overview.unitAssignments.single().buildingName)
    }
}
