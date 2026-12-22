import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { Language } from '@/constants/language.constant'
import { LanguageUtility } from '@/utils/LanguageUtility'

type ChatHeaderLanguageButtonProps = { language: Language }

type DecideNameParams = { language: Language; t: TFunction }

const ChatHeaderLanguageButton = ({
    language,
}: ChatHeaderLanguageButtonProps) => {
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
            className="min-h-10 min-w-11 rounded-full px-3 text-xs font-semibold aria-pressed:bg-on-masthead aria-pressed:text-masthead"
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

export default ChatHeaderLanguageButton
