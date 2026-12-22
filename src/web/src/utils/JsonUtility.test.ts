import { describe, expect, it } from 'vitest'
import { JsonUtility } from '@/utils/JsonUtility'

describe('JsonUtility.parse', () => {
    it('returns null for null, empty and broken text', () => {
        expect(JsonUtility.parse(null)).toBeNull()
        expect(JsonUtility.parse('')).toBeNull()
        expect(JsonUtility.parse('{')).toBeNull()
    })

    it('parses valid text, also zero', () => {
        expect(JsonUtility.parse('0')).toBe(0)
        expect(JsonUtility.parse('{"a":1}')).toEqual({ a: 1 })
    })
})
