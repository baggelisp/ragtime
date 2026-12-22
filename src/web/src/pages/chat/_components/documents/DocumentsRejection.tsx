import { useTranslation } from 'react-i18next'
import { ErrorUtility } from '@/utils/ErrorUtility'
import type { UploadRejection } from '@/utils/UploadUtility'

type DocumentsRejectionProps = { rejection: UploadRejection }

const DocumentsRejection = ({ rejection }: DocumentsRejectionProps) => {
    const { t } = useTranslation()

    return (
        <li className="flex flex-col gap-1 rounded-lg border border-danger/50 bg-surface p-3 text-sm">
            <span className="font-medium break-words">
                {rejection.fileName}
            </span>
            <span className="text-danger">
                {t(ErrorUtility.decideMessageKey(rejection.code))}
            </span>
        </li>
    )
}

export default DocumentsRejection
