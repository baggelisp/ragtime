import { onlineManager } from '@tanstack/react-query'
import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { ChatStreamDouble } from '@/test/ChatStreamDouble'

const DONE = {
    conversationId: 'c1',
    usage: { promptTokens: 1, completionTokens: 1 },
}

let streams: ChatStreamDouble[] = []
const fetchMock =
    vi.fn<(url: string, init?: RequestInit) => Promise<Response>>()

const latestStream = async (count: number) => {
    await waitFor(() => expect(streams).toHaveLength(count))
    const stream = streams[count - 1]
    if (!stream) throw new Error('No stream')

    return stream
}

const getField = () => screen.getByRole('textbox', { name: 'Your question' })

const askQuestion = async (question: string) => {
    const user = userEvent.setup()
    await user.type(getField(), `${question}{Enter}`)

    return user
}

describe('streaming an answer', () => {
    beforeEach(() => {
        streams = []
        fetchMock.mockReset()
        fetchMock.mockImplementation(async (url, init) => {
            if (url !== '/api/chat') return Response.json([])

            const stream = new ChatStreamDouble()
            streams.push(stream)

            return stream.respond(init?.signal ?? null)
        })
        vi.stubGlobal('fetch', fetchMock)
    })

    afterEach(() => {
        window.history.replaceState(null, '', '/')
        onlineManager.setOnline(true)
        vi.unstubAllGlobals()
    })

    it('shows text as it arrives, and Stop keeps it', async () => {
        render(<App />)
        const user = await askQuestion('Why?')
        const stream = await latestStream(1)

        act(() => stream.send('token', { text: 'Partial answer' }))
        expect(await screen.findByText('Partial answer')).toBeVisible()

        await user.click(screen.getByRole('button', { name: 'Stop' }))

        expect(stream.signal?.aborted).toBe(true)
        expect(screen.getByText('Partial answer')).toBeVisible()
        expect(screen.getByText(/Stopped before/)).toBeVisible()
        expect(getField()).toHaveFocus()
    })

    it('moves focus on when the focused Stop button goes away', async () => {
        render(<App />)
        await askQuestion('Why?')
        const stream = await latestStream(1)
        screen.getByRole('button', { name: 'Stop' }).focus()

        act(() => {
            stream.send('done', DONE)
            stream.close()
        })

        await waitFor(() => expect(getField()).toHaveFocus())
    })

    it('reports a connection lost mid answer', async () => {
        render(<App />)
        await askQuestion('Why?')
        const stream = await latestStream(1)

        act(() => stream.send('token', { text: 'Half' }))
        await screen.findByText('Half')
        act(() => stream.breakConnection())

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'connection dropped',
        )
    })

    it('asks again on retry, announces it and keeps focus', async () => {
        render(<App />)
        const user = await askQuestion('First?')
        const first = await latestStream(1)
        act(() => first.send('error', { code: 'model_unavailable' }))
        await screen.findByRole('alert')

        await askQuestion('Second?')
        const second = await latestStream(2)
        act(() => second.send('done', DONE))
        await screen.findByText(/Answer ready/)

        await user.click(screen.getByRole('button', { name: 'Try again' }))
        await latestStream(3)

        expect(fetchMock.mock.calls.at(-1)?.[1]?.body).toBe(
            // The second answer started a conversation, so the retry joins it.
            '{"question":"First?","conversationId":"c1","collectionIds":null,"mode":"answer"}',
        )
        expect(screen.getByText('Writing the answer')).toBeInTheDocument()
        expect(getField()).toHaveFocus()
    })

    it('says so when an answer cites nothing', async () => {
        render(<App />)
        await askQuestion('Why?')
        const stream = await latestStream(1)

        act(() => {
            stream.send('token', { text: 'The sources do not say.' })
            stream.send('done', DONE)
        })

        expect(await screen.findByText(/cites no passage/)).toBeVisible()
        expect(
            screen.queryByRole('region', { name: 'Sources used' }),
        ).toBeNull()
    })

    it('moves focus to the field after an example question', async () => {
        const user = userEvent.setup()
        render(<App />)

        await user.click(
            screen.getByRole('button', { name: /How large can the fines be/ }),
        )

        expect(getField()).toHaveFocus()
    })

    it('asks while the browser says it is offline', async () => {
        onlineManager.setOnline(false)
        render(<App />)

        await askQuestion('Why?')

        await latestStream(1)
        expect(fetchMock).toHaveBeenCalledWith(
            '/api/documents',
            expect.anything(),
        )
    })
})
