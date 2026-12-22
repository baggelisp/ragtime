import type { Citation } from '@/schemas/chat.schema'
import ModalDialog from '../ModalDialog'
import PassageDialogContent from './PassageDialogContent'

type PassageDialogProps = {
    citation: Citation | null
    onClose: () => void
}

const TITLE_ID = 'passage-title'

const PassageDialog = ({ citation, onClose }: PassageDialogProps) => {
    if (!citation) return null

    return (
        <ModalDialog titleId={TITLE_ID} onClose={onClose}>
            <PassageDialogContent titleId={TITLE_ID} citation={citation} />
        </ModalDialog>
    )
}

export default PassageDialog
