import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import ModalDialog from '../ModalDialog'

type DocumentsDeleteDialogProps = {
    target: DocumentResponse | null
    onClose: () => void
    onConfirm: (target: DocumentResponse) => void
}

const TITLE_ID = 'delete-title'

const DocumentsDeleteDialog = ({
    target,
    onClose,
    onConfirm,
}: DocumentsDeleteDialogProps) => {
    const { t } = useTranslation()

    if (!target) return null

    const handleConfirm = () => onConfirm(target)

    return (
        <ModalDialog titleId={TITLE_ID} onClose={onClose}>
            <h2 id={TITLE_ID} className="font-serif text-xl font-bold">
                {t('documents.deleteTitle')}
            </h2>
            <p className="break-words">
                {t('documents.deleteBody', { name: target.name })}
            </p>
            <form method="dialog" className="flex flex-wrap justify-end gap-3">
                <button
                    type="submit"
                    className="min-h-10 rounded-full border border-field px-5 text-sm font-semibold"
                >
                    {t('documents.cancel')}
                </button>
                <button
                    type="submit"
                    onClick={handleConfirm}
                    className="min-h-10 rounded-full bg-danger px-5 text-sm font-semibold text-paper"
                >
                    {t('documents.deleteConfirm')}
                </button>
            </form>
        </ModalDialog>
    )
}

export default DocumentsDeleteDialog
