import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import DocumentsCard from './DocumentsCard'
import DocumentsLoadAlert from './DocumentsLoadAlert'

type DocumentsListProps = {
    documents: UseQueryResult<DocumentResponse[]>
    onDelete: (target: DocumentResponse) => void
}

const DocumentsList = ({ documents, onDelete }: DocumentsListProps) => {
    const { t } = useTranslation()

    const handleRetry = () => void documents.refetch()

    if (documents.isPending) {
        return <p className="text-sm text-muted">{t('documents.loading')}</p>
    }

    if (!documents.data) {
        return (
            <DocumentsLoadAlert error={documents.error} onRetry={handleRetry} />
        )
    }

    return (
        <div className="flex flex-col gap-2">
            <DocumentsLoadAlert error={documents.error} onRetry={handleRetry} />
            <ul className="grid grid-cols-1 gap-2 md:grid-cols-2 lg:grid-cols-1">
                {documents.data.map((item) => (
                    <DocumentsCard
                        key={item.id}
                        item={item}
                        onDelete={onDelete}
                    />
                ))}
            </ul>
        </div>
    )
}

export default DocumentsList
