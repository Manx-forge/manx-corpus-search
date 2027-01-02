/** What confidence means (D119, D121, D122), in English and Manx. An empty Manx
 * text is not shown */
export const CONFIDENCE_TEXT = {
    question: { en: "What do the colours mean?", gv: "" },
    answer: {
        en:
            "How sure the computer is of an AI transcription: green is 90% or more, amber 60 to 89%, and red below 60%. " +
            "Point at the label, or tap it, for the percentage. It is how many of a line's words are likely to be right, judged against recordings that people have transcribed: " +
            "at 80%, about 8 words in 10. It says nothing about words the computer missed: 2 to 7 in 100 in most of our tests, but " +
            "nearly half in old interviews. It could not be tested on Manx Radio, so treat it with more care there. " +
            "Each word has its own percentage: point at it, or tap it. Amber and red words are shaded.",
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
