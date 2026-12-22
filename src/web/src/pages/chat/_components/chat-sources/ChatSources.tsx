import { useTranslation } from 'react-i18next'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatSourcesList from './ChatSourcesList'

type ChatSourcesProps = { exchangeId: string; sources: SourceControls }

const ChatSources = ({ exchangeId, sources }: ChatSourcesProps) => {
    const { t } = useTranslation()
    const titleId = `sources-${exchangeId}`
    const count = sources.citations.length

    if (count === 0) return null

    return (
        <section
            aria-labelledby={titleId}
            className="flex min-w-0 flex-col gap-3 border-t border-line pt-4 motion-safe:animate-rise xl:border-t-0 xl:pt-1"
        >
            <div className="flex items-center gap-3">
                <h3
                    id={titleId}
                    className="text-xs font-semibold tracking-widest text-muted uppercase"
                >
                    {t('sources.title')}
                </h3>
                <span aria-hidden="true" className="h-px flex-1 bg-line" />
                <span
                    aria-hidden="true"
                    className="text-xs text-muted tabular-nums"
                >
                    {count}
                </span>
            </div>
            <ChatSourcesList sources={sources} />
        </section>
    )
}

export default ChatSources
