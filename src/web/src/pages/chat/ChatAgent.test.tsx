import { act, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { FakeApi } from '@/test/FakeApi'

const DONE = {
    conversationId: 'c1',
    usage: { promptTokens: 1, completionTokens: 1 },
}

let api = new FakeApi()

const open = () => {
    const view = render(<App />)

    return { view, user: userEvent.setup() }
}

const getField = () => screen.getByRole('textbox', { name: 'Your question' })

const getMode = (name: string) => screen.getByRole('radio', { name })

const latestStream = async (count: number) => {
    await waitFor(() => expect(api.streams).toHaveLength(count))
    const stream = api.streams[count - 1]
    if (!stream) throw new Error('No stream')

    return stream
}

const readModes = () =>
    api.requests
        .filter((request) => request.url === '/api/chat')
        .map((request) => JSON.parse(String(request.body)).mode)

const readSteps = () =>
    within(screen.getByRole('list', { name: 'Steps' }))
        .getAllByRole('listitem')
        .map((item) => item.textContent)

type ToolParams = {
    id: string
    status: string
    name: string
    detail?: string
}

const tool = ({ id, status, name, detail }: ToolParams) => ({
    id,
    name,
    status,
    detail: detail ?? null,
})

const askAsAgent = async (question: string) => {
    const { user } = open()
    await user.click(getMode('Agent'))
    await user.type(getField(), `${question}{Enter}`)

    return user
}

describe('agent mode', () => {
    beforeEach(() => {
        api = new FakeApi()
        vi.stubGlobal('fetch', api.fetch)
    })

    afterEach(() => {
        window.localStorage.clear()
        window.history.replaceState(null, '', '/')
        vi.restoreAllMocks()
        vi.unstubAllGlobals()
    })

    it('answers in Answer mode unless Agent is chosen', async () => {
        const { user } = open()

        expect(getMode('Answer')).toBeChecked()
        expect(getMode('Agent')).toHaveAccessibleDescription(
            /Searches several times and can summarise whole documents\. Slower\./,
        )
        await user.type(getField(), 'Why?{Enter}')
        await latestStream(1)

        expect(readModes()).toEqual(['answer'])
    })

    it('remembers the chosen mode', async () => {
        const first = open()
        await first.user.click(getMode('Agent'))
        first.view.unmount()

        open()

        expect(getMode('Agent')).toBeChecked()
    })

    it('works when storage is blocked', async () => {
        vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
            throw new DOMException('', 'SecurityError')
        })
        vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
            throw new DOMException('', 'SecurityError')
        })

        await askAsAgent('Why?')
        await latestStream(1)

        expect(readModes()).toEqual(['agent'])
    })

    it('lists the steps while they happen and folds them afterwards', async () => {
        const user = await askAsAgent('How large are fines?')
        const stream = await latestStream(1)

        act(() =>
            stream.send(
                'tool',
                tool({
                    id: '1',
                    status: 'started',
                    name: 'search_documents',
                    detail: 'fines for SMEs',
                }),
            ),
        )
        await waitFor(() =>
            expect(readSteps()).toEqual(['Searching for “fines for SMEs”']),
        )

        act(() => {
            stream.send(
                'tool',
                tool({
                    id: '1',
                    status: 'finished',
                    name: 'search_documents',
                    detail: 'fines for SMEs',
                }),
            )
            stream.send('token', { text: 'Fines are large.' })
            stream.send(
                'tool',
                tool({
                    id: '2',
                    status: 'finished',
                    name: 'summarize_document',
                    detail: 'High-risk.pdf',
                }),
            )
            stream.send(
                'tool',
                tool({ id: '3', status: 'failed', name: 'list_documents' }),
            )
            stream.send(
                'tool',
                tool({
                    id: '4',
                    status: 'started',
                    name: 'read_minds',
                    detail: 'secret',
                }),
            )
            stream.send('token', { text: ' Very large.' })
        })

        await waitFor(() =>
            expect(readSteps()).toEqual([
                'Searched for “fines for SMEs”',
                'Summarised High-risk',
                'Could not list the documents',
                'Working on a step',
            ]),
        )
        expect(screen.getByText('Fines are large. Very large.')).toBeVisible()

        act(() => {
            stream.send('done', DONE)
            stream.close()
        })
        const summary = await screen.findByText('4 steps')

        expect(screen.getByText('Summarised High-risk')).not.toBeVisible()
        await user.click(summary)
        expect(screen.getByText('Summarised High-risk')).toBeVisible()
    })

    it('shows what a tool was asked as plain text', async () => {
        await askAsAgent('Why?')
        const stream = await latestStream(1)

        act(() =>
            stream.send(
                'tool',
                tool({
                    id: '1',
                    status: 'started',
                    name: 'search_documents',
                    detail: '<img src=x> & [1]',
                }),
            ),
        )

        expect(
            await screen.findByText('Searching for “<img src=x> & [1]”'),
        ).toBeVisible()
        expect(document.querySelector('main img')).toBeNull()
    })

    it('offers Answer mode when the model cannot use tools', async () => {
        api.chatRefusal = 'agent_not_supported'
        const user = await askAsAgent('Why?')

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'The answering model cannot use Agent mode.',
        )
        await user.click(
            screen.getByRole('button', { name: 'Ask again in Answer mode' }),
        )
        await latestStream(1)

        expect(readModes()).toEqual(['agent', 'answer'])
        expect(getMode('Answer')).toBeChecked()
    })

    it('says that the agent reached its limit', async () => {
        await askAsAgent('Why?')
        const stream = await latestStream(1)

        act(() => {
            stream.send('error', { code: 'agent_limit_reached' })
            stream.close()
        })

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'The agent reached its limit before it could finish.',
        )
        expect(screen.getByRole('button', { name: 'Try again' })).toBeEnabled()
    })

    it('offers agent questions while Agent is chosen', async () => {
        const { user } = open()
        const name = /Summarise the high-risk systems document/
        expect(screen.queryByRole('button', { name })).toBeNull()

        await user.click(getMode('Agent'))
        await user.click(screen.getByRole('button', { name }))
        await latestStream(1)

        expect(readModes()).toEqual(['agent'])
    })
})
