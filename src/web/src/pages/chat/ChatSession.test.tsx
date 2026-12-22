import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { createDeferred } from '@/test/createDeferred'
import { FakeApi } from '@/test/FakeApi'

let api = new FakeApi()
let first = createDeferred<null>()
const sent = vi.fn<(url: string) => void>()

const settle = () =>
    act(() => new Promise<void>((resolve) => setTimeout(resolve)))

describe('a first visit', () => {
    beforeEach(() => {
        api = new FakeApi()
        first = createDeferred<null>()
        sent.mockReset()
        // The first request is answered only when the test says so.
        vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
            sent(url)
            if (sent.mock.calls.length === 1) await first.promise

            return api.fetch(url, init)
        })
    })

    afterEach(() => {
        window.history.replaceState(null, '', '/')
        vi.unstubAllGlobals()
    })

    it('lets one request set the cookie before anything else is sent', async () => {
        const user = userEvent.setup()
        render(<App />)

        await user.type(
            screen.getByRole('textbox', { name: 'Your question' }),
            'Why?{Enter}',
        )
        await user.upload(
            screen.getByLabelText(/Add your own/),
            new File(['a'], 'a.md'),
        )
        await settle()

        expect(sent).toHaveBeenCalledTimes(1)

        act(() => first.resolve(null))

        await waitFor(() => expect(sent).toHaveBeenCalledWith('/api/chat'))
        await waitFor(() =>
            expect(api.requests).toContainEqual(
                expect.objectContaining({
                    method: 'POST',
                    url: '/api/documents',
                }),
            ),
        )
    })

    it('goes on when the first request fails', async () => {
        render(<App />)

        act(() => first.reject(new TypeError('offline')))

        await waitFor(() => expect(sent.mock.calls.length).toBeGreaterThan(3))
    })
})
