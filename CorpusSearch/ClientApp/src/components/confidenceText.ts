/** What confidence means (D118, D120, D121), in English and Manx. An empty Manx
 * text is not shown */
export const CONFIDENCE_TEXT = {
    question: { en: "What does the percentage mean?", gv: "" },
    answer: {
        en:
            "It is how many of a line's words are likely to be right, judged against recordings that people have transcribed: " +
            "at 80%, about 8 words in 10. It says nothing about words the computer missed: 2 to 7 in 100 in most of our tests, but " +
            "nearly half in old interviews. It could not be tested on Manx Radio, so treat it with more care there. " +
            "Each word has its own percentage: point at it, or tap it. Words below 80% are underlined in amber, and below 60% in red.",
        gv: "",
    },
}
