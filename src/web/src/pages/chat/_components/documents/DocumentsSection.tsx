import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { DOCUMENTS_HEADING_ID } from '@/constants/element.constant'
import type { DocumentResponse } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import { useDeleteDocument } from '../../_hooks/useDeleteDocument'
import { useDocuments } from '../../_hooks/useDocuments'
import { useSelection } from '../../_hooks/useSelection'
import { useUploadDocuments } from '../../_hooks/useUploadDocuments'
import DeleteDialog from '../DeleteDialog'
import InlineAlert from '../InlineAlert'
import DocumentsList from './DocumentsList'
import DocumentsRejectionList from './DocumentsRejectionList'
import DocumentsUploadForm from './DocumentsUploadForm'

const DocumentsSection = () => {
    const { t } = useTranslation()
    const documents = useDocuments()
    const upload = useUploadDocuments()
    const removal = useDeleteDocument()
    const deletion = useSelection<DocumentResponse>()

    const all = documents.data ?? []
    const existingCount = all.filter((item) => !item.isSample).length
    const uploadingCount = decideUploadingCount(upload)
    const rejections = upload.data ?? []
    const deleteError = decideDeleteError(removal.error)
    const deleteMessage = deleteError && t(deleteError)

    const handleFiles = (files: File[]) => {
        upload.mutate({ files, existingCount })
    }
    const deletionBody = decideDeletionBody({ target: deletion.selected, t })

    const handleConfirmDelete = () => {
        if (deletion.selected) removal.mutate(deletion.selected.id)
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
            <DocumentsList documents={documents} onDelete={deletion.select} />
            <InlineAlert message={deleteMessage} />
            <DocumentsUploadForm
                uploadingCount={uploadingCount}
                onFiles={handleFiles}
            />
            <DocumentsRejectionList rejections={rejections} />
            <p className="text-xs text-muted">{t('documents.privacy')}</p>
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
