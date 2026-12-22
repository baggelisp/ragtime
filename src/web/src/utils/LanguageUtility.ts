import {
    DEFAULT_LANGUAGE,
    SUPPORTED_LANGUAGES,
    type Language,
} from '@/constants/language.constant'

export type DecideLanguageParams = {
    stored: string | null
    browserLanguages: readonly string[]
}

const STORAGE_KEY = 'ragtime.language'

export class LanguageUtility {
    static decideInitial({
        stored,
        browserLanguages,
    }: DecideLanguageParams): Language {
        const candidates = [stored ?? '', ...browserLanguages]

        for (const candidate of candidates) {
            const prefix = candidate.toLowerCase().split('-')[0]
            const language = SUPPORTED_LANGUAGES.find(
                (supported) => supported === prefix,
            )
            if (language) return language
        }

        return DEFAULT_LANGUAGE
    }

    static readStored(): string | null {
        try {
            return window.localStorage.getItem(STORAGE_KEY)
        } catch {
            return null
        }
    }

    static store(language: Language): void {
        try {
            window.localStorage.setItem(STORAGE_KEY, language)
        } catch {
            // Storage can be blocked. The choice then lasts for this visit.
        }
    }
}
