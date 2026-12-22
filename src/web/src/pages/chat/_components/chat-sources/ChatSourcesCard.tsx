import type { Citation } from '@/schemas/chat.schema'
import { FileNameUtility } from '@/utils/FileNameUtility'
import type { SourceControls } from '../../_hooks/source-controls'

type ChatSourcesCardProps = { citation: Citation; sources: SourceControls }

const ChatSourcesCard = ({ citation, sources }: ChatSourcesCardProps) => {
    const isActive = sources.activeIndex === citation.index
    const title = FileNameUtility.toTitle(citation.documentName)
    const handleOpen = () => sources.open(citation)
    const handleActivate = () => sources.activate(citation.index)
    const handleDeactivate = () => sources.activate(null)

    return (
        <li className="flex min-w-0">
            <button
                type="button"
                aria-haspopup="dialog"
                data-active={isActive}
                onClick={handleOpen}
                onMouseEnter={handleActivate}
                onMouseLeave={handleDeactivate}
                onFocus={handleActivate}
                onBlur={handleDeactivate}
                className="flex w-full min-w-0 items-start gap-3 rounded-lg border border-line bg-surface p-3 text-left transition-colors data-[active=true]:border-mark data-[active=true]:bg-highlight"
            >
                <span className="flex size-6 shrink-0 items-center justify-center rounded bg-mark text-xs font-bold text-on-mark tabular-nums">
                    {citation.index}
                </span>
                <span className="flex min-w-0 flex-col gap-1">
                    <span
                        title={citation.documentName}
                        className="text-sm leading-snug font-semibold text-pretty break-words"
                    >
                        {title}
                    </span>
                    <span className="line-clamp-3 font-serif text-sm leading-relaxed text-muted">
                        {citation.preview}
                    </span>
                </span>
            </button>
        </li>
    )
}

export default ChatSourcesCard
