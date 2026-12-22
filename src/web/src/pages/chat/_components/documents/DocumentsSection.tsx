import { ChevronDown, Library } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { DOCUMENTS_HEADING_ID } from '@/constants/element.constant'
import type { DocumentResponse } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import { useDeleteDocument } from '../../_hooks/useDeleteDocument'
import { useDocuments } from '../../_hooks/useDocuments'
import { useSelection } from '../../_hooks/useSelection'
import { useToggle } from '../../_hooks/useToggle'
import { useUploadDocuments } from '../../_hooks/useUploadDocuments'
import DocumentsAlert from './DocumentsAlert'
import DocumentsDeleteDialog from './DocumentsDeleteDialog'
import DocumentsList from './DocumentsList'
import DocumentsRejectionList from './DocumentsRejectionList'
import DocumentsUploadForm from './DocumentsUploadForm'

const PANEL_ID = 'documents-panel'

const DocumentsSection = () => {
    const { t } = useTranslation()
    const documents = useDocuments()
    const upload = useUploadDocuments()
    const removal = useDeleteDocument()
    const deletion = useSelection<DocumentResponse>()
    const panel = useToggle()

    const all = documents.data ?? []
    const readyCount = all.filter((item) => item.status === 'ready').length
    const existingCount = all.filter((item) => !item.isSample).length
    const uploadingCount = decideUploadingCount(upload)
    const rejections = upload.data ?? []
    const deleteError = decideDeleteError(removal.error)
    const deleteMessage = deleteError && t(deleteError)

    const handleFiles = (files: File[]) => {
        upload.mutate({ files, existingCount })
    }
    const handleConfirmDelete = (target: DocumentResponse) => {
        removal.mutate(target.id)
    }

    return (
        <aside className="border-b border-line bg-sunken lg:border-r lg:border-b-0">
            <div className="flex flex-col lg:sticky lg:top-0 lg:max-h-dvh lg:overflow-y-auto">
                <button
                    type="button"
                    aria-expanded={panel.isOn}
                    aria-controls={PANEL_ID}
                    onClick={panel.toggle}
                    className="group flex min-h-12 items-center gap-3 px-4 text-left font-semibold lg:hidden"
                >
                    <Library aria-hidden="true" className="size-5" />
                    <span className="flex-1">{t('documents.title')}</span>
                    <span className="text-sm font-normal text-muted">
                        {t('documents.readyCount', { count: readyCount })}
                    </span>
                    <ChevronDown
                        aria-hidden="true"
                        className="size-5 transition group-aria-expanded:rotate-180"
                    />
                </button>
                <div
                    id={PANEL_ID}
                    data-open={panel.isOn}
                    className="hidden flex-col gap-5 p-4 data-[open=true]:flex lg:flex lg:p-5"
                >
                    <h2
                        id={DOCUMENTS_HEADING_ID}
                        tabIndex={-1}
                        className="sr-only text-xs font-semibold tracking-widest text-muted uppercase lg:not-sr-only"
                    >
                        {t('documents.title')}
                    </h2>
                    <DocumentsList
                        documents={documents}
                        onDelete={deletion.select}
                    />
                    <DocumentsAlert message={deleteMessage} />
                    <DocumentsUploadForm
                        uploadingCount={uploadingCount}
                        onFiles={handleFiles}
                    />
                    <DocumentsRejectionList rejections={rejections} />
                    <p className="text-xs text-muted">
                        {t('documents.privacy')}
                    </p>
                </div>
            </div>
            <DocumentsDeleteDialog
                target={deletion.selected}
                onClose={deletion.clear}
                onConfirm={handleConfirmDelete}
            />
        </aside>
    )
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
