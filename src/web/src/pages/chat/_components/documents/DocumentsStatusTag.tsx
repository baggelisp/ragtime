import { CircleAlert, CircleCheck, LoaderCircle } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'

type DocumentsStatusTagProps = { status: DocumentResponse['status'] }

const DocumentsStatusTag = ({ status }: DocumentsStatusTagProps) => {
    const { t } = useTranslation()

    switch (status) {
        case 'processing':
            return (
                <span className="flex items-center gap-1 text-xs font-medium text-muted">
                    <LoaderCircle
                        aria-hidden="true"
                        className="size-3.5 motion-safe:animate-spin"
                    />
                    {t('documents.processing')}
                </span>
            )
        case 'failed':
            return (
                <span className="flex items-center gap-1 text-xs font-medium text-danger">
                    <CircleAlert aria-hidden="true" className="size-3.5" />
                    {t('documents.failed')}
                </span>
            )
        default:
            return (
                <span className="flex items-center gap-1 text-xs font-medium text-muted">
                    <CircleCheck aria-hidden="true" className="size-3.5" />
                    {t('documents.ready')}
                </span>
            )
    }
}

export default DocumentsStatusTag
