import { useTranslation } from 'react-i18next'

type DocumentsSampleTagProps = { isVisible: boolean }

const DocumentsSampleTag = ({ isVisible }: DocumentsSampleTagProps) => {
    const { t } = useTranslation()

    if (!isVisible) return null

    return (
        <span className="rounded bg-mark px-1.5 text-xs font-medium text-on-mark">
            {t('documents.sample')}
        </span>
    )
}

export default DocumentsSampleTag
