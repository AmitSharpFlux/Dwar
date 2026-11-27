# Dwar — Mobile Guidelines (AI Instructions)

> Audience: any AI assistant or developer writing the native mobile apps for Dwar.
> Stack: **Android — Kotlin + Jetpack Compose (MVVM)**, **iOS — Swift + SwiftUI (MVVM)**.
> Both apps consume the **same** backend APIs and the **same generic dropdown contract** as the web admin panel — no duplicated business logic, no hardcoded lists.

---

## 1. Shared Principles (apply to both platforms)
- **No hardcoded dropdown/list data.** Every selectable list comes from `GET /api/dropdowns/{key}` (see `03_Dwar_Backend_Guidelines.md §4`), same as the web app.
- **MVVM** on both platforms: View → ViewModel → Repository → API service. No business logic inside UI code.
- **Functionality-based folder/package structure** — never generic `utils`/`helpers` dumping grounds for business logic.
- **Incremental build**: Auth screen + one real feature first, tested, before adding more.

---

## 2. Android (Kotlin, Jetpack Compose)

### 2.1 Folder/Package structure — functionality-based
```
com.dwar.app/
 ├── feature/
 │    ├── auth/
 │    │    ├── ui/LoginScreen.kt
 │    │    ├── viewmodel/LoginViewModel.kt
 │    │    └── data/AuthRepository.kt
 │    │
 │    ├── departments/
 │    │    ├── ui/DepartmentListScreen.kt
 │    │    ├── viewmodel/DepartmentListViewModel.kt
 │    │    └── data/DepartmentRepository.kt
 │    │
 │    └── dropdown/
 │         ├── ui/SearchableDropdown.kt          (the ONE reusable composable)
 │         ├── viewmodel/DropdownViewModel.kt
 │         └── data/DropdownRepository.kt
 │
 ├── core/
 │    ├── network/ApiClient.kt (Retrofit instance)
 │    ├── network/dto/ (shared DTOs: ApiResponse, PagedResult)
 │    └── di/ (Hilt modules)
 │
 └── MainActivity.kt
```

### 2.2 The reusable `SearchableDropdown` composable
```kotlin
@Composable
fun SearchableDropdown(
    dropdownKey: String,          // e.g. "departments"
    selectedValue: String?,
    onValueSelected: (String?) -> Unit,
    placeholder: String = "Select"
) {
    // Debounced search -> calls DropdownRepository.getItems(dropdownKey, search, page)
    // Paginated (loads more on scroll), same contract as the web component
}
```
Used identically everywhere a dropdown is needed:
```kotlin
SearchableDropdown(
    dropdownKey = "departments",
    selectedValue = uiState.departmentId,
    onValueSelected = viewModel::onDepartmentSelected
)
```

### 2.3 Networking
- Retrofit + OkHttp, one `ApiClient` with an auth interceptor attaching the JWT.
- Repository classes per feature (`DepartmentRepository`, `DropdownRepository`) — never call Retrofit directly from a Composable or ViewModel.

### 2.4 Naming conventions
| Item | Convention | Example |
|---|---|---|
| Feature package | lowercase functionality name | `departments` |
| Screen (Composable) | `<Feature>Screen` | `DepartmentListScreen` |
| ViewModel | `<Feature>ViewModel` | `DepartmentListViewModel` |
| Repository | `<Feature>Repository` | `DepartmentRepository` |

---

## 3. iOS (Swift, SwiftUI)

### 3.1 Folder/group structure — functionality-based
```
Dwar/
 ├── Features/
 │    ├── Auth/
 │    │    ├── LoginView.swift
 │    │    ├── LoginViewModel.swift
 │    │    └── AuthRepository.swift
 │    │
 │    ├── Departments/
 │    │    ├── DepartmentListView.swift
 │    │    ├── DepartmentListViewModel.swift
 │    │    └── DepartmentRepository.swift
 │    │
 │    └── Dropdown/
 │         ├── SearchableDropdownView.swift    (the ONE reusable view)
 │         ├── DropdownViewModel.swift
 │         └── DropdownRepository.swift
 │
 ├── Core/
 │    ├── Networking/ApiClient.swift
 │    ├── Networking/DTOs/ (ApiResponse, PagedResult)
 │    └── DI/ (dependency container)
 │
 └── DwarApp.swift
```

### 3.2 The reusable `SearchableDropdownView`
```swift
struct SearchableDropdownView: View {
    let dropdownKey: String                 // e.g. "departments"
    @Binding var selectedValue: String?
    var placeholder: String = "Select"
    // Debounced search -> DropdownRepository.getItems(dropdownKey:search:page:)
    // Paginated list, same contract as web/Android
}
```
Used identically everywhere:
```swift
SearchableDropdownView(
    dropdownKey: "departments",
    selectedValue: $viewModel.departmentId
)
```

### 3.3 Networking
- `URLSession` (or Alamofire) wrapped in a single `ApiClient`, JWT attached via a request interceptor/adapter.
- Repository per feature (`DepartmentRepository`, `DropdownRepository`) — ViewModels never call networking APIs directly.

### 3.4 Naming conventions
| Item | Convention | Example |
|---|---|---|
| Feature group | PascalCase functionality name | `Departments` |
| View | `<Feature>View` | `DepartmentListView` |
| ViewModel | `<Feature>ViewModel` | `DepartmentListViewModel` |
| Repository | `<Feature>Repository` | `DepartmentRepository` |

---

## 4. Cross-Platform Consistency Checklist
- [ ] Same `dropdownKey` strings used across web, Android, iOS for the same dropdown.
- [ ] Same paging/search query params (`search`, `page`, `pageSize`).
- [ ] Same `ApiResponse<T>` envelope parsed identically on every client.
- [ ] No client ever hardcodes a list of dropdown options.
- [ ] Auth token handling (attach, refresh, expire → redirect to login) implemented once per platform in the core networking layer, not duplicated per feature.
