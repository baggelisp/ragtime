import { useTranslation } from 'react-i18next'
import type { Citation } from '@/schemas/chat.schema'
import ChatAnnouncer from './_components/ChatAnnouncer'
import ChatConversation from './_components/ChatConversation'
import ChatHeader from './_components/chat-header/ChatHeader'
import ChatQuestionForm from './_components/chat-question-form/ChatQuestionForm'
import DocumentsSection from './_components/documents/DocumentsSection'
import PassageDialog from './_components/passage-dialog/PassageDialog'
import { useChat } from './_hooks/useChat'
import { useSelection } from './_hooks/useSelection'

const QUESTION_FIELD_ID = 'question'

const ChatPage = () => {
    const { t } = useTranslation()
    const chat = useChat()
    const source = useSelection<Citation>()

    return (
        <div className="flex min-h-dvh flex-col">
            <a
                href={`#${QUESTION_FIELD_ID}`}
                className="sr-only z-30 rounded-md bg-mark px-4 py-3 font-medium text-on-mark focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
            >
                {t('app.skipToChat')}
            </a>
            <ChatHeader />
            <div className="flex flex-1 flex-col lg:grid lg:grid-cols-[19rem_minmax(0,1fr)]">
                <DocumentsSection />
                <main className="flex min-w-0 flex-1 flex-col">
                    <ChatConversation
                        exchanges={chat.exchanges}
                        onAsk={chat.ask}
                        onRetry={chat.retry}
                        onOpenSource={source.select}
                    />
                    <ChatQuestionForm
                        fieldId={QUESTION_FIELD_ID}
                        isStreaming={chat.isStreaming}
                        onAsk={chat.ask}
                        onStop={chat.stop}
                    />
                </main>
            </div>
            <ChatAnnouncer exchanges={chat.exchanges} />
            <PassageDialog citation={source.selected} onClose={source.clear} />
        </div>
    )
}

export default ChatPage
