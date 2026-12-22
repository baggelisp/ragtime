type ChatQuestionFormErrorProps = { id: string; message: string | null }

const ChatQuestionFormError = ({ id, message }: ChatQuestionFormErrorProps) => {
    if (!message) return null

    return (
        <p id={id} role="alert" className="text-sm font-medium text-danger">
            {message}
        </p>
    )
}

export default ChatQuestionFormError
