import { FileText } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { DocumentResponse } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { FileNameUtility } from '@/utils/FileNameUtility'
import DocumentsDeleteButton from './DocumentsDeleteButton'
import DocumentsFailureText from './DocumentsFailureText'
import DocumentsSampleTag from './DocumentsSampleTag'
import DocumentsStatusTag from './DocumentsStatusTag'

type DocumentsCardProps = {
    item: DocumentResponse
    onDelete: (target: DocumentResponse) => void
}

const DocumentsCard = ({ item, onDelete }: DocumentsCardProps) => {
    const { t } = useTranslation()
    const isFailed = item.status === 'failed'
    const failure = t(ErrorUtility.decideFailureKey(item.failureCode))
    const canDelete = !item.isSample
    const title = FileNameUtility.toTitle(item.name)
    const type = FileNameUtility.toType(item.name)

    return (
        <li className="flex min-w-0 items-start gap-3 rounded-lg border border-line bg-surface p-3">
            <FileText
                aria-hidden="true"
                className="mt-0.5 size-5 shrink-0 text-accent"
            />
            <div className="flex min-w-0 flex-1 flex-col gap-1.5">
                <p
                    title={item.name}
                    className="text-sm leading-snug font-medium text-pretty break-words"
                >
                    {title}
                </p>
                <div className="flex flex-wrap items-center gap-2">
                    <DocumentsStatusTag status={item.status} />
                    <DocumentsSampleTag isVisible={item.isSample} />
                    <span className="text-xs text-muted">{type}</span>
                </div>
                <DocumentsFailureText isVisible={isFailed} text={failure} />
            </div>
            <DocumentsDeleteButton
                isVisible={canDelete}
                item={item}
                onDelete={onDelete}
            />
        </li>
    )
}

export default DocumentsCard
