import { afterEach, describe, expect, it, vi } from 'vitest'
import { createDeferred } from '@/test/createDeferred'
import { SessionUtility } from '@/utils/SessionUtility'

const createRequest = () => {
    const { promise, resolve, reject } = createDeferred<Response>()
    const send = vi.fn(() => promise)

    return { send, resolve, reject }
}

const settle = () => new Promise((resolve) => setTimeout(resolve))

const answer = (status: number) => new Response(null, { status })

describe('SessionUtility', () => {
    afterEach(() => {
        SessionUtility.reset()
        vi.useRealTimers()
    })

    it('holds every other request until the first one is answered', async () => {
        const [first, second, third] = [
            createRequest(),
            createRequest(),
            createRequest(),
        ]

        void SessionUtility.send(first.send)
        void SessionUtility.send(second.send)
        void SessionUtility.send(third.send)
        await settle()

        expect(second.send).not.toHaveBeenCalled()
        expect(third.send).not.toHaveBeenCalled()

        first.resolve(answer(200))
        await settle()

        expect(second.send).toHaveBeenCalled()
        expect(third.send).toHaveBeenCalled()
    })

    it.each([
        ['cannot be sent', null],
        ['meets a server error', 502],
    ])('lets one more try alone when the first %s', async (_name, status) => {
        const [first, second, third] = [
            createRequest(),
            createRequest(),
            createRequest(),
        ]
        const failed = SessionUtility.send(first.send).catch(() => null)
        void SessionUtility.send(second.send)
        void SessionUtility.send(third.send)

        if (status) first.resolve(answer(status))
        else first.reject(new TypeError('offline'))
        await failed
        await settle()

        expect(second.send).toHaveBeenCalled()
        expect(third.send).not.toHaveBeenCalled()
    })

    it('takes a refusal by the API as an answer', async () => {
        const [first, second] = [createRequest(), createRequest()]
        void SessionUtility.send(first.send)
        first.resolve(answer(429))
        await settle()

        void SessionUtility.send(second.send)

        expect(second.send).toHaveBeenCalled()
    })

    it('stops waiting for a first request that never answers', async () => {
        vi.useFakeTimers()
        const [first, second, third] = [
            createRequest(),
            createRequest(),
            createRequest(),
        ]
        void SessionUtility.send(first.send)
        void SessionUtility.send(second.send)
        void SessionUtility.send(third.send)

        await vi.advanceTimersByTimeAsync(10_000)

        expect(second.send).toHaveBeenCalled()
        expect(third.send).toHaveBeenCalled()
    })
})
