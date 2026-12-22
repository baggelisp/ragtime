import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { Language } from '@/constants/language.constant'
import { LanguageUtility } from '@/utils/LanguageUtility'

type ChatSidebarLanguageButtonProps = { language: Language }

type DecideNameParams = { language: Language; t: TFunction }

const ChatSidebarLanguageButton = ({
    language,
}: ChatSidebarLanguageButtonProps) => {
    const { t, i18n } = useTranslation()
    const name = decideName({ language, t })
    const shortName = decideShortName(language)
    const isSelected = i18n.language === language

    const handleClick = () => {
        LanguageUtility.store(language)
        void i18n.changeLanguage(language)
    }

    return (
        <button
            type="button"
            lang={language}
            aria-label={name}
            aria-pressed={isSelected}
            onClick={handleClick}
            className="min-h-10 min-w-10 rounded-md px-2 text-xs font-medium text-muted hover:text-ink aria-pressed:bg-raised aria-pressed:text-ink aria-pressed:shadow-sm"
        >
            {shortName}
        </button>
    )
}

const decideName = ({ language, t }: DecideNameParams) => {
    switch (language) {
        case 'el':
            return t('header.greek')
        default:
            return t('header.english')
    }
}

// Each language names itself, so these are not translated.
const decideShortName = (language: Language) => {
    switch (language) {
        case 'el':
            return 'ΕΛ'
        default:
            return 'EN'
    }
}

export default ChatSidebarLanguageButton
