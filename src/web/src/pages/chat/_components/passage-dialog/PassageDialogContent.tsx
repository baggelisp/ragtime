import { X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { Citation } from '@/schemas/chat.schema'
import { FileNameUtility } from '@/utils/FileNameUtility'
import { usePassage } from '../../_hooks/usePassage'
import PassageDialogBody from './PassageDialogBody'

type PassageDialogContentProps = { titleId: string; citation: Citation }

const PassageDialogContent = ({
    titleId,
    citation,
}: PassageDialogContentProps) => {
    const { t } = useTranslation()
    const passage = usePassage(citation)
    const title = FileNameUtility.toTitle(citation.documentName)

    return (
        <div className="flex flex-col gap-4">
            <div className="flex items-start justify-between gap-3">
                <div className="flex min-w-0 flex-col items-start gap-2">
                    <p className="rounded bg-mark px-2 py-0.5 text-xs font-bold text-on-mark">
                        {t('passage.source', { index: citation.index })}
                    </p>
                    <h2
                        id={titleId}
                        title={citation.documentName}
                        className="font-serif text-xl leading-snug font-bold text-balance break-words"
                    >
                        {title}
                    </h2>
                </div>
                <form method="dialog">
                    <button
                        type="submit"
                        aria-label={t('passage.close')}
                        className="flex size-10 items-center justify-center rounded-full border border-line"
                    >
                        <X aria-hidden="true" className="size-5" />
                    </button>
                </form>
            </div>
            <PassageDialogBody passage={passage} />
        </div>
    )
}

export default PassageDialogContent
