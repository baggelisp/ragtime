import {
    collectionListSchema,
    collectionSchema,
    type Collection,
} from '@/schemas/collection.schema'
import { HttpUtility } from '@/utils/HttpUtility'

const COLLECTIONS_URL = '/api/collections'

export class CollectionsApi {
    static async list(signal: AbortSignal): Promise<Collection[]> {
        const response = await HttpUtility.request(COLLECTIONS_URL, { signal })

        return collectionListSchema.parse(await response.json())
    }

    static async create(name: string): Promise<Collection> {
        const response = await HttpUtility.request(COLLECTIONS_URL, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ name }),
        })

        return collectionSchema.parse(await response.json())
    }

    static async remove(id: string): Promise<void> {
        await HttpUtility.request(
            `${COLLECTIONS_URL}/${encodeURIComponent(id)}`,
            { method: 'DELETE' },
        )
    }
}
