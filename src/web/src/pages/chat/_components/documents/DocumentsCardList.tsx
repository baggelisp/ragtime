import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import DocumentsCard from './DocumentsCard'

type DocumentsCardListProps = {
    documents: DocumentResponse[]
    onDelete: (target: DocumentResponse) => void
}

const DocumentsCardList = ({ documents, onDelete }: DocumentsCardListProps) => {
    const { t } = useTranslation()

    if (documents.length === 0) {
        return (
            <p className="px-2 text-xs text-muted">{t('collections.empty')}</p>
        )
    }

    return (
        <ul className="grid grid-cols-1 gap-0.5 md:grid-cols-2 lg:grid-cols-1">
            {documents.map((item) => (
                <DocumentsCard key={item.id} item={item} onDelete={onDelete} />
            ))}
        </ul>
    )
}

export default DocumentsCardList
