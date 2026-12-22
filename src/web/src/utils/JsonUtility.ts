export class JsonUtility {
    static parse(text: string | null): unknown {
        if (!text) return null

        try {
            return JSON.parse(text)
        } catch {
            return null
        }
    }
}
