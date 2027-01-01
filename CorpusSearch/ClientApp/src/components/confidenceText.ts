/** What confidence means (D119, D121, D122), in English and Manx. An empty Manx
 * text is not shown */
export const CONFIDENCE_TEXT = {
    question: { en: "What does the percentage mean?", gv: "" },
    answer: {
        en:
            "It is how many of a line's words are likely to be right, judged against recordings that people have transcribed: " +
            "at 80%, about 8 words in 10. It says nothing about words the computer missed: 2 to 7 in 100 in most of our tests, but " +
            "nearly half in old interviews. It could not be tested on Manx Radio, so treat it with more care there. " +
            "Each word has its own percentage: point at it, or tap it. Words below 80% are shaded amber, and below 60% red.",
        gv: "",
    },
}

/** Machine translations (D167, D169): their label, the search filter and the
 * note on a recording's page. An empty Manx text is not shown */
export const MACHINE_ENGLISH_TEXT = {
    label: { en: "Machine translation", gv: "" },
    filter: { en: "Search machine translations", gv: "" },
    note: {
        en: "English marked as machine translation was made by a computer, and contains mistakes.",
        gv: "",
    },
}
