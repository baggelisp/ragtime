import { useTranslation } from 'react-i18next'

const ChatEmptyStateSteps = () => {
    const { t } = useTranslation()

    return (
        <ol className="flex max-w-3xl list-inside list-decimal flex-wrap gap-x-6 gap-y-1 border-t border-line pt-4 text-sm text-muted marker:font-serif marker:font-bold marker:text-accent">
            <li>{t('empty.stepAsk')}</li>
            <li>{t('empty.stepRead')}</li>
            <li>{t('empty.stepCheck')}</li>
        </ol>
    )
}

export default ChatEmptyStateSteps
