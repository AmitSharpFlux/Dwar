package com.dwar.app.core.i18n

import com.squareup.moshi.Moshi
import com.squareup.moshi.Types
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.io.File

class AppTextTest {
    private val stringMap = Types.newParameterizedType(Map::class.java, String::class.java, String::class.java)
    private val adapter = Moshi.Builder().build().adapter<Map<String, String>>(stringMap)

    private fun bundled(lang: AppLanguage): Map<String, String> =
        requireNotNull(adapter.fromJson(File("src/main/assets/i18n/${lang.code}.json").readText()))

    @After
    fun reset() = AppText.useDictionaries(emptyMap(), AppLanguage.English)

    @Test
    fun `english shows the key text and fills placeholders`() {
        AppText.useDictionaries(emptyMap(), AppLanguage.English)
        assertEquals("Unit A-101", tr("Unit {{number}}", "number" to "A-101"))
        assertEquals("Anything not in a dictionary", tr("Anything not in a dictionary"))
    }

    @Test
    fun `marathi and hindi use the bundled dictionaries`() {
        AppText.useDictionaries(mapOf(AppLanguage.Marathi to bundled(AppLanguage.Marathi), AppLanguage.Hindi to bundled(AppLanguage.Hindi)), AppLanguage.Marathi)
        assertEquals("माझे घर", tr("My home"))
        assertEquals("युनिट A-101", tr("Unit {{number}}", "number" to "A-101"))
        AppText.useDictionaries(mapOf(AppLanguage.Marathi to bundled(AppLanguage.Marathi), AppLanguage.Hindi to bundled(AppLanguage.Hindi)), AppLanguage.Hindi)
        assertEquals("मेरा घर", tr("My home"))
        assertEquals("मंज़िल 3", tr("Floor {{floor}}", "floor" to 3))
    }

    @Test
    fun `untranslated server messages fall back to english`() {
        AppText.useDictionaries(mapOf(AppLanguage.Hindi to bundled(AppLanguage.Hindi)), AppLanguage.Hindi)
        assertEquals("Some brand new server message.", tr("Some brand new server message."))
    }

    @Test
    fun `every bundled translation keeps its placeholders`() {
        val placeholder = Regex("\\{\\{\\w+\\}\\}")
        for (lang in listOf(AppLanguage.Marathi, AppLanguage.Hindi)) {
            for ((key, value) in bundled(lang)) {
                val expected = placeholder.findAll(key).map { it.value }.toSet()
                val actual = placeholder.findAll(value).map { it.value }.toSet()
                assertTrue("${lang.code}: \"$key\" -> \"$value\"", expected == actual)
            }
        }
    }

    @Test
    fun `language codes round trip and unknown codes fall back to english`() {
        AppLanguage.entries.forEach { assertEquals(it, AppLanguage.fromCode(it.code)) }
        assertEquals(AppLanguage.English, AppLanguage.fromCode("fr"))
        assertEquals(AppLanguage.English, AppLanguage.fromCode(null))
    }
}
