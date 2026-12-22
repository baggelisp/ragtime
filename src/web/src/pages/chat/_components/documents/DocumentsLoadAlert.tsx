import { useTranslation } from 'react-i18next'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import DocumentsAlert from './DocumentsAlert'

type DocumentsLoadAlertProps = {
    error: Error | null
    onRetry: () => void
}

const DocumentsLoadAlert = ({ error, onRetry }: DocumentsLoadAlertProps) => {
    const { t } = useTranslation()

    if (!error) return null

    const code = HttpUtility.decideErrorCode(error)
    const message = t(ErrorUtility.decideMessageKey(code))

    return (
        <div className="flex flex-col items-start gap-2">
            <DocumentsAlert message={message} />
            <button
                type="button"
                onClick={onRetry}
                className="min-h-10 rounded-full border border-accent px-4 text-sm font-semibold"
            >
                {t('documents.retry')}
            </button>
        </div>
    )
}

export default DocumentsLoadAlert
