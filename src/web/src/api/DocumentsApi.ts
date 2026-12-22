import {
    documentListSchema,
    documentSchema,
    passageSchema,
    type DocumentResponse,
    type Passage,
} from '@/schemas/document.schema'
import { HttpUtility } from '@/utils/HttpUtility'

export type GetPassageParams = { documentId: string; chunkId: string }

export type UploadParams = { file: File; collectionId: string | null }

const DOCUMENTS_URL = '/api/documents'

export class DocumentsApi {
    static async list(signal: AbortSignal): Promise<DocumentResponse[]> {
        const response = await HttpUtility.request(DOCUMENTS_URL, { signal })

        return documentListSchema.parse(await response.json())
    }

    static async upload({
        file,
        collectionId,
    }: UploadParams): Promise<DocumentResponse> {
        const body = new FormData()
        body.append('file', file)
        if (collectionId) body.append('collectionId', collectionId)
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
