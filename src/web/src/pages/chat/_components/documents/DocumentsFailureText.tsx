type DocumentsFailureTextProps = { isVisible: boolean; text: string }

const DocumentsFailureText = ({
    isVisible,
    text,
}: DocumentsFailureTextProps) => {
    if (!isVisible) return null

    return <p className="text-xs text-danger">{text}</p>
}

export default DocumentsFailureText
