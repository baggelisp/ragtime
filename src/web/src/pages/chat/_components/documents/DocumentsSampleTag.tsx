import { useTranslation } from 'react-i18next'

type DocumentsSampleTagProps = { isVisible: boolean }

const DocumentsSampleTag = ({ isVisible }: DocumentsSampleTagProps) => {
    const { t } = useTranslation()

    if (!isVisible) return null

    return (
        <span className="rounded bg-highlight px-1.5 py-0.5 text-xs font-semibold">
            {t('documents.sample')}
        </span>
    )
}

export default DocumentsSampleTag
