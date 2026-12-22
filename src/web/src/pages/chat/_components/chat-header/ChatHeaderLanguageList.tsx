import { useTranslation } from 'react-i18next'
import { SUPPORTED_LANGUAGES } from '@/constants/language.constant'
import ChatHeaderLanguageButton from './ChatHeaderLanguageButton'

const ChatHeaderLanguageList = () => {
    const { t } = useTranslation()

    return (
        <div
            role="group"
            aria-label={t('header.language')}
            className="flex rounded-full border border-on-masthead/25 p-0.5"
        >
            {SUPPORTED_LANGUAGES.map((language) => (
                <ChatHeaderLanguageButton key={language} language={language} />
            ))}
        </div>
    )
}

export default ChatHeaderLanguageList
