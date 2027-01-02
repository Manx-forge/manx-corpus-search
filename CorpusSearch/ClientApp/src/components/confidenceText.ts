/** What confidence means (D119, D121, D122), in English and Manx. An empty Manx
 * text is not shown */
export const CONFIDENCE_TEXT = {
    question: { en: "What do the colours mean?", gv: "" },
    answer: {
        en:
            "How likely the words are to be right: green 90% or more, amber 60 to 89%, red below 60%. " +
            "Point at or tap a label or a word for its percentage.",
        gv: "",
    },
}

/** The labels of what a computer made (D175) */
export const AI_TEXT = {
    transcription: "AI transcription",
    translation: "AI translation",
}

/** Machine translations (D167): the search filter and the
 * note on a recording's page. An empty Manx text is not shown */
export const MACHINE_ENGLISH_TEXT = {
    filter: { en: "Search AI translations", gv: "" },
    note: {
        en: "English marked AI translation was made by a computer, and contains mistakes.",
        gv: "",
    },
}
