/**
 * Client-side copies of backend validation rules, kept in one place.
 * The backend remains the source of truth: its messages are always shown (see getApiErrorMessage),
 * these only give earlier feedback in the form. Keep in sync with:
 *  - Dwar.Resident.Api  ResidentRequest.Phone  [RegularExpression(@"^\+[1-9]\d{7,14}$")]
 *  - Dwar.MasterData.Api Department/LookupValue *Dto.SortOrder [Range(0, 100000)]
 *  - Dwar.Identity.Api  RegisterRequestDto / UserCreateDto.Password [MinLength(8), MaxLength(128)]
 */
export const phoneRule = {
  pattern: '^[+][1-9][0-9]{7,14}$',
  title: 'International format: + then country code and number, e.g. +919876543210',
} as const

export const sortOrderRule = { min: 0, max: 100000 } as const

export const passwordRule = { minLength: 8, maxLength: 128 } as const
