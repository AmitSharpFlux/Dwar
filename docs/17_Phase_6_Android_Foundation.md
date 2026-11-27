# Dwar --- Phase 6: Android Foundation

## Prerequisites

Backend business rules and APIs for the selected mobile feature must
already be stable.

## Stack

-   Kotlin
-   Jetpack Compose
-   MVVM
-   Retrofit/OkHttp
-   repository pattern
-   Hilt or approved DI

## First vertical slice

1.  API client through Gateway.
2.  JWT login.
3.  Secure token storage.
4.  Token expiry/logout handling.
5.  Current-user loading.
6.  One reusable SearchableDropdown.
7.  One approved real business screen.

## Rules

-   No hardcoded selectable data.
-   View -\> ViewModel -\> Repository -\> API.
-   No Retrofit calls from Composables.
-   Same dropdown keys and paging contract as web.
-   Business authorization remains server-side.

## Testing

-   login success/failure;
-   expired token;
-   dropdown search/paging;
-   approved business screen;
-   API error/offline states.

STOP before adding additional mobile modules.
