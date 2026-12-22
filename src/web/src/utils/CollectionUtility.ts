import { DEFAULT_COLLECTION_NAME } from '@/constants/collection.constant'
import type { Collection } from '@/schemas/collection.schema'

export type DecideSearchedIdsParams = {
    collections: Collection[] | null
    excludedIds: string[]
}

export type CollectionChoiceParams = {
    collections: Collection[] | null
    chosenId: string | null
}

export type CollectionNameParams = {
    collection: Collection
    defaultName: string
}

export class CollectionUtility {
    /** Null searches everything, so ids are listed only when something is left out. */
    static decideSearchedIds({
        collections,
        excludedIds,
    }: DecideSearchedIdsParams): string[] | null {
        // A lone collection has no checkbox, so it is always searched.
        if (!collections || collections.length <= 1) return null

        const searched = collections.filter(
            (collection) => !excludedIds.includes(collection.id),
        )
        if (searched.length === collections.length) return null

        return searched.map((collection) => collection.id)
    }

    static listOwn(collections: Collection[] | null): Collection[] {
        return collections?.filter((collection) => !collection.isSample) ?? []
    }

    static isDefault(collection: Collection): boolean {
        return (
            !collection.isSample && collection.name === DEFAULT_COLLECTION_NAME
        )
    }

    static decideName({
        collection,
        defaultName,
    }: CollectionNameParams): string {
        if (CollectionUtility.isDefault(collection)) return defaultName

        return collection.name
    }

    /** The collection to name in an upload. Null leaves it to the server's default. */
    static decideTargetId({
        collections,
        chosenId,
    }: CollectionChoiceParams): string | null {
        const chosen = CollectionUtility.listOwn(collections).find(
            (collection) => collection.id === chosenId,
        )

        return chosen?.id ?? null
    }
}
