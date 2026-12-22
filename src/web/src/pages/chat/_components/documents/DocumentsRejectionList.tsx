import type { UploadRejection } from '@/utils/UploadUtility'
import DocumentsRejection from './DocumentsRejection'

type DocumentsRejectionListProps = { rejections: UploadRejection[] }

const DocumentsRejectionList = ({
    rejections,
}: DocumentsRejectionListProps) => {
    if (rejections.length === 0) return null

    return (
        <ul role="alert" className="flex flex-col gap-2">
            {rejections.map((rejection, position) => (
                <DocumentsRejection
                    key={`${position}-${rejection.fileName}`}
                    rejection={rejection}
                />
            ))}
        </ul>
    )
}

export default DocumentsRejectionList
