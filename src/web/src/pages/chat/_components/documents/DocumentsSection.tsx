import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { DOCUMENTS_HEADING_ID } from '@/constants/element.constant'
import type { Collection } from '@/schemas/collection.schema'
import type { DocumentResponse } from '@/schemas/document.schema'
import { CollectionUtility } from '@/utils/CollectionUtility'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import { useCollections } from '../../_hooks/useCollections'
import { useDeleteCollection } from '../../_hooks/useDeleteCollection'
import { useDeleteDocument } from '../../_hooks/useDeleteDocument'
import { useDocuments } from '../../_hooks/useDocuments'
import { useSelection } from '../../_hooks/useSelection'
import { useUploadDocuments } from '../../_hooks/useUploadDocuments'
import CollectionsForm from '../collections/CollectionsForm'
import CollectionsTargetList from '../collections/CollectionsTargetList'
import DeleteDialog from '../DeleteDialog'
import InlineAlert from '../InlineAlert'
import LoadAlert from '../LoadAlert'
import DocumentsList from './DocumentsList'
import DocumentsRejectionList from './DocumentsRejectionList'
import DocumentsUploadForm from './DocumentsUploadForm'

type DocumentsSectionProps = { selection: CollectionSelection }

const DocumentsSection = ({ selection }: DocumentsSectionProps) => {
    const { t } = useTranslation()
    const documents = useDocuments()
    const collections = useCollections()
    const collectionRemoval = useDeleteCollection()
    const collectionDeletion = useSelection<Collection>()
    const target = useSelection<string>()
    const upload = useUploadDocuments()
    const removal = useDeleteDocument()
    const deletion = useSelection<DocumentResponse>()

    const all = documents.data ?? []
    const existingCount = all.filter((item) => !item.isSample).length
    const allCollections = collections.data ?? []
    // One server, one message: the list below already reports its own failure.
    const collectionsError = decideCollectionsError({
        documentsError: documents.error,
        collectionsError: collections.error,
    })
    const targetId = CollectionUtility.decideTargetId({
        collections: allCollections,
        chosenId: target.selected,
    })
    const collectionBody = decideCollectionBody({
        target: collectionDeletion.selected,
        t,
    })
    const uploadingCount = decideUploadingCount(upload)
    const rejections = upload.data ?? []
    const deleteError = decideDeleteError(
        removal.error ?? collectionRemoval.error,
    )
    const deleteMessage = deleteError && t(deleteError)

    const handleFiles = (files: File[]) => {
        upload.mutate({ files, existingCount, collectionId: targetId })
    }
    const deletionBody = decideDeletionBody({ target: deletion.selected, t })

    const handleConfirmDelete = () => {
        if (!deletion.selected) return

        // Only the latest action reports its error.
        collectionRemoval.reset()
        removal.mutate(deletion.selected.id)
    }

    const handleRetryCollections = () => void collections.refetch()
    const handleConfirmCollectionDelete = () => {
        if (!collectionDeletion.selected) return

        removal.reset()
        collectionRemoval.mutate(collectionDeletion.selected.id)
    }

    return (
        <section
            aria-labelledby={DOCUMENTS_HEADING_ID}
            className="flex flex-col gap-4"
        >
            <h2
                id={DOCUMENTS_HEADING_ID}
                tabIndex={-1}
                className="text-xs font-semibold tracking-widest text-muted uppercase"
            >
                {t('documents.title')}
            </h2>
            <LoadAlert
                error={collectionsError}
                onRetry={handleRetryCollections}
            />
            <DocumentsList
                documents={documents}
                collections={allCollections}
                selection={selection}
                onDelete={deletion.select}
                onDeleteCollection={collectionDeletion.select}
            />
            <InlineAlert message={deleteMessage} />
            <CollectionsTargetList
                collections={allCollections}
                targetId={targetId}
                onSelect={target.select}
            />
            <DocumentsUploadForm
                uploadingCount={uploadingCount}
                onFiles={handleFiles}
            />
            <DocumentsRejectionList rejections={rejections} />
            <CollectionsForm />
            <p className="text-xs text-muted">{t('documents.privacy')}</p>
            <DeleteDialog
                title={t('collections.deleteTitle')}
                body={collectionBody}
                onClose={collectionDeletion.clear}
                onConfirm={handleConfirmCollectionDelete}
            />
            <DeleteDialog
                title={t('documents.deleteTitle')}
                body={deletionBody}
                onClose={deletion.clear}
                onConfirm={handleConfirmDelete}
            />
        </section>
    )
}

type DecideDeletionBodyParams = {
    target: DocumentResponse | null
    t: TFunction
}

const decideDeletionBody = ({ target, t }: DecideDeletionBodyParams) => {
    if (!target) return null

    return t('documents.deleteBody', { name: target.name })
}

type DecideCollectionBodyParams = {
    target: Collection | null
    t: TFunction
}

const decideCollectionBody = ({ target, t }: DecideCollectionBodyParams) => {
    if (!target) return null

    const name = CollectionUtility.decideName({
        collection: target,
        defaultName: t('collections.myDocuments'),
    })

    return t('collections.deleteBody', { name, count: target.documentCount })
}

type DecideCollectionsErrorParams = {
    documentsError: Error | null
    collectionsError: Error | null
}

const decideCollectionsError = ({
    documentsError,
    collectionsError,
}: DecideCollectionsErrorParams) => {
    if (documentsError) return null

    return collectionsError
}

const decideUploadingCount = (upload: {
    isPending: boolean
    variables: { files: File[] } | undefined
}) => {
    if (!upload.isPending) return 0

    return upload.variables?.files.length ?? 0
}

const decideDeleteError = (error: Error | null) => {
    if (!error) return null

    return ErrorUtility.decideMessageKey(HttpUtility.decideErrorCode(error))
}

export default DocumentsSection
