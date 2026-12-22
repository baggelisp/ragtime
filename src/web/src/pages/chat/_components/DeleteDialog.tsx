import { useTranslation } from 'react-i18next'
import ModalDialog from './ModalDialog'

type DeleteDialogProps = {
    title: string
    /** What is about to go. Null keeps the dialog away. */
    body: string | null
    onClose: () => void
    onConfirm: () => void
}

const TITLE_ID = 'delete-title'

const DeleteDialog = ({
    title,
    body,
    onClose,
    onConfirm,
}: DeleteDialogProps) => {
    const { t } = useTranslation()

    if (!body) return null

    return (
        <ModalDialog titleId={TITLE_ID} onClose={onClose}>
            <h2 id={TITLE_ID} className="font-serif text-xl font-bold">
                {title}
            </h2>
            <p className="break-words">{body}</p>
            <form method="dialog" className="flex flex-wrap justify-end gap-3">
                <button
                    type="submit"
                    className="min-h-10 rounded-full border border-field px-5 text-sm font-semibold"
                >
                    {t('common.cancel')}
                </button>
                <button
                    type="submit"
                    onClick={onConfirm}
                    className="min-h-10 rounded-full bg-danger px-5 text-sm font-semibold text-paper"
                >
                    {t('common.delete')}
                </button>
            </form>
        </ModalDialog>
    )
}

export default DeleteDialog
