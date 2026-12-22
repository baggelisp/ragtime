import type { Collection } from '@/schemas/collection.schema'
import type { DocumentResponse } from '@/schemas/document.schema'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import CollectionsCard from './CollectionsCard'

type CollectionsListProps = {
    documents: DocumentResponse[]
    collections: Collection[]
    selection: CollectionSelection
    onDelete: (target: DocumentResponse) => void
    onDeleteCollection: (target: Collection) => void
}

const CollectionsList = ({
    documents,
    collections,
    selection,
    onDelete,
    onDeleteCollection,
}: CollectionsListProps) => {
    return (
        <ul className="flex flex-col gap-3">
            {collections.map((collection) => (
                <CollectionsCard
                    key={collection.id}
                    collection={collection}
                    documents={documents.filter(
                        (item) => item.collectionId === collection.id,
                    )}
                    selection={selection}
                    onDelete={onDelete}
                    onDeleteCollection={onDeleteCollection}
                />
            ))}
        </ul>
    )
}

export default CollectionsList
