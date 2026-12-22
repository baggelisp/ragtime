import { useTranslation } from 'react-i18next'
import ChatHeaderLanguageList from './ChatHeaderLanguageList'
import ChatHeaderLogo from './ChatHeaderLogo'
import ChatHeaderModelBadge from './ChatHeaderModelBadge'

const ChatHeader = () => {
    const { t } = useTranslation()

    return (
        <header className="flex items-center gap-3 bg-masthead px-4 py-2.5 text-on-masthead md:px-6 md:py-3 [&_:focus-visible]:outline-mark">
            <ChatHeaderLogo />
            <div className="flex min-w-0 flex-1 flex-col items-start gap-1 md:flex-row md:items-center md:justify-between md:gap-4">
                <div className="flex flex-wrap items-baseline gap-x-3">
                    <h1 className="font-serif text-2xl leading-none font-bold tracking-tight">
                        {t('app.name')}
                    </h1>
                    <p className="hidden text-sm opacity-80 md:block">
                        {t('app.tagline')}
                    </p>
                </div>
                <ChatHeaderModelBadge />
            </div>
            <ChatHeaderLanguageList />
        </header>
    )
}

export default ChatHeader
