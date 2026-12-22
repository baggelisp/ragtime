import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import DocumentsAlert from './DocumentsAlert'
import DocumentsCard from './DocumentsCard'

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

    if (documents.isError) {
        const code = HttpUtility.decideErrorCode(documents.error)
        const message = t(ErrorUtility.decideMessageKey(code))

        return (
            <div className="flex flex-col items-start gap-2">
                <DocumentsAlert message={message} />
                <button
                    type="button"
                    onClick={handleRetry}
                    className="min-h-10 rounded-full border border-accent px-4 text-sm font-semibold"
                >
                    {t('documents.retry')}
                </button>
            </div>
        )
    }

    return (
        <ul className="grid grid-cols-1 gap-2 md:grid-cols-2 lg:grid-cols-1">
            {documents.data.map((item) => (
                <DocumentsCard key={item.id} item={item} onDelete={onDelete} />
            ))}
        </ul>
    )
}

export default DocumentsList
