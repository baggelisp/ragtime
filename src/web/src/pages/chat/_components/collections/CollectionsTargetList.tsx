import { useId, type ChangeEvent } from 'react'
import { useTranslation } from 'react-i18next'
import type { Collection } from '@/schemas/collection.schema'
import { CollectionUtility } from '@/utils/CollectionUtility'

type CollectionsTargetListProps = {
    collections: Collection[]
    targetId: string | null
    onSelect: (id: string) => void
}

const CollectionsTargetList = ({
    collections,
    targetId,
    onSelect,
}: CollectionsTargetListProps) => {
    const { t } = useTranslation()
    const fieldId = useId()
    // The default has the first option, whether or not the server has created it yet.
    const others = CollectionUtility.listOwn(collections).filter(
        (collection) => !CollectionUtility.isDefault(collection),
    )
    const value = targetId ?? ''

    const handleChange = (event: ChangeEvent<HTMLSelectElement>) => {
        onSelect(event.target.value)
    }

    if (others.length === 0) return null

    return (
        <div className="flex flex-col gap-1">
            <label htmlFor={fieldId} className="text-xs font-medium text-muted">
                {t('collections.uploadTo')}
            </label>
            <select
                id={fieldId}
                value={value}
                onChange={handleChange}
                className="min-h-10 rounded-lg border border-field bg-surface px-2 text-sm"
            >
                <option value="">{t('collections.myDocuments')}</option>
                {others.map((collection) => (
                    <option key={collection.id} value={collection.id}>
                        {collection.name}
                    </option>
                ))}
            </select>
        </div>
    )
}

export default CollectionsTargetList
