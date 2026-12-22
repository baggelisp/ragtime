import { useTranslation } from 'react-i18next'
import type { Citation } from '@/schemas/chat.schema'
import type { SourceControls } from '../../_hooks/source-controls'

type ChatAnswerCitationProps = {
    citation: Citation | null
    sources: SourceControls
}

const ChatAnswerCitation = ({ citation, sources }: ChatAnswerCitationProps) => {
    const { t } = useTranslation()

    if (!citation) return null

    const label = t('answer.openSource', {
        index: citation.index,
        name: citation.documentName,
    })
    const isActive = sources.activeIndex === citation.index
    const handleOpen = () => sources.open(citation)
    const handleActivate = () => sources.activate(citation.index)
    const handleDeactivate = () => sources.activate(null)

    return (
        <button
            type="button"
            aria-label={label}
            aria-haspopup="dialog"
            data-active={isActive}
            onClick={handleOpen}
            onMouseEnter={handleActivate}
            onMouseLeave={handleDeactivate}
            onFocus={handleActivate}
            onBlur={handleDeactivate}
            // The pseudo element widens the tap target to 40px without moving the text.
            className="relative mx-0.5 inline-flex h-5 min-w-5 -translate-y-1 items-center justify-center rounded bg-mark px-1 align-middle text-xs leading-none font-bold text-on-mark tabular-nums after:absolute after:-inset-2.5 data-[active=true]:bg-accent data-[active=true]:text-on-accent"
        >
            {citation.index}
        </button>
    )
}

export default ChatAnswerCitation
