export const CHAT_MODES = ['answer', 'agent'] as const
export type ChatMode = (typeof CHAT_MODES)[number]
export const MAX_QUESTION_LENGTH = 1000
export const MODEL_POLL_MILLISECONDS = 3000
