import type { Collection } from '@/schemas/collection.schema'
import type { DocumentResponse } from '@/schemas/document.schema'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import CollectionsList from '../collections/CollectionsList'
import DocumentsCardList from './DocumentsCardList'

type DocumentsContentProps = {
    documents: DocumentResponse[]
    collections: Collection[]
    selection: CollectionSelection
    onDelete: (target: DocumentResponse) => void
    onDeleteCollection: (target: Collection) => void
}

const DocumentsContent = ({
    documents,
    collections,
    selection,
    onDelete,
    onDeleteCollection,
}: DocumentsContentProps) => {
    // One collection is no choice: a first visit sees just the documents.
    if (collections.length <= 1) {
        return <DocumentsCardList documents={documents} onDelete={onDelete} />
    }

    return (
        <CollectionsList
            documents={documents}
            collections={collections}
            selection={selection}
            onDelete={onDelete}
            onDeleteCollection={onDeleteCollection}
        />
    )
}

export default DocumentsContent
