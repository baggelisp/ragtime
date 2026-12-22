export const SUPPORTED_LANGUAGES = ['en', 'el'] as const
export type Language = (typeof SUPPORTED_LANGUAGES)[number]
export const DEFAULT_LANGUAGE: Language = 'en'
