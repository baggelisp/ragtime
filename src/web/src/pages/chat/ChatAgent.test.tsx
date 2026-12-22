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

const getAnnouncement = () => document.querySelector('main [role="status"]')

const searching = (id: string, detail: string) =>
    tool({ id, status: 'started', name: 'search_documents', detail })

const searched = (id: string, detail: string) =>
    tool({ id, status: 'finished', name: 'search_documents', detail })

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
            // It names its mode: it is in sight while Answer is chosen too.
            /^Agent mode searches several times and can summarise whole documents\. Slower\.$/,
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

        await waitFor(() =>
            expect(readSteps()).toEqual(['Searching for “<img src=x> & [1]”']),
        )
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

    it('offers Answer mode when the agent turns are used up', async () => {
        api.chatRefusal = 'agent_rate_limited'
        const user = await askAsAgent('Why?')

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'Agent mode has no turns left for now.',
        )
        expect(screen.queryByRole('button', { name: 'Try again' })).toBeNull()
        await user.click(
            screen.getByRole('button', { name: 'Ask again in Answer mode' }),
        )
        await latestStream(1)

        expect(readModes()).toEqual(['agent', 'answer'])
        expect(getMode('Answer')).toBeChecked()
    })

    it('announces the current step, one at a time', async () => {
        await askAsAgent('Why?')
        const stream = await latestStream(1)
        expect(getAnnouncement()).toHaveTextContent(/^Writing the answer$/)

        act(() => stream.send('tool', searching('1', 'fines')))
        await waitFor(() =>
            expect(getAnnouncement()).toHaveTextContent(
                /^Searching for “fines”$/,
            ),
        )

        act(() => {
            stream.send('tool', searched('1', 'fines'))
            stream.send('tool', searching('2', 'penalties'))
        })
        await waitFor(() =>
            expect(getAnnouncement()).toHaveTextContent(
                /^Searching for “penalties”$/,
            ),
        )

        act(() => stream.send('tool', searched('2', 'penalties')))
        await waitFor(() =>
            expect(getAnnouncement()).toHaveTextContent(
                /^Searched for “penalties”$/,
            ),
        )

        act(() => stream.send('token', { text: 'Large.' }))
        await waitFor(() =>
            expect(getAnnouncement()).toHaveTextContent(/^Writing the answer$/),
        )
    })

    it('leaves an open step at rest after Stop', async () => {
        const user = await askAsAgent('Why?')
        const stream = await latestStream(1)
        act(() => stream.send('tool', searching('1', 'fines')))
        await screen.findByRole('list', { name: 'Steps' })

        await user.click(screen.getByRole('button', { name: 'Stop' }))
        await user.click(screen.getByText('1 step'))

        expect(readSteps()).toEqual(['Searching for “fines”'])
        expect(
            document.querySelector('main [class*="animate-spin"]'),
        ).toBeNull()
        expect(getAnnouncement()).toHaveTextContent(/^Answer stopped$/)
    })

    it('clears the steps when the question is asked again', async () => {
        const user = await askAsAgent('Why?')
        const stream = await latestStream(1)
        act(() => {
            stream.send('tool', searched('1', 'fines'))
            stream.send('error', { code: 'agent_limit_reached' })
            stream.close()
        })
        await screen.findByText('1 step')

        await user.click(screen.getByRole('button', { name: 'Try again' }))
        await latestStream(2)

        expect(screen.queryByText('1 step')).toBeNull()
        expect(screen.queryByRole('list', { name: 'Steps' })).toBeNull()
    })

    it('keeps the steps of each question apart', async () => {
        const user = await askAsAgent('First?')
        const first = await latestStream(1)
        act(() => {
            first.send('tool', searched('1', 'fines'))
            first.send('done', DONE)
            first.close()
        })
        await screen.findByText('1 step')

        await user.type(getField(), 'Second?{Enter}')
        const second = await latestStream(2)
        // The server counts calls anew for every question.
        act(() => second.send('tool', searching('1', 'penalties')))

        const conversation = screen.getByRole('list', { name: 'Conversation' })
        await within(conversation).findByText('Searching for “penalties”')
        const [earlier, later] = within(conversation).getAllByRole('list', {
            name: 'Steps',
            hidden: true,
        })
        expect(earlier).toHaveTextContent('Searched for “fines”')
        expect(earlier).not.toHaveTextContent('penalties')
        expect(later).toHaveTextContent('Searching for “penalties”')
        expect(later).not.toHaveTextContent('fines')
    })
})
