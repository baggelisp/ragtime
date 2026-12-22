import { act, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { FakeApi, type StoredConversation } from '@/test/FakeApi'

const done = (conversationId: string) => ({
    conversationId,
    usage: { promptTokens: 1, completionTokens: 1 },
})

const stored = (id: string): StoredConversation => ({
    id,
    title: `Title ${id}`,
    updatedAt: new Date().toISOString(),
    exchanges: [
        {
            id: `${id}-1`,
            question: `Question of ${id}?`,
            answer: `Answer of ${id} [1].`,
            citations: [
                {
                    index: 1,
                    documentId: 'd',
                    documentName: 'gone.pdf',
                    chunkId: 'k',
                    preview: 'Old passage',
                },
            ],
        },
    ],
})

let api = new FakeApi()

const open = (path: string) => {
    window.history.replaceState(null, '', path)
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

const getHistory = () => screen.findByRole('navigation', { name: 'History' })

describe('conversations', () => {
    beforeEach(() => {
        api = new FakeApi()
        vi.stubGlobal('fetch', api.fetch)
    })

    afterEach(() => {
        window.history.replaceState(null, '', '/')
        vi.unstubAllGlobals()
    })

    it('hides the history while there is none', async () => {
        open('/')

        await waitFor(() => expect(api.count('/api/conversations')).toBe(1))
        expect(screen.queryByRole('navigation', { name: 'History' })).toBeNull()
    })

    it('completes an answer that could not be saved and stays where it is', async () => {
        const user = open('/')
        await user.type(getField(), 'Why?{Enter}')
        const first = await latestStream(1)
        act(() => {
            first.send('token', { text: 'Because.' })
            first.send('done', { ...done('c1'), conversationId: null })
            first.close()
        })

        await screen.findByText('Because.')
        await user.type(getField(), 'And then?{Enter}')
        await latestStream(2)

        expect(screen.queryByRole('alert')).not.toBeInTheDocument()
        expect(window.location.pathname).toBe('/')
        expect(api.requests.at(-1)?.body).toBe(
            '{"question":"And then?","conversationId":null,"collectionIds":null,"mode":"answer"}',
        )
    })

    it('takes the address of the first answer without reloading it', async () => {
        const user = open('/')
        await user.type(getField(), 'Why?{Enter}')
        const first = await latestStream(1)
        act(() => first.send('token', { text: 'Because.' }))
        const answer = await screen.findByText('Because.')

        api.conversations = [stored('c1')]
        act(() => {
            first.send('done', done('c1'))
            first.close()
        })

        await waitFor(() =>
            expect(window.location.pathname).toBe('/conversations/c1'),
        )
        const history = await getHistory()
        // The address changes just before the page renders again.
        expect(
            await within(history).findByRole('link', {
                name: /Title c1/,
                current: 'page',
            }),
        ).toBeVisible()
        expect(answer).toBeInTheDocument()
        expect(api.count('/api/conversations/c1')).toBe(0)

        await user.type(getField(), 'And then?{Enter}')
        await latestStream(2)
        expect(api.requests.at(-1)?.body).toBe(
            '{"question":"And then?","conversationId":"c1","collectionIds":null,"mode":"answer"}',
        )
    })

    it('loads a conversation from its address, and follows the history', async () => {
        api.conversations = [stored('c1'), stored('c2')]
        const user = open('/conversations/c1')
        expect(await screen.findByText('Question of c1?')).toBeVisible()

        const history = await getHistory()
        await user.click(
            within(history).getByRole('link', { name: /Title c2/ }),
        )

        expect(await screen.findByText('Question of c2?')).toBeVisible()
        expect(screen.queryByText('Question of c1?')).toBeNull()

        act(() => window.history.back())

        expect(await screen.findByText('Question of c1?')).toBeVisible()
    })

    it('says a conversation is unknown and offers a way back', async () => {
        const user = open('/conversations/nope')

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'conversation no longer exists',
        )
        const main = screen.getByRole('main')
        await user.click(
            within(main).getByRole('link', { name: 'New question' }),
        )

        expect(window.location.pathname).toBe('/')
        expect(getField()).toBeVisible()
    })

    it('stops the stream when another conversation is opened', async () => {
        api.conversations = [stored('c1'), stored('c2')]
        const user = open('/conversations/c1')
        await screen.findByText('Question of c1?')
        await user.type(getField(), 'More?{Enter}')
        const stream = await latestStream(1)
        act(() => stream.send('token', { text: 'Half of it' }))
        await screen.findByText('Half of it')

        const history = await getHistory()
        await user.click(
            within(history).getByRole('link', { name: /Title c2/ }),
        )

        expect(await screen.findByText('Question of c2?')).toBeVisible()
        expect(stream.signal?.aborted).toBe(true)
        expect(screen.queryByText('Half of it')).toBeNull()
        expect(window.location.pathname).toBe('/conversations/c2')
    })

    it('keeps the answer streaming when the current one is clicked', async () => {
        api.conversations = [stored('c1')]
        const user = open('/conversations/c1')
        await screen.findByText('Question of c1?')
        await user.type(getField(), 'More?{Enter}')
        const stream = await latestStream(1)

        const history = await getHistory()
        await user.click(
            within(history).getByRole('link', { name: /Title c1/ }),
        )

        expect(stream.signal?.aborted).toBe(false)
    })

    it('deletes the open conversation after confirmation', async () => {
        api.conversations = [stored('c1')]
        const user = open('/conversations/c1')
        await screen.findByText('Question of c1?')

        await user.click(
            await screen.findByRole('button', { name: 'Delete Title c1' }),
        )
        await user.click(screen.getByRole('button', { name: 'Delete' }))

        await waitFor(() => expect(window.location.pathname).toBe('/'))
        await waitFor(() =>
            expect(
                screen.queryByRole('navigation', { name: 'History' }),
            ).toBeNull(),
        )
        expect(screen.queryByText('Question of c1?')).toBeNull()
    })

    it('says that the source of a stored citation was deleted', async () => {
        api.conversations = [stored('c1')]
        const user = open('/conversations/c1')

        await user.click(
            await screen.findByRole('button', { name: /^Open source 1/ }),
        )

        const dialog = screen.getByRole('dialog')
        expect(await within(dialog).findByRole('alert')).toHaveTextContent(
            'source was deleted',
        )
        expect(
            within(dialog).queryByRole('button', { name: 'Try again' }),
        ).toBeNull()
    })

    it('offers a new question when a conversation is full', async () => {
        api.conversations = [stored('c1')]
        const user = open('/conversations/c1')
        await screen.findByText('Question of c1?')
        await user.type(getField(), 'One more?{Enter}')
        const stream = await latestStream(1)

        act(() => stream.send('error', { code: 'conversation_full' }))

        const alert = await screen.findByRole('alert')
        expect(alert).toHaveTextContent('full')
        await user.click(
            within(alert).getByRole('link', { name: 'New question' }),
        )
        expect(window.location.pathname).toBe('/')
        expect(screen.queryByText('One more?')).toBeNull()
        expect(getField()).toHaveFocus()
    })
})
