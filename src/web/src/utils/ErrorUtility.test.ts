import { describe, expect, it } from 'vitest'
import {
    ERROR_MESSAGE_KEYS,
    FAILURE_MESSAGE_KEYS,
} from '@/constants/errorCode.constant'
import i18n from '@/i18n'
import { ErrorUtility } from '@/utils/ErrorUtility'

describe('ErrorUtility', () => {
    it('falls back for null, empty and unknown codes', () => {
        expect(ErrorUtility.decideMessageKey(null)).toBe('errors.unknown')
        expect(ErrorUtility.decideMessageKey('')).toBe('errors.unknown')
        expect(ErrorUtility.decideFailureKey('x')).toBe(
            'failures.ingestionFailed',
        )
    })

    it('knows the codes of an unreachable model and a foreign request', () => {
        expect(ErrorUtility.decideMessageKey('model_unavailable')).toBe(
            'errors.modelUnavailable',
        )
        expect(ErrorUtility.decideMessageKey('cross_site_request')).toBe(
            'errors.crossSiteRequest',
        )
    })

    it('knows the conversation codes', () => {
        expect(ErrorUtility.decideMessageKey('conversation_not_found')).toBe(
            'errors.conversationNotFound',
        )
        expect(ErrorUtility.decideMessageKey('conversation_full')).toBe(
            'errors.conversationFull',
        )
    })

    it('knows the collection codes', () => {
        const codes = [
            'too_many_collections',
            'collection_name_taken',
            'collection_name_invalid',
            'collection_not_found',
        ]

        for (const code of codes) {
            expect(ErrorUtility.decideMessageKey(code)).not.toBe(
                'errors.unknown',
            )
        }
    })

    it('has a text in both languages for every code', () => {
        const keys = [
            ...ERROR_MESSAGE_KEYS.values(),
            ...FAILURE_MESSAGE_KEYS.values(),
            'errors.unknown',
        ]

        for (const lng of ['en', 'el']) {
            const missing = keys.filter((key) => !i18n.exists(key, { lng }))

            expect(missing).toEqual([])
        }
    })
})
