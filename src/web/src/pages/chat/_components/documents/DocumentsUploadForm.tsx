import { Upload } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { ACCEPTED_EXTENSIONS } from '@/constants/document.constant'
import { useFileDrop } from '../../_hooks/useFileDrop'

type DocumentsUploadFormProps = {
    uploadingCount: number
    onFiles: (files: File[]) => void
}

const DocumentsUploadForm = ({
    uploadingCount,
    onFiles,
}: DocumentsUploadFormProps) => {
    const { t } = useTranslation()
    const isUploading = uploadingCount > 0
    const drop = useFileDrop({ isDisabled: isUploading, onFiles })
    const accept = ACCEPTED_EXTENSIONS.join(',')
    const title = decideTitle({
        isUploading,
        idle: t('documents.uploadTitle'),
        busy: t('documents.uploading', { count: uploadingCount }),
    })

    return (
        <label
            data-dragging={drop.isDragging}
            data-disabled={isUploading}
            onDragOver={drop.handleDragOver}
            onDragLeave={drop.handleDragLeave}
            onDrop={drop.handleDrop}
            className="flex cursor-pointer flex-col items-center gap-2 rounded-xl border-2 border-dashed border-field p-4 text-center focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-accent hover:bg-surface data-[dragging=true]:border-accent data-[dragging=true]:bg-highlight data-[disabled=true]:cursor-not-allowed data-[disabled=true]:opacity-60"
        >
            <Upload aria-hidden="true" className="size-5 text-accent" />
            <span className="text-sm font-semibold">{title}</span>
            <span className="text-xs text-muted">
                {t('documents.uploadHint')}
            </span>
            <input
                type="file"
                multiple
                accept={accept}
                disabled={isUploading}
                onChange={drop.handleChange}
                className="sr-only"
            />
        </label>
    )
}

type DecideTitleParams = { isUploading: boolean; idle: string; busy: string }

const decideTitle = ({ isUploading, idle, busy }: DecideTitleParams) => {
    if (isUploading) return busy

    return idle
}

export default DocumentsUploadForm
