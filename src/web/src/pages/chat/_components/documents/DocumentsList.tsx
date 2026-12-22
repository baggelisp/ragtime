import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import type { Collection } from '@/schemas/collection.schema'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import DocumentsContent from './DocumentsContent'
import LoadAlert from '../LoadAlert'

type DocumentsListProps = {
    documents: UseQueryResult<DocumentResponse[]>
    collections: Collection[]
    selection: CollectionSelection
    onDelete: (target: DocumentResponse) => void
    onDeleteCollection: (target: Collection) => void
}

const DocumentsList = ({
    documents,
    collections,
    selection,
    onDelete,
    onDeleteCollection,
}: DocumentsListProps) => {
    const { t } = useTranslation()

    const handleRetry = () => void documents.refetch()

    if (documents.isPending) {
        return <p className="text-sm text-muted">{t('documents.loading')}</p>
    }

    if (!documents.data) {
        return <LoadAlert error={documents.error} onRetry={handleRetry} />
    }

    return (
        <div className="flex flex-col gap-2">
            <LoadAlert error={documents.error} onRetry={handleRetry} />
            <DocumentsContent
                documents={documents.data}
                collections={collections}
                selection={selection}
                onDelete={onDelete}
                onDeleteCollection={onDeleteCollection}
            />
        </div>
    )
}

export default DocumentsList
