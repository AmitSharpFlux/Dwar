# Dwar --- Phase 7: iOS Foundation

## Prerequisites

Use the same stable Gateway/API contracts already proven by web and
Android.

## Stack

-   Swift
-   SwiftUI
-   MVVM
-   URLSession or approved networking wrapper
-   repository pattern
-   dependency container

## First vertical slice

1.  Gateway API client.
2.  JWT login.
3.  Keychain token storage.
4.  expiry/logout handling.
5.  current user.
6.  reusable SearchableDropdownView.
7.  one approved real business screen.

## Rules

-   No hardcoded dropdown/list data.
-   View -\> ViewModel -\> Repository -\> API.
-   Networking is not called directly from Views.
-   Same API envelope/search/page/pageSize contract as other clients.

## Testing

Validate auth, token expiry, dropdown search/pagination, business screen
and API errors.

STOP before additional modules.
