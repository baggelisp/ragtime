import { useTranslation } from 'react-i18next'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import InlineAlert from './InlineAlert'

type LoadAlertProps = {
    error: Error | null
    onRetry: () => void
}

const LoadAlert = ({ error, onRetry }: LoadAlertProps) => {
    const { t } = useTranslation()

    if (!error) return null

    const code = HttpUtility.decideErrorCode(error)
    const message = t(ErrorUtility.decideMessageKey(code))

    return (
        <div className="flex flex-col items-start gap-2">
            <InlineAlert message={message} />
            <button
                type="button"
                onClick={onRetry}
                className="min-h-10 rounded-full border border-accent px-4 text-sm font-semibold"
            >
                {t('common.retry')}
            </button>
        </div>
    )
}

export default LoadAlert
