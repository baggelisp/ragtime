import { describe, expect, it } from 'vitest'
import { LanguageUtility } from '@/utils/LanguageUtility'

describe('LanguageUtility storage', () => {
    it('is empty until a choice is stored', () => {
        window.localStorage.clear()
        expect(LanguageUtility.readStored()).toBeNull()

        LanguageUtility.store('el')
        expect(LanguageUtility.readStored()).toBe('el')
    })
})

describe('LanguageUtility.decideInitial', () => {
    it('falls back to English without a choice or a known browser language', () => {
        expect(
            LanguageUtility.decideInitial({
                stored: null,
                browserLanguages: [],
            }),
        ).toBe('en')
        expect(
            LanguageUtility.decideInitial({
                stored: '',
                browserLanguages: ['fr-FR'],
            }),
        ).toBe('en')
    })

    it('uses the first supported browser language', () => {
        expect(
            LanguageUtility.decideInitial({
                stored: null,
                browserLanguages: ['fr', 'el-GR', 'en'],
            }),
        ).toBe('el')
    })

    it('prefers the remembered choice', () => {
        expect(
            LanguageUtility.decideInitial({
                stored: 'en',
                browserLanguages: ['el'],
            }),
        ).toBe('en')
    })
})
