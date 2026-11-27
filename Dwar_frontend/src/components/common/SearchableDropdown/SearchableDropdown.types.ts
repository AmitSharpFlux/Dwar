export interface SearchableDropdownProps {
  dropdownKey: string
  value: string | string[] | null
  /** `item` is the chosen option (single selection), useful for showing its label. */
  onChange: (value: string | string[] | null, item?: DropdownItem) => void
  multiple?: boolean
  placeholder?: string
  disabled?: boolean
  /** Label to show for the current value when it is not on the first loaded page (e.g. on edit pages). */
  selectedLabel?: string | null
  /** Option values to hide from the list (e.g. permissions already assigned to a role). */
  excludeValues?: string[]
}

export interface DropdownItem {
  value: string
  label: string
}
