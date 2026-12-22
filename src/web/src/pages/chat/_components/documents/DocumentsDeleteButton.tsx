import { Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'

type DocumentsDeleteButtonProps = {
    isVisible: boolean
    item: DocumentResponse
    onDelete: (target: DocumentResponse) => void
}

const DocumentsDeleteButton = ({
    isVisible,
    item,
    onDelete,
}: DocumentsDeleteButtonProps) => {
    const { t } = useTranslation()
    const label = t('documents.delete', { name: item.name })

    const handleClick = () => onDelete(item)

    if (!isVisible) return null

    return (
        <button
            type="button"
            aria-label={label}
            aria-haspopup="dialog"
            onClick={handleClick}
            className="flex size-10 shrink-0 items-center justify-center rounded-md text-muted hover:bg-sunken hover:text-danger"
        >
            <Trash2 aria-hidden="true" className="size-4" />
        </button>
    )
}

export default DocumentsDeleteButton
