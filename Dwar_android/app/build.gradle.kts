plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
    id("org.jetbrains.kotlin.kapt")
    id("com.google.dagger.hilt.android")
}

// Firebase push: put the file downloaded from the Firebase console at app/google-services.json.
// Without it the app still builds and runs; push notifications are simply off (in-app notifications keep working).
if (file("google-services.json").exists()) {
    apply(plugin = "com.google.gms.google-services")
} else {
    logger.lifecycle("Dwar: app/google-services.json not found - building without Firebase push notifications.")
}

// Release builds must point at a real HTTPS gateway: ./gradlew assembleRelease -Pdwar.gatewayUrl=https://your-gateway/
val releaseGatewayUrl = (findProperty("dwar.gatewayUrl") as String?) ?: "https://gateway.invalid/"

android {
    namespace = "com.dwar.app"
    compileSdk = 35

    defaultConfig {
        applicationId = "com.dwar.app"
        minSdk = 26
        targetSdk = 35
        versionCode = 1
        versionName = "1.0"
    }

    buildTypes {
        debug {
            // 10.0.2.2 is the host machine as seen from the Android emulator; the Gateway listens on 5211.
            // On a real phone over USB use: -Pdwar.debugGatewayUrl=http://localhost:5211/ together with
            // `adb reverse tcp:5211 tcp:5211` (localhost is already allowed for plain HTTP in debug builds).
            val debugGatewayUrl = (findProperty("dwar.debugGatewayUrl") as String?) ?: "http://10.0.2.2:5211/"
            buildConfigField("String", "GATEWAY_BASE_URL", "\"$debugGatewayUrl\"")
        }
        release {
            isMinifyEnabled = false
            buildConfigField("String", "GATEWAY_BASE_URL", "\"$releaseGatewayUrl\"")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }

    buildFeatures {
        compose = true
        buildConfig = true
    }
}

kapt { correctErrorTypes = true }

dependencies {
    implementation(platform("androidx.compose:compose-bom:2024.12.01"))
    implementation("androidx.core:core-ktx:1.15.0")
    implementation("androidx.activity:activity-compose:1.10.0")
    implementation("androidx.lifecycle:lifecycle-runtime-ktx:2.8.7")
    implementation("androidx.lifecycle:lifecycle-runtime-compose:2.8.7")
    implementation("androidx.lifecycle:lifecycle-viewmodel-compose:2.8.7")
    implementation("androidx.navigation:navigation-compose:2.8.5")
    implementation("androidx.hilt:hilt-navigation-compose:1.2.0")
    implementation("androidx.compose.ui:ui")
    implementation("androidx.compose.material3:material3")
    implementation("androidx.compose.material:material-icons-extended")
    debugImplementation("androidx.compose.ui:ui-tooling")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.9.0")
    implementation("com.squareup.retrofit2:retrofit:2.11.0")
    implementation("io.coil-kt:coil-compose:2.7.0")
    implementation("androidx.exifinterface:exifinterface:1.3.7")
    implementation("com.squareup.retrofit2:converter-moshi:2.11.0")
    implementation("com.squareup.moshi:moshi-kotlin:1.15.2")
    implementation("com.squareup.okhttp3:logging-interceptor:4.12.0")
    implementation("com.google.dagger:hilt-android:2.52")
    kapt("com.google.dagger:hilt-compiler:2.52")
    implementation("androidx.security:security-crypto:1.1.0-alpha06")
    implementation(platform("com.google.firebase:firebase-bom:33.7.0"))
    implementation("com.google.firebase:firebase-messaging")

    testImplementation("junit:junit:4.13.2")
    testImplementation("org.jetbrains.kotlinx:kotlinx-coroutines-test:1.9.0")
    testImplementation("com.squareup.okhttp3:mockwebserver:4.12.0")
}
