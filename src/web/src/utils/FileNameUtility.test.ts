import { describe, expect, it } from 'vitest'
import { FileNameUtility } from '@/utils/FileNameUtility'

describe('FileNameUtility', () => {
    it('is absent for null and empty names', () => {
        for (const name of [null, '']) {
            expect(FileNameUtility.toTitle(name)).toBeNull()
            expect(FileNameUtility.toType(name)).toBeNull()
        }
    })

    it('splits a known extension from the title', () => {
        const name = 'EU AI Act - High-risk systems.PDF'

        expect(FileNameUtility.toTitle(name)).toBe(
            'EU AI Act - High-risk systems',
        )
        expect(FileNameUtility.toType(name)).toBe('PDF')
    })

    it('keeps a name that is nothing but, or has no, known extension', () => {
        expect(FileNameUtility.toTitle('.pdf')).toBe('.pdf')
        expect(FileNameUtility.toTitle('notes v1.2')).toBe('notes v1.2')
        expect(FileNameUtility.toType('notes v1.2')).toBeNull()
    })
})
