/** Which collections a question searches. */
export type SearchScope = {
    /** Null searches everything, an empty list nothing. */
    collectionIds: string[] | null
    total: number
}
