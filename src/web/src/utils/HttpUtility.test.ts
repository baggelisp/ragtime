import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/ApiError'
import { HttpUtility } from '@/utils/HttpUtility'

const stubFetch = (response: Response) => {
    vi.stubGlobal(
        'fetch',
        vi.fn(async () => response),
    )
}

describe('HttpUtility', () => {
    afterEach(() => {
        vi.unstubAllGlobals()
    })

    it('decides a code for null and foreign errors', () => {
        expect(HttpUtility.decideErrorCode(null)).toBe('unknown')
        expect(HttpUtility.decideErrorCode(new Error(''))).toBe('unknown')
        expect(HttpUtility.decideErrorCode(new ApiError('x'))).toBe('x')
    })

    it('takes the code from the problem, or from the status', async () => {
        stubFetch(Response.json({ code: 'too_many_files' }, { status: 409 }))
        await expect(HttpUtility.request('/a', {})).rejects.toMatchObject({
            code: 'too_many_files',
        })

        stubFetch(new Response('', { status: 429 }))
        await expect(HttpUtility.request('/a', {})).rejects.toMatchObject({
            code: 'rate_limited',
        })
    })

    it('reports an unreachable server', async () => {
        vi.stubGlobal(
            'fetch',
            vi.fn(async () => {
                throw new TypeError('offline')
            }),
        )

        await expect(HttpUtility.request('/a', {})).rejects.toMatchObject({
            code: 'network',
        })
    })
})
