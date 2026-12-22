import { useTranslation } from 'react-i18next'
import type { Collection } from '@/schemas/collection.schema'
import type { DocumentResponse } from '@/schemas/document.schema'
import { CollectionUtility } from '@/utils/CollectionUtility'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import DocumentsCardList from '../documents/DocumentsCardList'
import CollectionsDeleteButton from './CollectionsDeleteButton'

type CollectionsCardProps = {
    collection: Collection
    documents: DocumentResponse[]
    selection: CollectionSelection
    onDelete: (target: DocumentResponse) => void
    onDeleteCollection: (target: Collection) => void
}

const CollectionsCard = ({
    collection,
    documents,
    selection,
    onDelete,
    onDeleteCollection,
}: CollectionsCardProps) => {
    const { t } = useTranslation()
    const name = CollectionUtility.decideName({
        collection,
        defaultName: t('collections.myDocuments'),
    })
    const searchLabel = t('collections.search', { name })
    const isSearched = !selection.excludedIds.includes(collection.id)
    const canDelete = !collection.isSample

    const handleToggle = () => selection.toggle(collection.id)

    return (
        <li className="flex flex-col gap-0.5">
            <div className="flex items-center gap-1">
                <label className="flex min-h-10 min-w-0 flex-1 cursor-pointer items-center gap-2.5 px-2">
                    <input
                        type="checkbox"
                        checked={isSearched}
                        aria-label={searchLabel}
                        onChange={handleToggle}
                        className="size-4 shrink-0 accent-accent"
                    />
                    <span className="min-w-0 text-sm font-medium break-words">
                        {name}
                    </span>
                    <span className="text-xs text-muted tabular-nums">
                        {collection.documentCount}
                    </span>
                </label>
                <CollectionsDeleteButton
                    isVisible={canDelete}
                    name={name}
                    collection={collection}
                    onDelete={onDeleteCollection}
                />
            </div>
            <DocumentsCardList documents={documents} onDelete={onDelete} />
        </li>
    )
}

export default CollectionsCard
