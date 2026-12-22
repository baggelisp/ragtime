import { act, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { FakeApi, type StoredConversation } from '@/test/FakeApi'

const DONE = {
    conversationId: 'c1',
    usage: { promptTokens: 1, completionTokens: 1 },
}

const createExchange = (id: string) => ({
    id,
    question: `Question ${id}?`,
    answer: `Answer ${id}.`,
    citations: [],
})

const createConversation = (ids: string[]): StoredConversation => ({
    id: 'c1',
    title: 'Title c1',
    updatedAt: new Date().toISOString(),
    exchanges: ids.map(createExchange),
})

let api = new FakeApi()

const open = () => {
    window.history.replaceState(null, '', '/conversations/c1')
    render(<App />)

    return userEvent.setup()
}

const getField = () => screen.getByRole('textbox', { name: 'Your question' })

const latestStream = async (count: number) => {
    await waitFor(() => expect(api.streams).toHaveLength(count))
    const stream = api.streams[count - 1]
    if (!stream) throw new Error('No stream')

    return stream
}

const askFollowUp = async (user: ReturnType<typeof userEvent.setup>) => {
    await user.type(getField(), 'And then?{Enter}')
    const stream = await latestStream(1)
    act(() => {
        stream.send('token', { text: 'Then this.' })
        stream.send('done', DONE)
        stream.close()
    })
    await screen.findByText('Then this.')
}

describe('moving around a conversation', () => {
    beforeEach(() => {
        api = new FakeApi()
        api.conversations = [createConversation(['one'])]
        vi.stubGlobal('fetch', api.fetch)
    })

    afterEach(() => {
        window.history.replaceState(null, '', '/')
        vi.unstubAllGlobals()
    })

    it('only moves focus when the skip link is used', async () => {
        const user = open()
        await screen.findByText('Answer one.')
        await askFollowUp(user)
        await user.type(getField(), 'Third?{Enter}')
        const streaming = await latestStream(2)
        act(() => streaming.send('token', { text: 'Still writing' }))
        await screen.findByText('Still writing')
        await user.type(getField(), 'A draft')
        const entries = window.history.length

        await user.click(
            screen.getByRole('link', { name: 'Skip to the question box' }),
        )
        // A fragment navigation would arrive a moment later.
        await act(() => new Promise<void>((resolve) => setTimeout(resolve, 50)))

        expect(getField()).toHaveFocus()
        expect(getField()).toHaveValue('A draft')
        expect(screen.getByText('Then this.')).toBeInTheDocument()
        expect(screen.getByText('Still writing')).toBeInTheDocument()
        expect(streaming.signal?.aborted).toBe(false)
        expect(window.history.length).toBe(entries)
        expect(window.location.hash).toBe('')
    })

    it('loads the conversation anew when the history jumps to another view of it', async () => {
        const user = open()
        await screen.findByText('Answer one.')
        const history = await screen.findByRole('navigation', {
            name: 'History',
        })
        await user.click(
            within(history).getByRole('link', { name: 'New question' }),
        )
        await user.click(
            within(history).getByRole('link', { name: /Title c1/ }),
        )
        await screen.findByText('Answer one.')
        await askFollowUp(user)
        api.conversations = [createConversation(['one', 'two'])]

        await act(async () => {
            const moved = new Promise((resolve) =>
                window.addEventListener('popstate', resolve, { once: true }),
            )
            window.history.go(-2)
            await moved
        })

        expect(await screen.findByText('Answer two.')).toBeInTheDocument()
    })
})
