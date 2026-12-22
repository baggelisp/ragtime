import { Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { DOCUMENTS_HEADING_ID } from '@/constants/element.constant'
import type { Collection } from '@/schemas/collection.schema'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type CollectionsDeleteButtonProps = {
    isVisible: boolean
    /** The name as shown, which may be translated. */
    name: string
    collection: Collection
    onDelete: (target: Collection) => void
}

const CollectionsDeleteButton = ({
    isVisible,
    name,
    collection,
    onDelete,
}: CollectionsDeleteButtonProps) => {
    const { t } = useTranslation()
    const rescueRef = useFocusRescue(DOCUMENTS_HEADING_ID)
    const label = t('collections.delete', { name })

    const handleClick = () => onDelete(collection)

    if (!isVisible) return null

    return (
        <button
            ref={rescueRef}
            type="button"
            aria-label={label}
            aria-haspopup="dialog"
            onClick={handleClick}
            className="flex size-10 shrink-0 items-center justify-center rounded-md text-muted hover:bg-surface hover:text-danger"
        >
            <Trash2 aria-hidden="true" className="size-4" />
        </button>
    )
}

export default CollectionsDeleteButton
