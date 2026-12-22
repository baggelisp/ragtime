import { useTranslation } from 'react-i18next'

type PassageDialogRetryProps = { isVisible: boolean; onRetry: () => void }

const PassageDialogRetry = ({
    isVisible,
    onRetry,
}: PassageDialogRetryProps) => {
    const { t } = useTranslation()

    if (!isVisible) return null

    return (
        <button
            type="button"
            onClick={onRetry}
            className="min-h-10 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent"
        >
            {t('common.retry')}
        </button>
    )
}

export default PassageDialogRetry
