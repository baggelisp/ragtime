import { describe, expect, it } from 'vitest'
import { MAX_FILE_BYTES } from '@/constants/document.constant'
import { UploadUtility } from '@/utils/UploadUtility'

const createFile = (name: string, size = 1) => {
    const file = new File(['x'.repeat(Math.min(size, 1))], name)
    Object.defineProperty(file, 'size', { value: size })

    return file
}

const check = (files: File[], existingCount = 0) => {
    const result = UploadUtility.check({ files, existingCount })

    return {
        accepted: result.accepted.map((file) => file.name),
        rejected: result.rejected.map((item) => [item.fileName, item.code]),
    }
}

describe('UploadUtility.check', () => {
    it('accepts nothing from no files', () => {
        expect(check([])).toEqual({ accepted: [], rejected: [] })
    })

    it('accepts the four types in any letter case', () => {
        const names = ['a.pdf', 'b.DOCX', 'c.md', 'd.txt']

        expect(check(names.map((name) => createFile(name))).accepted).toEqual(
            names,
        )
    })

    it('rejects other types, empty files and files over 10 MB', () => {
        const files = [
            createFile('a.exe'),
            createFile('pdf'),
            createFile('b.pdf', 0),
            createFile('c.pdf', MAX_FILE_BYTES + 1),
            createFile('d.pdf', MAX_FILE_BYTES),
        ]

        expect(check(files)).toEqual({
            accepted: ['d.pdf'],
            rejected: [
                ['a.exe', 'file_type_not_supported'],
                ['pdf', 'file_type_not_supported'],
                ['b.pdf', 'file_empty'],
                ['c.pdf', 'file_too_large'],
            ],
        })
    })

    it('stops at five files, counting the ones already there', () => {
        const files = ['a.md', 'x.exe', 'b.md', 'c.md'].map((name) =>
            createFile(name),
        )

        expect(check(files, 3)).toEqual({
            accepted: ['a.md', 'b.md'],
            rejected: [
                ['x.exe', 'file_type_not_supported'],
                ['c.md', 'too_many_files'],
            ],
        })
    })
})
