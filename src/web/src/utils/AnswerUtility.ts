export type AnswerSegment =
    | { type: 'text'; key: number; text: string; isBold: boolean }
    | { type: 'citations'; key: number; indexes: number[] }

export type AnswerLine = { key: number; segments: AnswerSegment[] }

export type AnswerBlock =
    | { type: 'paragraph'; key: number; lines: AnswerLine[] }
    | {
          type: 'list'
          key: number
          isOrdered: boolean
          start: number
          items: AnswerLine[]
      }

export type ParseAnswerParams = { text: string; citedIndexes: number[] }

type ParseLineParams = ParseAnswerParams & { key: number }

const BULLET = /^\s*[-*•]\s+(.*)$/
const NUMBERED = /^\s*(\d+)[.)]\s+(.*)$/
const HEADING = /^\s*#{1,6}\s+/
const BOLD = /\*\*(.+?)\*\*/
const MARKER = /(\[\s*\d+(?:\s*,\s*\d+)*\s*\])/
const ALL_MARKERS = /[ \t]*\[\s*\d+(?:\s*,\s*\d+)*\s*\]/g

export class AnswerUtility {
    static parse({ text, citedIndexes }: ParseAnswerParams): AnswerBlock[] {
        const blocks: AnswerBlock[] = []
        let openBlock: AnswerBlock | null = null

        text.split(/\r?\n/).forEach((rawLine, key) => {
            const line = rawLine.trimEnd()
            if (line.trim() === '') {
                openBlock = null

                return
            }

            const numbered = NUMBERED.exec(line)
            const bullet = BULLET.exec(line)
            const content = numbered?.[2] ?? bullet?.[1] ?? null

            if (content !== null) {
                const isOrdered = numbered !== null
                const item = AnswerUtility.parseLine({
                    text: content,
                    citedIndexes,
                    key,
                })
                if (
                    openBlock?.type === 'list'
                    && openBlock.isOrdered === isOrdered
                ) {
                    openBlock.items.push(item)

                    return
                }
                openBlock = {
                    type: 'list',
                    key,
                    isOrdered,
                    start: Number(numbered?.[1] ?? 1),
                    items: [item],
                }
                blocks.push(openBlock)

                return
            }

            const parsed = AnswerUtility.parseLine({
                text: line.replace(HEADING, ''),
                citedIndexes,
                key,
            })
            if (openBlock?.type === 'paragraph') {
                openBlock.lines.push(parsed)

                return
            }
            openBlock = { type: 'paragraph', key, lines: [parsed] }
            blocks.push(openBlock)
        })

        return blocks
    }

    /** The answer as a screen reader should hear it. */
    static toPlainText(text: string | null): string {
        if (!text) return ''

        return text
            .replace(ALL_MARKERS, '')
            .replace(/\*\*/g, '')
            .replace(/^\s*#{1,6}\s+/gm, '')
            .trim()
    }

    private static parseLine({
        text,
        citedIndexes,
        key,
    }: ParseLineParams): AnswerLine {
        const segments: AnswerSegment[] = []

        // Splitting on a capturing group puts the bold parts at odd positions.
        text.split(BOLD).forEach((part, partIndex) => {
            const isBold = partIndex % 2 === 1
            let pending = ''
            const flush = () => {
                if (pending === '') return

                segments.push({
                    type: 'text',
                    key: segments.length,
                    text: pending,
                    isBold,
                })
                pending = ''
            }

            part.split(MARKER).forEach((piece, pieceIndex) => {
                if (pieceIndex % 2 === 0) {
                    pending += piece

                    return
                }

                const indexes = piece.slice(1, -1).split(',').map(Number)
                if (!indexes.some((index) => citedIndexes.includes(index))) {
                    pending += piece

                    return
                }

                const cited: number[] = []
                let uncited = ''
                indexes.forEach((index) => {
                    if (citedIndexes.includes(index)) cited.push(index)
                    else uncited += `[${index}]`
                })

                // A marker hugs the claim it belongs to.
                pending = pending.trimEnd()
                flush()
                const previous = segments.at(-1)
                if (previous?.type === 'citations') {
                    previous.indexes.push(...cited)
                } else {
                    segments.push({
                        type: 'citations',
                        key: segments.length,
                        indexes: cited,
                    })
                }
                pending = uncited
            })
            flush()
        })

        return { key, segments }
    }
}
