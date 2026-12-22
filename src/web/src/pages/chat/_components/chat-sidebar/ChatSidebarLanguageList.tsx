import { useTranslation } from 'react-i18next'
import { SUPPORTED_LANGUAGES } from '@/constants/language.constant'
import ChatSidebarLanguageButton from './ChatSidebarLanguageButton'

const ChatSidebarLanguageList = () => {
    const { t } = useTranslation()

    return (
        <div
            role="group"
            aria-label={t('header.language')}
            className="flex rounded-lg bg-soft p-0.5"
        >
            {SUPPORTED_LANGUAGES.map((language) => (
                <ChatSidebarLanguageButton key={language} language={language} />
            ))}
        </div>
    )
}

export default ChatSidebarLanguageList
