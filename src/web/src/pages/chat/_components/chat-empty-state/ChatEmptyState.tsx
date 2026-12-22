import { useTranslation } from 'react-i18next'
import type { ChatMode } from '@/constants/chat.constant'
import ChatEmptyStateExampleList from './ChatEmptyStateExampleList'
import ChatEmptyStateSteps from './ChatEmptyStateSteps'

type ChatEmptyStateProps = {
    isBlocked: boolean
    mode: ChatMode
    onAsk: (question: string) => void
}

const ChatEmptyState = ({ isBlocked, mode, onAsk }: ChatEmptyStateProps) => {
    const { t } = useTranslation()

    return (
        <section className="flex flex-1 flex-col justify-center gap-5 px-4 py-6 md:gap-9 md:py-8 md:px-10 lg:px-16">
            <div className="flex max-w-3xl flex-col gap-4 motion-safe:animate-rise">
                <p className="text-xs font-semibold tracking-widest text-muted uppercase">
                    {t('empty.kicker')}
                </p>
                <h2 className="font-serif text-4xl leading-tight font-bold tracking-tight text-balance md:text-6xl md:leading-[1.08]">
                    <span className="block">{t('empty.titleStart')}</span>
                    <mark className="box-decoration-clone bg-transparent bg-linear-to-b from-transparent from-62% to-mark/70 to-62% text-ink dark:to-mark/35">
                        {t('empty.titleMark')}
                    </mark>
                </h2>
                <p className="max-w-xl text-base text-pretty text-muted md:text-lg">
                    {t('empty.lead')}
                </p>
            </div>
            <ChatEmptyStateExampleList
                isBlocked={isBlocked}
                mode={mode}
                onAsk={onAsk}
            />
            <ChatEmptyStateSteps />
        </section>
    )
}

export default ChatEmptyState
