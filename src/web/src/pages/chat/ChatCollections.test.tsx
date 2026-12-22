import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'
import { FakeApi } from '@/test/FakeApi'

const SAMPLES = {
    id: 's',
    name: 'EU AI Act',
    isSample: true,
    documentCount: 1,
}
const CONTRACTS = {
    id: 'a',
    name: 'Contracts',
    isSample: false,
    documentCount: 2,
}

const createDocument = (id: string, collectionId: string) => ({
    id,
    collectionId,
    name: `${id}.pdf`,
    status: 'ready',
    failureCode: null,
    createdAt: '2026-12-22T10:00:00Z',
    isSample: collectionId === 's',
})

let api = new FakeApi()

const open = () => {
    render(<App />)

    return userEvent.setup()
}

const getField = () => screen.getByRole('textbox', { name: 'Your question' })

const findBox = (name: string) =>
    screen.findByRole('checkbox', { name: `Search ${name}` })

const listBodies = (url: string) =>
    api.requests
        .filter((request) => request.method === 'POST' && request.url === url)
        .map((request) => request.body)

const readTargets = () =>
    listBodies('/api/documents').map((body) => {
        if (!(body instanceof FormData)) throw new Error('No form')

        return body.get('collectionId')
    })

describe('collections', () => {
    beforeEach(() => {
        api = new FakeApi()
        api.collections = [SAMPLES, CONTRACTS]
        api.documents = [
            createDocument('act', 's'),
            createDocument('lease', 'a'),
            createDocument('offer', 'a'),
        ]
        vi.stubGlobal('fetch', api.fetch)
    })

    afterEach(() => {
        window.history.replaceState(null, '', '/')
        vi.unstubAllGlobals()
    })

    it('adds no choices while there are only the samples', async () => {
        api.collections = [SAMPLES]
        api.documents = [createDocument('act', 's')]

        open()

        expect(await screen.findByText('act')).toBeInTheDocument()
        await waitFor(() => expect(api.count('/api/collections')).toBe(1))
        expect(screen.queryByRole('checkbox')).toBeNull()
        expect(screen.queryByRole('combobox')).toBeNull()
        expect(screen.queryByText('EU AI Act')).toBeNull()
    })

    it('searches the ticked collections only', async () => {
        const user = open()

        await user.click(await findBox('Contracts'))

        expect(screen.getByText('Searching 1 of 2 collections')).toBeVisible()
        await user.type(getField(), 'Why?{Enter}')
        await waitFor(() =>
            expect(listBodies('/api/chat')).toEqual([
                '{"question":"Why?","conversationId":null,"collectionIds":["s"],"mode":"answer"}',
            ]),
        )
    })

    it('explains why nothing can be sent with nothing ticked', async () => {
        const user = open()
        await user.click(await findBox('Contracts'))
        await user.click(await findBox('EU AI Act'))

        await user.type(getField(), 'Why?{Enter}')

        expect(screen.getByText(/Tick a collection to ask/)).toBeVisible()
        expect(screen.getByRole('button', { name: 'Send' })).toBeDisabled()
        expect(
            screen.getByRole('button', { name: /How large can the fines be/ }),
        ).toBeDisabled()
        expect(listBodies('/api/chat')).toEqual([])
        expect(getField()).toHaveValue('Why?')
    })

    it('creates a collection, which is searched at once', async () => {
        const user = open()
        await user.click(await findBox('Contracts'))
        await user.click(screen.getByRole('button', { name: 'New collection' }))
        const name = screen.getByRole('textbox', { name: 'Collection name' })

        await user.type(name, '   {Enter}')
        expect(await screen.findByText('Give it a name.')).toBeVisible()

        api.refusal = 'collection_name_taken'
        await user.type(name, 'Invoices{Enter}')
        await waitFor(() =>
            expect(name).toHaveAccessibleDescription(/already have/),
        )

        api.refusal = null
        await user.type(name, '{Enter}')

        expect(await findBox('Invoices')).toBeChecked()
        expect(screen.getByText('Searching 2 of 3 collections')).toBeVisible()
        expect(
            screen.getByRole('button', { name: 'New collection' }),
        ).toHaveFocus()
    })

    it('uploads to the default collection, or to the chosen one', async () => {
        const user = open()
        const target = await screen.findByRole('combobox', {
            name: 'Upload to',
        })
        const input = screen.getByLabelText(/Add your own/)
        const file = new File(['a'], 'a.md')

        await user.upload(input, file)
        await waitFor(() => expect(readTargets()).toEqual([null]))

        await user.selectOptions(target, 'Contracts')
        await user.upload(input, file)
        await waitFor(() => expect(readTargets()).toEqual([null, 'a']))
    })

    it('says how many documents go with a collection', async () => {
        const user = open()
        const remove = await screen.findByRole('button', {
            name: 'Delete collection Contracts',
        })

        await user.click(remove)
        const dialog = screen.getByRole('dialog')
        expect(dialog).toHaveTextContent('its 2 documents')

        api.documents = [createDocument('act', 's')]
        await user.click(within(dialog).getByRole('button', { name: 'Delete' }))

        await waitFor(() => expect(screen.queryByText('lease')).toBeNull())
        expect(screen.queryByText('Contracts')).toBeNull()
        expect(screen.getByRole('heading', { name: 'Documents' })).toHaveFocus()
    })
})
