import { expect, test } from '@playwright/test'

const INGESTION_TIMEOUT = 4 * 60_000
const ANSWER_TIMEOUT = 4 * 60_000
const SAMPLE_COUNT = 3

test('answers a sample question with a citation that opens its source', async ({
    page,
}) => {
    const errors: string[] = []
    page.on('pageerror', (error) => errors.push(error.message))

    await page.goto('/')
    await expect
        .poll(
            async () => {
                const response = await page.request.get('/api/documents')
                const documents: { status: string }[] = await response.json()
                return documents.filter(({ status }) => status === 'ready')
                    .length
            },
            { timeout: INGESTION_TIMEOUT },
        )
        .toBe(SAMPLE_COUNT)

    await page
        .getByRole('button', { name: /How large can the fines be/ })
        .click()

    // The answer grows while it streams, and ends with at least one source.
    const sources = page.getByRole('region', { name: 'Sources used' })
    await expect(sources).toBeVisible({ timeout: ANSWER_TIMEOUT })
    await expect(page.getByRole('main')).toContainText(/EUR|€|million|%/)

    await sources.getByRole('button').first().click()
    const passage = page.getByRole('dialog')
    await expect(passage).toContainText('EU AI Act')
    await page.keyboard.press('Escape')
    await expect(passage).toBeHidden()

    expect(errors).toEqual([])
})
