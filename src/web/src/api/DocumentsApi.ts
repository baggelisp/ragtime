import {
    documentListSchema,
    documentSchema,
    passageSchema,
    type DocumentResponse,
    type Passage,
} from '@/schemas/document.schema'
import { HttpUtility } from '@/utils/HttpUtility'

export type GetPassageParams = { documentId: string; chunkId: string }

const DOCUMENTS_URL = '/api/documents'

export class DocumentsApi {
    static async list(signal: AbortSignal): Promise<DocumentResponse[]> {
        const response = await HttpUtility.request(DOCUMENTS_URL, { signal })

        return documentListSchema.parse(await response.json())
    }

    static async upload(file: File): Promise<DocumentResponse> {
        const body = new FormData()
        body.append('file', file)
        const response = await HttpUtility.request(DOCUMENTS_URL, {
            method: 'POST',
            body,
        })

        return documentSchema.parse(await response.json())
    }

    static async remove(id: string): Promise<void> {
        await HttpUtility.request(
            `${DOCUMENTS_URL}/${encodeURIComponent(id)}`,
            { method: 'DELETE' },
        )
    }

    static async getPassage({
        documentId,
        chunkId,
    }: GetPassageParams): Promise<Passage> {
        const url = `${DOCUMENTS_URL}/${encodeURIComponent(documentId)}/chunks/${encodeURIComponent(chunkId)}`
        const response = await HttpUtility.request(url, {})

        return passageSchema.parse(await response.json())
    }
}
